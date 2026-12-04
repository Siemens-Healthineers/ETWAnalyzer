//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using ETWAnalyzer.Extract.Network.Tcp;
using ETWAnalyzer.TraceProcessorHelpers;
using Microsoft.Windows.EventTracing.Events;
using System;

namespace ETWAnalyzer.Extractors.TCP
{
    /// <summary>
    /// Common fields of the UdpEndpointSendMessages (1169) and UdpEndpointReceiveMessages (1170) events of Microsoft-Windows-TCPIP.
    /// Fields: Endpoint:Pointer, NumMessages:UInt32, NumBytes:UInt32, LocalSockAddrLength:UInt32, LocalSockAddr:Binary, RemoteSockAddrLength:UInt32, RemoteSockAddr:Binary, Pid:UInt32, ProcessStartKey:UInt64
    /// </summary>
    internal abstract class UdpEndpointMessages
    {
        public ulong Endpoint { get; }
        public uint NumMessages { get; }
        public uint NumBytes { get; }
        public SocketConnection LocalIpAndPort { get; }
        public SocketConnection RemoteIpAndPort { get; }
        public uint Pid { get; }
        public ulong ProcessStartKey { get; }
        public uint EventProcessId { get; }
        public DateTimeOffset Timestamp { get; }

        protected UdpEndpointMessages(IGenericEvent ev)
        {
            Endpoint = (ulong)ev.Fields[TcpETWConstants.EndpointField].AsAddress.Value;
            NumMessages = ev.Fields[TcpETWConstants.NumMessagesField].AsUInt32;
            NumBytes = ev.Fields[TcpETWConstants.NumBytesField].AsUInt32;
            LocalIpAndPort = ev.Fields[TcpETWConstants.LocalSockAddrField].GetSocketConnection();
            RemoteIpAndPort = ev.Fields[TcpETWConstants.RemoteSockAddrField].GetSocketConnection();
            Pid = ev.Fields[TcpETWConstants.PidField].AsUInt32;
            if (ev.Fields.ContainsKey(TcpETWConstants.ProcessStartKey))
            {
                ProcessStartKey = ev.Fields[TcpETWConstants.ProcessStartKey].AsUInt64;
            }
            EventProcessId = ev.ProcessId;
            Timestamp = ev.Timestamp.ConvertToTime();
        }

        public override string ToString()
        {
            return $"{GetType().Name} Local: {LocalIpAndPort} Remote: {RemoteIpAndPort} Messages: {NumMessages} Bytes: {NumBytes} Pid: {Pid} Endpoint: 0x{Endpoint:X}";
        }
    }

    /// <summary>
    /// UdpEndpointSendMessages (1169) event which is logged when UDP datagrams are sent.
    /// </summary>
    internal class UdpEndpointSendMessages : UdpEndpointMessages
    {
        public UdpEndpointSendMessages(IGenericEvent ev) : base(ev)
        {
        }
    }

    /// <summary>
    /// UdpEndpointReceiveMessages (1170) event which is logged when UDP datagrams are received.
    /// </summary>
    internal class UdpEndpointReceiveMessages : UdpEndpointMessages
    {
        public UdpEndpointReceiveMessages(IGenericEvent ev) : base(ev)
        {
        }
    }
}
