//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using ETWAnalyzer.Commands;
using ETWAnalyzer.Extract;
using ETWAnalyzer.Extract.Network;
using ETWAnalyzer.Extract.Network.Tcp;
using ETWAnalyzer.Infrastructure;
using ETWAnalyzer.ProcessTools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static ETWAnalyzer.Commands.DumpCommand;
using static ETWAnalyzer.EventDump.DumpTcp;

namespace ETWAnalyzer.EventDump
{
    /// <summary>
    /// Dump TCP and UDP traffic aggregated per connection (-dump Network).
    /// </summary>
    internal class DumpNetwork : DumpFileDirBase<DumpNetwork.MatchData>
    {
        /// <summary>
        /// Protocols which can be selected with -Protocol
        /// </summary>
        [Flags]
        public enum NetworkProtocols
        {
            TCP = 1,
            UDP = 2,
            All = TCP | UDP,
        }

        /// <summary>
        /// Dumped protocols. Default is TCP and UDP.
        /// </summary>
        public NetworkProtocols Protocols { get; set; } = NetworkProtocols.All;

        /// <summary>
        /// Protocol neutral connection data for TCP and UDP connections.
        /// </summary>
        public class NetworkConnection
        {
            /// <summary>
            /// UDP endpoint or TCP Tcb pointer
            /// </summary>
            public ulong Endpoint { get; set; }
            public SocketConnection LocalIpAndPort { get; set; }
            public SocketConnection RemoteIpAndPort { get; set; }
            public ETWProcessIndex ProcessIdx { get; set; } = ETWProcessIndex.Invalid;
            public DateTimeOffset? TimeStampOpen { get; set; }
            public DateTimeOffset? TimeStampClose { get; set; }
            public ulong BytesSent { get; set; }
            public int DatagramsSent { get; set; }
            public ulong BytesReceived { get; set; }
            public int DatagramsReceived { get; set; }

            /// <summary>
            /// Only available for UDP
            /// </summary>
            public DateTimeOffset? FirstSent { get; set; }
            public DateTimeOffset? LastSent { get; set; }

            /// <summary>
            /// Only available for UDP
            /// </summary>
            public DateTimeOffset? FirstReceived { get; set; }
            public DateTimeOffset? LastReceived { get; set; }

            public static NetworkConnection FromUdp(IUdpConnection udp) => new()
            {
                Endpoint = udp.Endpoint,
                LocalIpAndPort = udp.LocalIpAndPort,
                RemoteIpAndPort = udp.RemoteIpAndPort,
                ProcessIdx = udp.ProcessIdx,
                TimeStampOpen = udp.TimeStampOpen,
                TimeStampClose = udp.TimeStampClose,
                BytesSent = udp.BytesSent,
                DatagramsSent = udp.DatagramsSent,
                BytesReceived = udp.BytesReceived,
                DatagramsReceived = udp.DatagramsReceived,
                FirstSent = udp.FirstSent,
                LastSent = udp.LastSent,
                FirstReceived = udp.FirstReceived,
                LastReceived = udp.LastReceived,
            };

            public static NetworkConnection FromTcp(ITcpConnection tcp) => new()
            {
                Endpoint = tcp.Tcb,
                LocalIpAndPort = tcp.LocalIpAndPort,
                RemoteIpAndPort = tcp.RemoteIpAndPort,
                ProcessIdx = tcp.ProcessIdx,
                TimeStampOpen = tcp.TimeStampOpen,
                TimeStampClose = tcp.TimeStampClose,
                BytesSent = tcp.BytesSent,
                DatagramsSent = tcp.DatagramsSent,
                BytesReceived = tcp.BytesReceived,
                DatagramsReceived = tcp.DatagramsReceived,
                LastSent = tcp.Statistics?.LastSent,
                LastReceived = tcp.Statistics?.LastReceived,
            };
        }

        /// <summary>
        /// Used by help to print only relevant sort values
        /// </summary>
        internal static SortOrders[] SupportedSortOrders = new SortOrders[]
        {
            SortOrders.ReceivedSize,
            SortOrders.ReceivedCount,
            SortOrders.SentSize,
            SortOrders.SentCount,
            SortOrders.TotalCount,
            SortOrders.TotalSize,
            SortOrders.ConnectTime,
            SortOrders.DisconnectTime,
            SortOrders.FirstSentTime,
            SortOrders.LastSentTime,
            SortOrders.FirstReceivedTime,
            SortOrders.LastReceivedTime,
        };

