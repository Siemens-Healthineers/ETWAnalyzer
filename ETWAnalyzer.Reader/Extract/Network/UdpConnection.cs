//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using ETWAnalyzer.Extract.Network.Tcp;
using System;

namespace ETWAnalyzer.Extract.Network
{
    /// <summary>
    /// UDP traffic of one socket endpoint to one remote address aggregated from the UdpEndpointSendMessages (1169)
    /// and UdpEndpointReceiveMessages (1170) events of the Microsoft-Windows-TCPIP ETW provider. Open/close times are
    /// taken from the UdpBindEndpointComplete (1396) and UdpCloseEndpointBound (1397) events of the same endpoint lifetime.
    /// </summary>
    public interface IUdpConnection
    {
        /// <summary>
        /// Kernel UDP endpoint pointer which identifies the socket.
        /// </summary>
        ulong Endpoint { get; }

        /// <summary>
        /// Local IP and port
        /// </summary>
        SocketConnection LocalIpAndPort { get; }

        /// <summary>
        /// Remote IP and port
        /// </summary>
        SocketConnection RemoteIpAndPort { get; }

        /// <summary>
        /// Index to <see cref="IETWExtract.Processes"/> array or Invalid if no matching process could be found.
        /// </summary>
        ETWProcessIndex ProcessIdx { get; }

        /// <summary>
        /// Time when the UDP endpoint was bound (UdpBindEndpointComplete). Null when the endpoint was already bound at trace start.
        /// </summary>
        DateTimeOffset? TimeStampOpen { get; }

        /// <summary>
        /// Time when the UDP endpoint was closed (UdpCloseEndpointBound). Null when the endpoint was still open at trace end.
        /// </summary>
        DateTimeOffset? TimeStampClose { get; }

        /// <summary>
        /// Sent bytes
        /// </summary>
        ulong BytesSent { get; }

        /// <summary>
        /// Number of send events
        /// </summary>
        int DatagramsSent { get; }

        /// <summary>
        /// Received bytes
        /// </summary>
        ulong BytesReceived { get; }

        /// <summary>
        /// Number of receive events
        /// </summary>
        int DatagramsReceived { get; }

        /// <summary>
        /// Time when data was first sent
        /// </summary>
        DateTimeOffset? FirstSent { get; }

        /// <summary>
        /// Time when data was last sent
        /// </summary>
        DateTimeOffset? LastSent { get; }

        /// <summary>
        /// Time when data was first received
        /// </summary>
        DateTimeOffset? FirstReceived { get; }

        /// <summary>
        /// Time when data was last received
        /// </summary>
        DateTimeOffset? LastReceived { get; }
    }

    /// <summary>
    /// UDP traffic of one socket endpoint to one remote address. Serialized to Json.
    /// </summary>
    public class UdpConnection : IUdpConnection
    {
        /// <inheritdoc/>
        public ulong Endpoint { get; set; }

        /// <inheritdoc/>
        public SocketConnection LocalIpAndPort { get; set; }

        /// <inheritdoc/>
        public SocketConnection RemoteIpAndPort { get; set; }

        /// <inheritdoc/>
        public ETWProcessIndex ProcessIdx { get; set; } = ETWProcessIndex.Invalid;

        /// <inheritdoc/>
        public DateTimeOffset? TimeStampOpen { get; set; }

        /// <inheritdoc/>
        public DateTimeOffset? TimeStampClose { get; set; }

        /// <inheritdoc/>
        public ulong BytesSent { get; set; }

        /// <inheritdoc/>
        public int DatagramsSent { get; set; }

        /// <inheritdoc/>
        public ulong BytesReceived { get; set; }

        /// <inheritdoc/>
        public int DatagramsReceived { get; set; }

        /// <inheritdoc/>
        public DateTimeOffset? FirstSent { get; set; }

        /// <inheritdoc/>
        public DateTimeOffset? LastSent { get; set; }

        /// <inheritdoc/>
        public DateTimeOffset? FirstReceived { get; set; }

        /// <inheritdoc/>
        public DateTimeOffset? LastReceived { get; set; }

        /// <summary>
        /// Get debugging string representation
        /// </summary>
        public override string ToString()
        {
            return $"Local: {LocalIpAndPort} Remote: {RemoteIpAndPort} Sent: {DatagramsSent}/{BytesSent} Bytes Received: {DatagramsReceived}/{BytesReceived} Bytes Endpoint: 0x{Endpoint:X}";
        }
    }
}
