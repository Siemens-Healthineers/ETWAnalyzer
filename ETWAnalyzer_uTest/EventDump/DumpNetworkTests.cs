using ETWAnalyzer.Commands;
using ETWAnalyzer.EventDump;
using ETWAnalyzer.Extract;
using ETWAnalyzer.Extract.Network;
using ETWAnalyzer.Extract.Network.Tcp;
using ETWAnalyzer.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static ETWAnalyzer.EventDump.DumpNetwork;

namespace ETWAnalyzer_uTest.EventDump
{
    public class DumpNetworkTests
    {
        static readonly DateTimeOffset T0 = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Network_Dump_Command_Is_Parsed()
        {
            var args = new string[] { "-dump", "Network", "-GroupBy", "SourceIpRemoteIp", "-RemoteIpPort", "*:53", "-SortBy", "FirstSentTime", "-Column", "Endpoint;Protocol" };
            DumpCommand dump = (DumpCommand)CommandFactory.CreateCommand(args);
            dump.Parse();
            dump.Run();
            DumpNetwork networkDumper = (DumpNetwork)dump.myCurrentDumper;

            Assert.Equal(DumpCommand.GroupByModes.SourceIpRemoteIp, networkDumper.GroupBy);
            Assert.Equal(DumpCommand.SortOrders.FirstSentTime, networkDumper.SortOrder);
            Assert.True(networkDumper.RemoteIpPortFilter.Value("10.0.0.1:53"));
            Assert.False(networkDumper.RemoteIpPortFilter.Value("10.0.0.1:443"));
        }

        [Theory]
        [InlineData("tcp", "TCP")]
        [InlineData("UDP", "UDP")]
        [InlineData("All", "All")]
        public void Protocol_Argument_Is_Parsed(string value, string expected)
        {
            DumpCommand dump = (DumpCommand)CommandFactory.CreateCommand(new string[] { "-dump", "Network", "-Protocol", value });
            dump.Parse();
            dump.Run();

            Assert.Equal(expected, ((DumpNetwork)dump.myCurrentDumper).Protocols.ToString());
        }

        [Fact]
        public void Duration_Is_Only_Available_When_Connect_And_Disconnect_Exist()
        {
            NetworkConnection connection = CreateConnection("1.2.3.4", 53, 40000, sent: 1, bytesSent: 10, received: 1, bytesReceived: 10, firstS: 2.1, lastS: 3.9);  // open 2s, close 4s
            MatchData match = CreateMatch(connection);

            Assert.Equal(2.0d, DumpNetwork.GetDurationS(match).Value, 6);

            connection.TimeStampClose = null;
            Assert.Null(DumpNetwork.GetDurationS(match));

            connection.TimeStampClose = T0.AddSeconds(4);
            connection.TimeStampOpen = null;
            Assert.Null(DumpNetwork.GetDurationS(match));

            connection.TimeStampOpen = T0.AddSeconds(2);
            match.IsAggregate = true;
            Assert.Null(DumpNetwork.GetDurationS(match));
        }

        [Fact]
        public void FirstTime_And_Endpoint_Filters()
        {
            NetworkConnection connection = CreateConnection("1.2.3.4", 53, 40000, sent: 1, bytesSent: 10, received: 1, bytesReceived: 10, firstS: 2.1, lastS: 3.9);  // open 2s, close 4s, endpoint 0x1000
            DateTimeOffset end = T0.AddSeconds(10);

            Assert.True(new DumpNetwork { MinMaxFirstSentS = new MinMaxRange<double>(2, 3) }.IsMatching(connection, T0, end));
            Assert.False(new DumpNetwork { MinMaxFirstReceivedS = new MinMaxRange<double>(3, 4) }.IsMatching(connection, T0, end));
            Assert.True(new DumpNetwork { EndpointFilter = new KeyValuePair<string, Func<string, bool>>("0x1000", Matcher.CreateMatcher("0x1000")) }.IsMatching(connection, T0, end));
            Assert.False(new DumpNetwork { EndpointFilter = new KeyValuePair<string, Func<string, bool>>("0x2000", Matcher.CreateMatcher("0x2000")) }.IsMatching(connection, T0, end));
        }

        [Fact]
        public void Udp_Dump_Command_Is_Not_Supported()
        {
            DumpCommand dump = (DumpCommand)CommandFactory.CreateCommand(new string[] { "-dump", "UDP" });
            Assert.Throws<NotSupportedException>(() => dump.Parse());
        }