        public bool NoCmdLine { get; set; }
        public SkipTakeRange TopN { get; set; } = new();
        public SortOrders SortOrder { get; internal set; }
        public bool ShowDetails { get; set; }
        public TotalModes? ShowTotal { get; internal set; }

        /// <summary>
        /// Aggregate connections by source IP:port and remote IP or source IP and remote IP. See <see cref="GroupByModes"/>.
        /// </summary>
        public GroupByModes GroupBy { get; internal set; } = GroupByModes.None;

        public KeyValuePair<string, Func<string, bool>> IpPortFilter { get; internal set; } = new KeyValuePair<string, Func<string, bool>>(null, x => true);
        public KeyValuePair<string, Func<string, bool>> SourceIpPortFilter { get; internal set; } = new KeyValuePair<string, Func<string, bool>>(null, x => true);
        public KeyValuePair<string, Func<string, bool>> RemoteIpPortFilter { get; internal set; } = new KeyValuePair<string, Func<string, bool>>(null, x => true);

        public MinMaxRange<ulong> MinMaxSentBytes { get; internal set; } = new();
        public MinMaxRange<ulong> MinMaxReceivedBytes { get; internal set; } = new();
        public MinMaxRange<ulong> MinMaxBytes { get; internal set; } = new();
        public MinMaxRange<ulong> MinMaxSentPackets { get; internal set; } = new();
        public MinMaxRange<ulong> MinMaxReceivedPackets { get; internal set; } = new();
        public MinMaxRange<ulong> MinMaxPackets { get; internal set; } = new();

        /// <summary>
        /// Filter by last send time in ETW session seconds.
        /// </summary>
        public MinMaxRange<double> MinMaxSentS { get; internal set; } = new();

        /// <summary>
        /// Filter by last receive time in ETW session seconds.
        /// </summary>
        public MinMaxRange<double> MinMaxReceivedS { get; internal set; } = new();

        /// <summary>
        /// Filter by connect (bind) time in ETW session seconds. Endpoints bound before trace start have a connect time of 0.
        /// </summary>
        public MinMaxRange<double> MinMaxConnect { get; internal set; } = new();

        /// <summary>
        /// Filter by disconnect (close) time in ETW session seconds. Endpoints still open at trace end have a disconnect time of 0.
        /// </summary>
        public MinMaxRange<double> MinMaxDisconnect { get; internal set; } = new();

        /// <summary>
        /// Filter by connection duration in seconds. Missing close time is replaced by session end.
        /// </summary>
        public MinMaxRange<double> MinMaxConnectionDurationS { get; internal set; } = new();

        /// <summary>
        /// Filter by first send time in ETW session seconds. Connections which have sent nothing have a first send time of 0.
        /// </summary>
        public MinMaxRange<double> MinMaxFirstSentS { get; internal set; } = new();

        /// <summary>
        /// Filter by first receive time in ETW session seconds. Connections which have received nothing have a first receive time of 0.
        /// </summary>
        public MinMaxRange<double> MinMaxFirstReceivedS { get; internal set; } = new();

        /// <summary>
        /// Filter by UDP endpoint/TCP TCB pointer formatted as 0xHex. Supports * and ? wildcards.
        /// </summary>
        public KeyValuePair<string, Func<string, bool>> EndpointFilter { get; internal set; } = new KeyValuePair<string, Func<string, bool>>(null, x => true);

        bool IsSummary => ShowTotal != TotalModes.None;

        /// <summary>
        /// Unit testing only. ReadFileData will return this list instead of real data
        /// </summary>
        internal List<MatchData> myUTestData = null;

        const string Col_Connection = "Connection";
        const string Col_Protocol = "Protocol";
        const string Col_ReceivedPackets = "ReceivedPackets";
        const string Col_ReceivedBytes = "ReceivedBytes";
        const string Col_SentPackets = "SentPackets";
        const string Col_SentBytes = "SentBytes";
        const string Col_Total = "Total";
        const string Col_ConnectTime = "ConnectTime";
        const string Col_DisconnectTime = "DisconnectTime";
        const string Col_Duration = "Duration";
        const string Col_FirstSentTime = "FirstSentTime";
        const string Col_LastSentTime = "LastSentTime";
        const string Col_FirstReceivedTime = "FirstReceivedTime";
        const string Col_LastReceivedTime = "LastReceivedTime";
        const string Col_Endpoint = "Endpoint";

