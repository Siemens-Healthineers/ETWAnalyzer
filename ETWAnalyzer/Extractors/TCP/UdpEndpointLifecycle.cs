//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using ETWAnalyzer.Extract.Network.Tcp;
using ETWAnalyzer.TraceProcessorHelpers;
using Microsoft.Windows.EventTracing.Events;
using System;

namespace ETWAnalyzer.Extractors.TCP
{
    /// <summary>
    /// UdpBindEndpointComplete (1396) event which is logged when a UDP endpoint is bound to a local address.
    /// Fields: LocalAddressLength:UInt32, LocalAddress:Binary, Status:UInt32, Endpoint:Pointer, Pid:UInt32, ProcessStartKey:UInt64
    /// </summary>
    internal class UdpBindEndpointComplete
    {
        public ulong Endpoint { get; }
        public SocketConnection LocalIpAndPort { get; }
        public uint Status { get; }
        public uint Pid { get; }
        public DateTimeOffset Timestamp { get; }

        public UdpBindEndpointComplete(IGenericEvent ev)
        {
            Endpoint = (ulong)ev.Fields[TcpETWConstants.EndpointField].AsAddress.Value;
            LocalIpAndPort = ev.Fields[TcpETWConstants.LocalAddressField].GetSocketConnection();
            Status = ev.Fields[TcpETWConstants.StatusField].AsUInt32;
            Pid = ev.Fields[TcpETWConstants.PidField].AsUInt32;
            Timestamp = ev.Timestamp.ConvertToTime();
        }

        public override string ToString()
        {
            return $"Bind Local: {LocalIpAndPort} Pid: {Pid} Endpoint: 0x{Endpoint:X}";
        }
    }

    /// <summary>
    /// UdpCloseEndpointBound (1397) or UdpCloseEndpointUnBound (1398) event which is logged when a UDP endpoint is closed.
    /// The local address is not parsed because it is empty for unbound endpoints.
    /// Fields: LocalAddressLength:UInt32, LocalAddress:Binary, Status:UInt32, Endpoint:Pointer
    /// </summary>
    internal class UdpCloseEndpoint
    {
        public ulong Endpoint { get; }
        public bool WasBound { get; }
        public DateTimeOffset Timestamp { get; }

        public UdpCloseEndpoint(IGenericEvent ev)
        {
            Endpoint = (ulong)ev.Fields[TcpETWConstants.EndpointField].AsAddress.Value;
            WasBound = ev.Id == TcpETWConstants.UdpCloseEndpointBound;
            Timestamp = ev.Timestamp.ConvertToTime();
        }

        public override string ToString()
        {
            return $"Close Bound: {WasBound} Endpoint: 0x{Endpoint:X}";
        }
    }

    /// <summary>
    /// Lifetime of a bound UDP endpoint. Endpoint pointers are reused after close, so traffic is matched to a lifetime by time.
    /// Open is null when the endpoint was already bound at trace start, Close is null when it was still open at trace end.
    /// </summary>
    internal class UdpEndpointLifetime
    {
        public DateTimeOffset? Open { get; set; }
        public DateTimeOffset? Close { get; set; }

        public bool Contains(DateTimeOffset time)
        {
            return (Open == null || Open.Value <= time) && (Close == null || time <= Close.Value);
        }
    }
}