        [Fact]
        public void Tcp_Connection_Is_Mapped_To_Network_Connection()
        {
            TcpConnectionStatistics stats = new(T0.AddSeconds(3), T0.AddSeconds(4), null, null, null, null, null, null, null, null, null, null);
            TcpConnection tcp = new(0x5000, new SocketConnection("10.0.0.1", 5000), new SocketConnection("1.2.3.4", 443), T0.AddSeconds(1), T0.AddSeconds(5), "Internet",
                bytesSent: 100, datagramsSent: 2, bytesReceived: 300, datagramsReceived: 4, (ETWProcessIndex)1, null, stats);

            NetworkConnection connection = NetworkConnection.FromTcp(tcp);

            Assert.Equal(0x5000ul, connection.Endpoint);
            Assert.Equal("10.0.0.1:5000", connection.LocalIpAndPort.ToString());
            Assert.Equal("1.2.3.4:443", connection.RemoteIpAndPort.ToString());
            Assert.Equal((ETWProcessIndex)1, connection.ProcessIdx);
            Assert.Equal(T0.AddSeconds(1), connection.TimeStampOpen);
            Assert.Equal(T0.AddSeconds(5), connection.TimeStampClose);
            Assert.Equal(100ul, connection.BytesSent);
            Assert.Equal(2, connection.DatagramsSent);
            Assert.Equal(300ul, connection.BytesReceived);
            Assert.Equal(4, connection.DatagramsReceived);
            Assert.Equal(T0.AddSeconds(3), connection.LastSent);
            Assert.Equal(T0.AddSeconds(4), connection.LastReceived);
            Assert.Null(connection.FirstSent);
            Assert.Null(connection.FirstReceived);
        }

        [Fact]
        public void Aggregation_Never_Merges_Tcp_And_Udp()
        {
            DumpNetwork dumper = new() { GroupBy = DumpCommand.GroupByModes.SourceIpRemoteIp };

            MatchData udp = CreateMatch(CreateConnection("1.2.3.4", 53, 40000, sent: 1, bytesSent: 10, received: 1, bytesReceived: 20, firstS: 1, lastS: 2), "UDP");
            MatchData tcp = CreateMatch(CreateConnection("1.2.3.4", 443, 40001, sent: 2, bytesSent: 30, received: 2, bytesReceived: 40, firstS: 1, lastS: 2), "TCP");

            List<MatchData> result = dumper.AggregateConnections(new[] { udp, tcp });

            Assert.Equal(2, result.Count);
            Assert.Equal(10ul, result.Single(x => x.Protocol == "UDP").Connection.BytesSent);
            Assert.Equal(30ul, result.Single(x => x.Protocol == "TCP").Connection.BytesSent);
        }

        static NetworkConnection CreateConnection(string remoteAddress, int remotePort, int localPort, int sent, ulong bytesSent, int received, ulong bytesReceived, double firstS, double lastS)
        {
            return new NetworkConnection
            {
                Endpoint = 0x1000,
                LocalIpAndPort = new SocketConnection("10.0.0.1", localPort),
                RemoteIpAndPort = new SocketConnection(remoteAddress, remotePort),
                ProcessIdx = ETWProcessIndex.Invalid,
                TimeStampOpen = T0.AddSeconds(firstS - 0.1),
                TimeStampClose = T0.AddSeconds(lastS + 0.1),
                DatagramsSent = sent,
                BytesSent = bytesSent,
                DatagramsReceived = received,
                BytesReceived = bytesReceived,
                FirstSent = sent > 0 ? T0.AddSeconds(firstS) : null,
                LastSent = sent > 0 ? T0.AddSeconds(lastS) : null,
                FirstReceived = received > 0 ? T0.AddSeconds(firstS) : null,
                LastReceived = received > 0 ? T0.AddSeconds(lastS) : null,
            };
        }

        static MatchData CreateMatch(NetworkConnection connection, string protocol = "UDP")
        {
            return new MatchData
            {
                Protocol = protocol,
                Connection = connection,
                Session = new DumpTcp.ETWSession { FileName = "test.json7z" },
                InputConnectionCount = 1,
            };
        }