        const int PointerWidth = 16;

        /// <summary>
        /// Valid column names which can be enabled for more flexible output
        /// </summary>
        public static string[] ColumnNames =
        {
            Col_Connection, Col_Protocol, Col_ReceivedPackets, Col_SentPackets, Col_ReceivedBytes, Col_SentBytes, Col_Total,
            Col_ConnectTime, Col_DisconnectTime, Col_Duration, Col_FirstSentTime, Col_LastSentTime, Col_FirstReceivedTime, Col_LastReceivedTime, Col_Endpoint,
        };

        bool GetEnable(string columnName)
        {
            return columnName switch
            {
                Col_Connection => GetOverrideFlag(Col_Connection, true),
                Col_Protocol => GetOverrideFlag(Col_Protocol, Protocols == NetworkProtocols.All),
                Col_ReceivedPackets => GetOverrideFlag(Col_ReceivedPackets, true),
                Col_SentPackets => GetOverrideFlag(Col_SentPackets, true),
                Col_ReceivedBytes => GetOverrideFlag(Col_ReceivedBytes, true),
                Col_SentBytes => GetOverrideFlag(Col_SentBytes, true),
                Col_Total => GetOverrideFlag(Col_Total, SortOrder == SortOrders.TotalCount || SortOrder == SortOrders.TotalSize),
                Col_ConnectTime => GetOverrideFlag(Col_ConnectTime, ShowDetails),
                Col_DisconnectTime => GetOverrideFlag(Col_DisconnectTime, ShowDetails),
                Col_Duration => GetOverrideFlag(Col_Duration, ShowDetails),
                Col_FirstSentTime => GetOverrideFlag(Col_FirstSentTime, ShowDetails),
                Col_LastSentTime => GetOverrideFlag(Col_LastSentTime, ShowDetails),
                Col_FirstReceivedTime => GetOverrideFlag(Col_FirstReceivedTime, ShowDetails),
                Col_LastReceivedTime => GetOverrideFlag(Col_LastReceivedTime, ShowDetails),
                Col_Endpoint => GetOverrideFlag(Col_Endpoint, ShowDetails),
                _ => throw new NotSupportedException($"Column {columnName} is not configurable."),
            };
        }

        public override List<MatchData> ExecuteInternal()
        {
            List<MatchData> lret = ReadFileData();
            if (IsCSVEnabled)
            {
                WriteCSV(lret);
            }
            else
            {
                PrintMatches(lret);
            }

            return lret;
        }

        void WriteCSV(List<MatchData> data)
        {
            OpenCSVWithHeader(Col_CSVOptions, "Directory", Col_FileName, Col_Date, Col_TestCase, Col_TestTimeinms, Col_Baseline, Col_Process, Col_ProcessName, "Start Time", "End Time", "Duration in s",
                "SourceIP", "Source Port", "DestinationIP", "Destination Port", "Protocol", "Endpoint/TCB", "Sent Packets", "Sent Bytes", "Received Packets", "Received Bytes",
                                Col_ConnectTime, Col_DisconnectTime, "Connection Duration in s", Col_FirstSentTime, Col_LastSentTime, Col_FirstReceivedTime, Col_LastReceivedTime, Col_CommandLine);

            foreach (MatchData udp in data)
            {
                WriteCSVLine(CSVOptions, Path.GetDirectoryName(udp.Session.FileName),
                    Path.GetFileNameWithoutExtension(udp.Session.FileName), udp.Session.SessionStart, udp.Session.TestName, udp.Session.TestDurationInMs, udp.Session.Baseline,
                    udp.Process.ProcessWithID, udp.Process.ProcessNamePretty,
                    udp.Process.IsNew ? GetDateTimeString(udp.Process.StartTime, udp.Session.AdjustedSessionStart, TimeFormatOption, false) : "",
                    udp.Process.HasEnded ? GetDateTimeString(udp.Process.EndTime, udp.Session.AdjustedSessionStart, TimeFormatOption, false) : "",
                    (udp.Process.IsNew && udp.Process.HasEnded) ? (udp.Process.EndTime - udp.Process.StartTime).TotalSeconds : "",
                    udp.Connection.LocalIpAndPort.Address,
                    udp.Connection.LocalIpAndPort.Port,
                    udp.Connection.RemoteIpAndPort.Address,
                    udp.Connection.RemoteIpAndPort.Port,
                    udp.Protocol,
                    "0x" + udp.Connection.Endpoint.ToString("X"),
                    udp.Connection.DatagramsSent,
                    udp.Connection.BytesSent,
                    udp.Connection.DatagramsReceived,
                    udp.Connection.BytesReceived,
                    FormatTime(udp.Connection.TimeStampOpen, udp),
                    FormatTime(udp.Connection.TimeStampClose, udp),
                    FormatDuration(udp),
                    FormatTime(udp.Connection.FirstSent, udp),
                    FormatTime(udp.Connection.LastSent, udp),
                    FormatTime(udp.Connection.FirstReceived, udp),
                    FormatTime(udp.Connection.LastReceived, udp),
                    NoCmdLine ? "" : udp.Process.CommandLineNoExe);
            }
        }

        string FormatTime(DateTimeOffset? time, MatchData match)
        {
            return time == null ? "" : GetDateTimeString(time, match.Session.AdjustedSessionStart, TimeFormatOption, false);
        }

        /// <summary>
        /// Connection lifetime in seconds. Null when connect or disconnect time is missing or when the row is an aggregate of several connections.
        /// </summary>
        internal static double? GetDurationS(MatchData match)
        {
            return match.IsAggregate ? null : GetDurationS(match.Connection);
        }

        /// <summary>
        /// Connection lifetime in seconds. Null when connect or disconnect time is missing.
        /// </summary>
        internal static double? GetDurationS(NetworkConnection connection)
        {
            if (connection.TimeStampOpen == null || connection.TimeStampClose == null)
            {
                return null;
            }
            return (connection.TimeStampClose.Value - connection.TimeStampOpen.Value).TotalSeconds;
        }

        string FormatDuration(MatchData match)
        {
            double? durationS = GetDurationS(match);
            return durationS == null ? "" : durationS.Value.ToString($"F{OverridenOrDefaultTimePrecision}");
        }

        /// <summary>
        /// Aggregate connections into synthetic connections with summed byte/packet counts and earliest first/latest last send/receive times.
        /// <see cref="GroupByModes.SourceIpPortRemoteIp"/> groups by source IP:port and target IP, <see cref="GroupByModes.SourceIpRemoteIp"/> groups by source IP and target IP.
        /// TCP and UDP connections are never aggregated together.
        /// </summary>
        internal List<MatchData> AggregateConnections(IEnumerable<MatchData> matches)
        {
            List<MatchData> lret = new();

            Func<MatchData, (string Protocol, string LocalAddress, int LocalPort, string RemoteAddress)> keySelector =
                GroupBy == GroupByModes.SourceIpRemoteIp
                    ? (x => (x.Protocol, x.Connection.LocalIpAndPort.Address, 0, x.Connection.RemoteIpAndPort.Address))
                    : (x => (x.Protocol, x.Connection.LocalIpAndPort.Address, x.Connection.LocalIpAndPort.Port, x.Connection.RemoteIpAndPort.Address));

            foreach (var group in matches.GroupBy(keySelector))
            {
                List<MatchData> connections = group.ToList();

                NetworkConnection aggregated = new()
                {
                    Endpoint = 0,
                    LocalIpAndPort = new SocketConnection(group.Key.LocalAddress, group.Key.LocalPort),
                    RemoteIpAndPort = new SocketConnection(group.Key.RemoteAddress, 0),
                    ProcessIdx = ETWProcessIndex.Invalid,
                    BytesSent = (ulong)connections.Sum(x => (decimal)x.Connection.BytesSent),
                    BytesReceived = (ulong)connections.Sum(x => (decimal)x.Connection.BytesReceived),
                    DatagramsSent = connections.Sum(x => x.Connection.DatagramsSent),
                    DatagramsReceived = connections.Sum(x => x.Connection.DatagramsReceived),
                    TimeStampOpen = connections.Min(x => x.Connection.TimeStampOpen),
                    TimeStampClose = connections.Max(x => x.Connection.TimeStampClose),
                    FirstSent = connections.Min(x => x.Connection.FirstSent),
                    LastSent = connections.Max(x => x.Connection.LastSent),
                    FirstReceived = connections.Min(x => x.Connection.FirstReceived),
                    LastReceived = connections.Max(x => x.Connection.LastReceived),
                };

                ETWProcess[] distinctProcesses = connections.Select(x => x.Process).Where(x => x != null).Distinct().ToArray();
                MatchData first = connections[0];

                lret.Add(new MatchData
                {
                    Protocol = group.Key.Protocol,
                    Connection = aggregated,
                    Process = distinctProcesses.Length > 0 ? distinctProcesses[0] : first.Process,
                    Session = first.Session,
                    InputConnectionCount = connections.Count,
                    IsAggregate = true,
                    AggregateProcessLabel = distinctProcesses.Length == 1 ? distinctProcesses[0].GetProcessWithId(UsePrettyProcessName) : $"Multiple ({distinctProcesses.Length})",
                });
            }

            return lret;
        }