        [Fact]
        public void AggregateBySourceIpRemoteIp_Sums_Counts_And_Keeps_First_Last_Times()
        {
            DumpNetwork dumper = new() { GroupBy = DumpCommand.GroupByModes.SourceIpRemoteIp };

            MatchData m1 = CreateMatch(CreateConnection("1.2.3.4", 53, 40000, sent: 2, bytesSent: 100, received: 2, bytesReceived: 400, firstS: 1, lastS: 2));
            MatchData m2 = CreateMatch(CreateConnection("1.2.3.4", 123, 40001, sent: 3, bytesSent: 30, received: 0, bytesReceived: 0, firstS: 0.5, lastS: 5));
            MatchData m3 = CreateMatch(CreateConnection("5.6.7.8", 53, 40002, sent: 1, bytesSent: 10, received: 1, bytesReceived: 20, firstS: 3, lastS: 3));

            List<MatchData> result = dumper.AggregateConnections(new[] { m1, m2, m3 });

            Assert.Equal(2, result.Count);
            MatchData g1 = result.Find(x => x.Connection.RemoteIpAndPort.Address == "1.2.3.4");
            Assert.True(g1.IsAggregate);
            Assert.Equal(2, g1.InputConnectionCount);
            Assert.Equal(5, g1.Connection.DatagramsSent);
            Assert.Equal(130UL, g1.Connection.BytesSent);
            Assert.Equal(2, g1.Connection.DatagramsReceived);
            Assert.Equal(400UL, g1.Connection.BytesReceived);
            Assert.Equal(T0.AddSeconds(0.5), g1.Connection.FirstSent);
            Assert.Equal(T0.AddSeconds(5), g1.Connection.LastSent);
            Assert.Equal(T0.AddSeconds(1), g1.Connection.FirstReceived);
            Assert.Equal(T0.AddSeconds(2), g1.Connection.LastReceived);
            Assert.Equal(T0.AddSeconds(0.4), g1.Connection.TimeStampOpen);
            Assert.Equal(T0.AddSeconds(5.1), g1.Connection.TimeStampClose);
            Assert.Equal(0, g1.Connection.LocalIpAndPort.Port);
            Assert.Equal(0, g1.Connection.RemoteIpAndPort.Port);
        }

        [Fact]
        public void Packet_And_LastReceived_Filters_Find_Send_Only_Connections()
        {
            DumpNetwork dumper = new()
            {
                MinMaxSentPackets = new MinMaxRange<ulong>(1, null),
                MinMaxReceivedPackets = new MinMaxRange<ulong>(0, 0),
                MinMaxReceivedS = new MinMaxRange<double>(0, 0),
            };

            NetworkConnection sendOnly = CreateConnection("1.2.3.4", 53, 40000, sent: 2, bytesSent: 100, received: 0, bytesReceived: 0, firstS: 1, lastS: 2);
            NetworkConnection both = CreateConnection("1.2.3.4", 53, 40001, sent: 2, bytesSent: 100, received: 1, bytesReceived: 50, firstS: 1, lastS: 2);

            Assert.True(dumper.IsMatching(sendOnly, T0, T0.AddSeconds(10)));
            Assert.False(dumper.IsMatching(both, T0, T0.AddSeconds(10)));
        }

        [Fact]
        public void Connect_Disconnect_And_Duration_Filters_Use_Endpoint_Lifetime()
        {
            NetworkConnection connection = CreateConnection("1.2.3.4", 53, 40000, sent: 1, bytesSent: 10, received: 1, bytesReceived: 10, firstS: 2.1, lastS: 3.9);  // open 2s, close 4s

            Assert.True(new DumpNetwork { MinMaxConnect = new MinMaxRange<double>(1, 3) }.IsMatching(connection, T0, T0.AddSeconds(10)));
            Assert.False(new DumpNetwork { MinMaxConnect = new MinMaxRange<double>(3, 5) }.IsMatching(connection, T0, T0.AddSeconds(10)));
            Assert.True(new DumpNetwork { MinMaxDisconnect = new MinMaxRange<double>(3, 5) }.IsMatching(connection, T0, T0.AddSeconds(10)));
            Assert.True(new DumpNetwork { MinMaxConnectionDurationS = new MinMaxRange<double>(1, 3) }.IsMatching(connection, T0, T0.AddSeconds(10)));
            Assert.False(new DumpNetwork { MinMaxConnectionDurationS = new MinMaxRange<double>(3, null) }.IsMatching(connection, T0, T0.AddSeconds(10)));

            connection.TimeStampClose = null; // still open at trace end => duration until session end
            Assert.True(new DumpNetwork { MinMaxConnectionDurationS = new MinMaxRange<double>(7, 9) }.IsMatching(connection, T0, T0.AddSeconds(10)));
        }
    }
}