        string GetLocalEndpoint(MatchData match)
        {
            if (match.IsAggregate && GroupBy == GroupByModes.SourceIpRemoteIp)
            {
                return $"{match.Connection.LocalIpAndPort.Address}:*";
            }
            return match.Connection.LocalIpAndPort.ToString();
        }

        string GetRemoteEndpoint(MatchData match)
        {
            return match.IsAggregate ? $"{match.Connection.RemoteIpAndPort.Address}:* ({match.InputConnectionCount})" : match.Connection.RemoteIpAndPort.ToString();
        }

        private void PrintMatches(List<MatchData> data)
        {
            if (data.Count == 0)
            {
                ColorConsole.WriteEmbeddedColorLine("[yellow]No matching network connections found.[/yellow]");
                return;
            }

            List<KeyValuePair<string, List<MatchData>>> byFile = data.GroupBy(x => x.Session.FileName)
                .OrderBy(x => x.First().Session.SessionStart)
                .Select(x => new KeyValuePair<string, List<MatchData>>(x.Key, GroupBy != GroupByModes.None ? AggregateConnections(x) : x.ToList()))
                .ToList();

            MatchData[] allPrinted = byFile.SelectMany(x => x.Value.SortAscendingGetTopNLast(SortBy, x => x.Connection.BytesReceived + x.Connection.BytesSent, null, TopN)).ToArray();
            if (allPrinted.Length == 0)
            {
                ColorConsole.WriteEmbeddedColorLine("[yellow]No matching network connections found.[/yellow]");
                return;
            }

            int localIPLen = allPrinted.Max(x => GetLocalEndpoint(x).Length);
            int remoteIPLen = allPrinted.Max(x => GetRemoteEndpoint(x).Length);

            const int PacketCountWidth = 9;
            const int BytesCountWidth = 15;
            const int TotalColumnWidth = 22;
            int timeWidth = GetWidth(TimeFormatOption);

            MultiLineFormatter formatter = new(
            new()
            {
                Title = "Source IP/Port -> Destination IP/Port",
                Name = Col_Connection,
                Enabled = GetEnable(Col_Connection),
                DataWidth = localIPLen + remoteIPLen + " -> ".Length + 1,
                Color = ConsoleColor.Yellow,
            }, new()
            {
                Title = "Protocol",
                Name = Col_Protocol,
                Enabled = GetEnable(Col_Protocol),
                DataWidth = 4,
                Color = ConsoleColor.Cyan,
            }, new()
            {
                Title = "Received Packets",
                Name = Col_ReceivedPackets,
                Enabled = GetEnable(Col_ReceivedPackets),
                DataWidth = PacketCountWidth,
                Color = ConsoleColor.Green,
            }, new()
            {
                Title = "Sent Packets",
                Name = Col_SentPackets,
                Enabled = GetEnable(Col_SentPackets),
                DataWidth = PacketCountWidth,
                Color = ConsoleColor.Red,
            }, new()
            {
                Title = "Received Bytes",
                Name = Col_ReceivedBytes,
                Enabled = GetEnable(Col_ReceivedBytes),
                DataWidth = BytesCountWidth + " B".Length,
                Color = ConsoleColor.Green,
            }, new()
            {
                Title = "Sent Bytes",
                Name = Col_SentBytes,
                Enabled = GetEnable(Col_SentBytes),
                DataWidth = BytesCountWidth + " B".Length,
                Color = ConsoleColor.Red,
            }, new()
            {
                Title = "Total" + ((SortOrder == SortOrders.TotalCount) ? " Packets" : (SortOrder == SortOrders.TotalSize) ? " Bytes" : ""),
                Name = Col_Total,
                Enabled = GetEnable(Col_Total),
                DataWidth = TotalColumnWidth,
                Color = ConsoleColor.Red,
            }, new()
            {
                Title = "Connect Time",
                Name = Col_ConnectTime,
                Enabled = GetEnable(Col_ConnectTime),
                DataWidth = timeWidth + 1,
            }, new()
            {
                Title = "Disconnect Time",
                Name = Col_DisconnectTime,
                Enabled = GetEnable(Col_DisconnectTime),
                DataWidth = timeWidth + 1,
            }, new()
            {
                Title = "Duration",
                Name = Col_Duration,
                Enabled = GetEnable(Col_Duration),
                DataWidth = 6 + 1 + OverridenOrDefaultTimePrecision,
            }, new()
            {
                Title = "FirstSent Time",
                Name = Col_FirstSentTime,
                Enabled = GetEnable(Col_FirstSentTime),
                DataWidth = timeWidth + 1,
                Color = ConsoleColor.Red,
            }, new()
            {
                Title = "LastSent Time",
                Name = Col_LastSentTime,
                Enabled = GetEnable(Col_LastSentTime),
                DataWidth = timeWidth + 1,
                Color = ConsoleColor.Red,
            }, new()
            {
                Title = "FirstReceived Time",
                Name = Col_FirstReceivedTime,
                Enabled = GetEnable(Col_FirstReceivedTime),
                DataWidth = timeWidth + 1,
                Color = ConsoleColor.Green,
            }, new()
            {
                Title = "LastReceived Time",
                Name = Col_LastReceivedTime,
                Enabled = GetEnable(Col_LastReceivedTime),
                DataWidth = timeWidth + 1,
                Color = ConsoleColor.Green,
            }, new()
            {
                Title = "Endpoint/TCB",
                Name = Col_Endpoint,
                Enabled = GetEnable(Col_Endpoint),
                DataWidth = PointerWidth + 3,
                Color = ConsoleColor.Green,
            }, new()
            {
                Title = "Process ",
                Color = ConsoleColor.Magenta,
            }, new()
            {
                Title = "Tags ",
                Color = ConsoleColor.Gray,
            }, new()
            {
                Title = "CmdLine",
                Color = ConsoleColor.DarkCyan,
            });

            formatter.PrintHeader();

            foreach (var file in byFile)
            {
                ColorConsole.WriteEmbeddedColorLine($"{file.Value.First().Session.SessionStart,-22} {GetPrintFileName(file.Key)} {file.Value.First().Session.Baseline}", ConsoleColor.Cyan);

                int totalDatagramsReceived = 0;
                int totalDatagramsSent = 0;
                ulong totalBytesReceived = 0;
                ulong totalBytesSent = 0;
                int totalConnections = 0;
                int printed = 0;

                foreach (MatchData match in file.Value.SortAscendingGetTopNLast(SortBy, x => x.Connection.BytesReceived + x.Connection.BytesSent, null, TopN))
                {
                    totalDatagramsReceived += match.Connection.DatagramsReceived;
                    totalDatagramsSent += match.Connection.DatagramsSent;
                    totalBytesReceived += match.Connection.BytesReceived;
                    totalBytesSent += match.Connection.BytesSent;
                    totalConnections += match.InputConnectionCount;
                    printed++;

                    if (ShowTotal == TotalModes.Total)  // omit connection details in total mode
                    {
                        continue;
                    }

                    formatter.Print(true,
                        $"{GetLocalEndpoint(match).WithWidth(localIPLen)} -> {GetRemoteEndpoint(match).WithWidth(remoteIPLen)}",
                        match.Protocol,
                        match.Connection.DatagramsReceived.WithDigitGrouping(),
                        match.Connection.DatagramsSent.WithDigitGrouping(),
                        match.Connection.BytesReceived.WithDigitGrouping() + " B",
                        match.Connection.BytesSent.WithDigitGrouping() + " B",
                        GetTotalString(match),
                        FormatTime(match.Connection.TimeStampOpen, match),
                        FormatTime(match.Connection.TimeStampClose, match),
                        FormatDuration(match),
                        FormatTime(match.Connection.FirstSent, match),
                        FormatTime(match.Connection.LastSent, match),
                        FormatTime(match.Connection.FirstReceived, match),
                        FormatTime(match.Connection.LastReceived, match),
                        match.IsAggregate ? "" : $"0x{"X".WidthFormat(match.Connection.Endpoint, PointerWidth)}",
                        match.IsAggregate ? match.AggregateProcessLabel : match.Process.GetProcessWithId(UsePrettyProcessName),
                        match.IsAggregate ? "" : GetProcessTags(match.Process, match.Session.AdjustedSessionStart),
                        match.IsAggregate || NoCmdLine ? "" : match.Process.CommandLineNoExe);
                }

                if (IsSummary && printed > 1 && totalConnections > 1)
                {
                    int emptyWidth = formatter.Columns[0].DataWidth + 1;
                    ColorConsole.WriteEmbeddedColorLine(
                        $"{"N0".WidthFormat("", emptyWidth - 8)}[red]Total's:[/red]" +
                        $"[green]{"N0".WidthFormat(totalDatagramsReceived, PacketCountWidth)} {"N0".WidthFormat(totalBytesReceived, BytesCountWidth)} Bytes [/green]" +
                        $"[red]{"N0".WidthFormat(totalDatagramsSent, PacketCountWidth)} {"N0".WidthFormat(totalBytesSent, BytesCountWidth)} Bytes [/red]" +
                        $"[red] Total Connection's accessed: [/red][cyan]{totalConnections}[/cyan]");
                }
            }
        }

        bool PassesIpPortFilters(SocketConnection localIPAndPort, SocketConnection remoteIPAndPort)
        {
            if (IpPortFilter.Value?.Invoke(localIPAndPort.ToString() + remoteIPAndPort.ToString()) == false)
            {
                return false;
            }

            if (SourceIpPortFilter.Value?.Invoke(localIPAndPort.ToString()) == false)
            {
                return false;
            }

            if (RemoteIpPortFilter.Value?.Invoke(remoteIPAndPort.ToString()) == false)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Check if a connection matches all connection filters.
        /// </summary>
        internal bool IsMatching(NetworkConnection connection, DateTimeOffset sessionStart, DateTimeOffset sessionEnd)
        {
            if (!PassesIpPortFilters(connection.LocalIpAndPort, connection.RemoteIpAndPort))
            {
                return false;
            }

            if (!MinMaxSentBytes.IsWithin(connection.BytesSent) ||
                !MinMaxReceivedBytes.IsWithin(connection.BytesReceived) ||
                !MinMaxBytes.IsWithin(connection.BytesSent + connection.BytesReceived))
            {
                return false;
            }

            if (!MinMaxSentPackets.IsWithin((ulong)connection.DatagramsSent) ||
                !MinMaxReceivedPackets.IsWithin((ulong)connection.DatagramsReceived) ||
                !MinMaxPackets.IsWithin((ulong)(connection.DatagramsSent + connection.DatagramsReceived)))
            {
                return false;
            }

            if (!MinMaxSentS.IsWithin(((connection.LastSent ?? sessionStart) - sessionStart).TotalSeconds) ||
                !MinMaxReceivedS.IsWithin(((connection.LastReceived ?? sessionStart) - sessionStart).TotalSeconds) ||
                !MinMaxFirstSentS.IsWithin(((connection.FirstSent ?? sessionStart) - sessionStart).TotalSeconds) ||
                !MinMaxFirstReceivedS.IsWithin(((connection.FirstReceived ?? sessionStart) - sessionStart).TotalSeconds))
            {
                return false;
            }

            if (EndpointFilter.Value?.Invoke("0x" + connection.Endpoint.ToString("X")) == false)
            {
                return false;
            }

            if (!MinMaxConnect.IsWithin(((connection.TimeStampOpen ?? sessionStart) - sessionStart).TotalSeconds) ||
                !MinMaxDisconnect.IsWithin(((connection.TimeStampClose ?? sessionStart) - sessionStart).TotalSeconds))
            {
                return false;
            }

            DateTimeOffset start = connection.TimeStampOpen ?? DateTimeOffset.MinValue;
            DateTimeOffset end = connection.TimeStampClose ?? sessionEnd;
            if (!MinMaxConnectionDurationS.IsWithin((end - start).TotalSeconds))
            {
                return false;
            }

            return true;
        }

        private List<MatchData> ReadFileData()
        {
            if (myUTestData != null)
            {
                return myUTestData;
            }

            var lret = new List<MatchData>();

            Lazy<SingleTest>[] runData = GetTestRuns(true, SingleTestCaseFilter, TestFileFilter);
            WarnIfNoTestRunsFound(runData);

            foreach (var test in runData)
            {
                foreach (TestDataFile file in test.Value.Files)
                {
                    ETWSession session = new()
                    {
                        FileName = file.FileName,
                        TestName = file.TestName,
                        TestDurationInMs = file.DurationInMs,
                        SessionStart = file.Extract.SessionStart,
                        Baseline = file.Extract.MainModuleVersion?.ToString() ?? "",
                        ZeroTimeS = GetZeroTimeInS(file.Extract),
                    };

                    if (Protocols.HasFlag(NetworkProtocols.TCP))
                    {
                        if (file?.Extract?.Network?.TcpData?.Connections?.Count == null)
                        {
                            ColorConsole.WriteError($"Warning: File {GetPrintFileName(file.FileName)} does not contain Tcp data.");
                        }
                        else
                        {
                            AddMatches(lret, file, session, "TCP", file.Extract.Network.TcpData.Connections.Select(NetworkConnection.FromTcp));
                        }
                    }

                    if (Protocols.HasFlag(NetworkProtocols.UDP))
                    {
                        if (file?.Extract?.Network?.UdpData?.Connections?.Count == null)
                        {
                            ColorConsole.WriteError($"Warning: File {GetPrintFileName(file.FileName)} does not contain Udp data.");
                        }
                        else
                        {
                            AddMatches(lret, file, session, "UDP", file.Extract.Network.UdpData.Connections.Select(NetworkConnection.FromUdp));
                        }
                    }
                }
            }

            return lret;
        }

        void AddMatches(List<MatchData> lret, TestDataFile file, ETWSession session, string protocol, IEnumerable<NetworkConnection> connections)
        {
            foreach (NetworkConnection connection in connections)
            {
                ETWProcess process = file.Extract.GetProcess(connection.ProcessIdx);
                if (connection.ProcessIdx != ETWProcessIndex.Invalid && !IsMatchingProcessAndCmdLine(file, process.ToProcessKey()))
                {
                    continue;
                }

                if (!IsMatching(connection, file.Extract.SessionStart, file.Extract.SessionEnd))
                {
                    continue;
                }

                lret.Add(new MatchData
                {
                    Protocol = protocol,
                    Connection = connection,
                    Process = process,
                    Session = session,
                    InputConnectionCount = 1,
                });
            }
        }

        decimal SortBy(MatchData match)
        {
            NetworkConnection connection = match.Connection;

            return SortOrder switch
            {
                SortOrders.ReceivedSize => connection.BytesReceived,
                SortOrders.ReceivedCount => connection.DatagramsReceived,
                SortOrders.SentSize => connection.BytesSent,
                SortOrders.SentCount => connection.DatagramsSent,
                SortOrders.TotalCount => connection.DatagramsReceived + connection.DatagramsSent,
                SortOrders.ConnectTime => connection.TimeStampOpen?.Ticks ?? 0,
                SortOrders.DisconnectTime => connection.TimeStampClose?.Ticks ?? 0,
                SortOrders.FirstSentTime => connection.FirstSent?.Ticks ?? 0,
                SortOrders.LastSentTime => connection.LastSent?.Ticks ?? 0,
                SortOrders.FirstReceivedTime => connection.FirstReceived?.Ticks ?? 0,
                SortOrders.LastReceivedTime => connection.LastReceived?.Ticks ?? 0,
                _ => connection.BytesReceived + connection.BytesSent,
            };
        }

        string GetTotalString(MatchData data)
        {
            return SortOrder switch
            {
                SortOrders.TotalCount => (data.Connection.DatagramsReceived + data.Connection.DatagramsSent).WithDigitGrouping(),
                SortOrders.TotalSize => (data.Connection.BytesReceived + data.Connection.BytesSent).WithDigitGrouping() + " Bytes",
                _ => "",
            };
        }

        public class MatchData
        {
            public ETWSession Session { get; internal set; }

            /// <summary>
            /// TCP or UDP
            /// </summary>
            public string Protocol { get; internal set; } = "UDP";
            public NetworkConnection Connection { get; internal set; }
            public ETWProcess Process { get; internal set; }
            public int InputConnectionCount { get; internal set; }

            /// <summary>
            /// True when this row is an aggregate of several connections (e.g. -GroupBy SourceIpPortRemoteIp).
            /// </summary>
            public bool IsAggregate { get; internal set; }

            /// <summary>
            /// Process column text for aggregated rows.
            /// </summary>
            public string AggregateProcessLabel { get; internal set; }
        }
    }
}
