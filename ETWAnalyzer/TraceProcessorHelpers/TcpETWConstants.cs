//// SPDX-FileCopyrightText:  © 2023 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT



using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ETWAnalyzer.TraceProcessorHelpers
{
    /// <summary>
    /// Contains important event ids and field names of ETW provider Microsoft-Windows-TCPIP  which are used to parse ETW events for network troubleshooting.
    /// </summary>
    internal class TcpETWConstants
    {
        public const string ProviderName = "Microsoft-Windows-TCPIP";
        public static readonly Guid Guid = new Guid("2F07E2EE-15DB-40F1-90EF-9D7BA282188A");

        /// <summary>
        /// Fields: Tcb, NumBytes:UInt32, SeqNo:UInt32
        /// </summary>
        public const int TcpDataTransferReceive = 1074;

        /// <summary>
        /// Fields Tcb, Cwnd, SndWnd, BytesSent, SeqNo
        /// </summary>
        public const int TcpDataTransferSendId = 1332;

        /// <summary>
        /// Fields Tcb, Injected, NumBytes, SndNxt
        /// </summary>
        public const int TcpSendPosted = 1159;

        /// <summary>
        /// Tcb, Injected, NumBztes, SndNxt, 
        /// </summary>
        public const int TcpSendTransmitted = 1160;

        /// <summary>
        /// Fields LocalAddress, RemoteAddress, Status, ProcessId, Compartment, Tcb, ProcessStartKey,
        /// </summary>
        public const int TcpShutdownTcb = 1044;

        /// <summary>
        /// Fields: Tcb, SndUna, RexmitCount,SRTT,RTO 
        /// </summary>
        public const int TcpDataTransferRetransmitRound = 1351;

        /// <summary>
        /// Fields: Tcb, LocalAddress, RemoteAddress 
        /// </summary>
        public const int TcpRequestConnect = 1002;

        /// <summary>
        /// Fields: Tcb, TemplateType:UInt32 of TCPIP_TEMPLATE_TYPE_ValueMap, Context:String
        /// </summary>
        public const int TcpTemplateChanged = 1224;

        /// <summary>
        /// Fields: Tcb, SndUna, SndMax
        /// </summary>
        public const int TcpConnectionKeepAlive = 1188;

        public enum TCPIP_TEMPLATE_TYPES : UInt32
        {
            Internet = 0,
            DataCenter =1,
            Compat = 2,
            DataCenterCustom = 3,
            InternetCustom = 4,
            Default = 6,
            Automatic = 7,
        }

        /// <summary>
        /// TCP connection states of the TCPIP_STATE ValueMap which are logged e.g. by the TcpState field of
        /// TcpDataTransferRetransmitRound (1351). A retransmit in SynSent state is a connection request (SYN) retransmit
        /// while the other states belong to an already established connection.
        /// </summary>
        public enum TCPIP_STATE : UInt32
        {
            Closed = 0,
            Listen = 1,
            SynSent = 2,
            SynReceived = 3,
            Established = 4,
            FinWait1 = 5,
            FinWait2 = 6,
            CloseWait = 7,
            Closing = 8,
            LastAck = 9,
            TimeWait = 10,
            Max = 11,
        }
    
        /// <summary>
        /// Fields: Tcb, TemplateType:UInt32 of TCPIP_TEMPLATE_TYPE_ValueMap, MinRto:UInt32, EnableCwndRestart:UInt32, InitialCwnd:UInt32
        /// CongestionAlgorithm:UInt32 of TCP_CONGESTION_ALGORITHM_ValueMap, MaxDataRetransmissions:UInt32, DelayedAckTicks:UInt32
        /// DelayedAckFrequency:UInt32, Rack:UInt32, TailLossProbe:UInt32
        /// </summary>
        public const int TcpTemplateParameters = 1223;

        /// <summary>
        /// Logged when a connection enters loss recovery (fast retransmit). One event per recovery episode.
        /// Fields: Tcb:Pointer, SndUna:UInt32, SndMax:UInt32
        /// </summary>
        public const int TcpLossRecoveryEntry = 1078;

        /// <summary>
        /// Logged when the send tracker marks a sent segment for retransmission (fast retransmit, RACK, tail loss probe).
        /// Fields: Tcb:Pointer, Start:UInt32, End:UInt32, Timestamps:UInt32, InFlightCount:UInt32, SackedBytes:UInt32, BytesInFlight:UInt32
        /// </summary>
        public const int TcpSendTrackerMarkRexmit = 1584;

        /// <summary>
        /// Values of the TCP_CONGESTION_ALGORITHM_ValueMap used by the CongestionAlgorithm field of
        /// <see cref="TcpTemplateParameters"/> and <see cref="TcpConnectionSummary"/>.
        /// </summary>
        public enum TCP_CONGESTION_ALGORITHM : UInt32
        {
            Default = 0,
            NewReno = 1,
            CTCP = 2,
            DCTCP = 3,
            LEDBAT = 4,
            CUBIC = 5,
            BBR2 = 6,
        }

        /// <summary>
        /// Congestion algorithm field of <see cref="TcpTemplateParameters"/> and <see cref="TcpConnectionSummary"/>
        /// </summary>
        public const string CongestionAlgorithmField = "CongestionAlgorithm";

        /// <summary>
        /// Start sequence number of a segment in <see cref="TcpSendTrackerMarkRexmit"/>
        /// </summary>
        public const string StartField = "Start";

        /// <summary>
        /// End sequence number of a segment in <see cref="TcpSendTrackerMarkRexmit"/>
        /// </summary>
        public const string EndField = "End";

        /// <summary>
        /// Get display name of a TCP_CONGESTION_ALGORITHM_ValueMap value. Unknown values are returned as number.
        /// </summary>
        public static string GetCongestionAlgorithmName(UInt32 value)
        {
            return Enum.IsDefined(typeof(TCP_CONGESTION_ALGORITHM), value) ? ((TCP_CONGESTION_ALGORITHM)value).ToString() : value.ToString();
        }
        /// <summary>
        /// Fields: Tcb, LocalAddress, RemoteAddress 
        /// </summary>
        public const int TcpCloseTcbRequest = 1038;

        /// <summary>
        /// Fields: Tcb:Pointer, LocalAddressLength, LocalAddress:Binary, RemoteAddressLength, RemoteAddress:Binary, NewState, RexmitCount
        /// </summary>
        public const int TcpConnectTcbFailedRcvdRst = 1183;

        /// <summary>
        /// Fields: Tcb:Pointer, LocalAddressLength, LocalAddress:Binary, RemoteAddressLength, RemoteAddress:Binary, Status, ProcessId, Compartment, Tcb, ProcessStartKey
        /// </summary>
        public const int TcpAbortTcbRequest = 1039;
        /// <summary>
        /// Fields: Tcb, LocalAddress, RemoteAddress, NewState 
        /// </summary>
        public const int TcpDataTransferRestransmit = 1187;

        /// <summary>
        /// TcpConnectRestransmit. Logged when the SYN packet of a not yet established connection is sent again.
        /// Each event is one retransmit of the connection request where RexmitCount is the current retry number.
        /// Fields: Tcb:Pointer, LocalAddressLength, LocalAddress:Binary, RemoteAddressLength, RemoteAddress:Binary, NewState, RexmitCount:UInt32
        /// </summary>
        public const int TcpConnectRestransmit = 1186;

        /// <summary>
        /// Fields: Tcb, DataBytesOut, DataBytesIn, DataSegmentsOut, DataSegmentsIn, DupAcksIn, BytesRetrans, Timeouts, FastRetran,   
        /// </summary>
        public const int TcpConnectionSummary = 1477;

        /// <summary>
        /// Fields: LocalAddress, RemoteAddress, Status, ProcessId, Compartment, Tcb, ProcessStartKey
        /// </summary>
        public const int TcpConnectTcbFailure = 1034;

        /// <summary>
        /// Fields: Tcb:Pointer,  SndUna:UInt32, SndMax:UInt32, SendAvailable:UInt32, TailProbeSeq:UInt32, TailProbeLast:UInt32, ControlsToSend:UInt32, ThFlags:UInt8 
        /// </summary>
        public const int TcpTailLossProbe = 1385;

        /// <summary>
        /// Fields: Tcb:Pointer, LocalAddress:Binary, RemoteAddress:Binary, State:UInt32, Pid:UInt32, ProcessStartKey 
        /// </summary>
        public const int TcpConnectionRundown = 1300;

        /// <summary>
        /// Fields: Interface, IpAddrLen, IpAddress DlAddrLen, DLAddress, Old Neighbor State, New Neighbor State, Neighbor  Event, Compartment, 
        /// </summary>
        public const int IpNeighborState = 1324;

        /// <summary>
        /// Fields: LocalAddress:Binary RemoteAddress:Binary Status:UInt32  ProcessId:UInt32  Compartment:UInt32  Tcb:Pointer 
        /// </summary>
        public const int TcpAcceptListenerComplete = 1017;

        /// <summary>
        /// Fields: LocalAddress:Binary RemoteAddress:Binary  Status:UInt32  ProcessId:UInt32  Compartment:UInt32  Tcb:Pointer 
        /// </summary>
        public const int TcpDisconnectTcbRtoTimeout = 1046;

        /// <summary>
        /// UDP datagrams sent by an endpoint.
        /// Fields: Endpoint:Pointer, NumMessages:UInt32, NumBytes:UInt32, LocalSockAddrLength:UInt32, LocalSockAddr:Binary, RemoteSockAddrLength:UInt32, RemoteSockAddr:Binary, Pid:UInt32, ProcessStartKey:UInt64
        /// </summary>
        public const int UdpEndpointSendMessages = 1169;

        /// <summary>
        /// UDP datagrams received by an endpoint.
        /// Fields: Endpoint:Pointer, NumMessages:UInt32, NumBytes:UInt32, LocalSockAddrLength:UInt32, LocalSockAddr:Binary, RemoteSockAddrLength:UInt32, RemoteSockAddr:Binary, Pid:UInt32, ProcessStartKey:UInt64
        /// </summary>
        public const int UdpEndpointReceiveMessages = 1170;

        /// <summary>
        /// UDP endpoint (socket) was created. Not used because the endpoint has no address yet. It is always followed by UdpBindEndpointComplete when the socket is used.
        /// Fields: Endpoint:Pointer, Status:UInt32, ProcessId:UInt32, CompartmentId:UInt32, AddressFamily:UInt32, ProcessStartKey:UInt64
        /// </summary>
        public const int UdpCreateEndpointComplete = 1391;

        /// <summary>
        /// UDP endpoint was bound to a local address. Used as UDP connection open time.
        /// Fields: LocalAddressLength:UInt32, LocalAddress:Binary, Status:UInt32, Endpoint:Pointer, Pid:UInt32, ProcessStartKey:UInt64
        /// </summary>
        public const int UdpBindEndpointComplete = 1396;

        /// <summary>
        /// Bound UDP endpoint was closed. Used as UDP connection close time.
        /// Fields: LocalAddressLength:UInt32, LocalAddress:Binary, Status:UInt32, Endpoint:Pointer
        /// </summary>
        public const int UdpCloseEndpointBound = 1397;

        /// <summary>
        /// Never bound UDP endpoint was closed. Such endpoints never send or receive data.
        /// Fields: LocalAddressLength:UInt32, LocalAddress:Binary, Status:UInt32, Endpoint:Pointer
        /// </summary>
        public const int UdpCloseEndpointUnBound = 1398;

        /// <summary>
        /// UDP endpoint pointer
        /// </summary>
        public const string EndpointField = "Endpoint";

        /// <summary>
        /// Number of UDP datagrams
        /// </summary>
        public const string NumMessagesField = "NumMessages";

        /// <summary>
        /// UDP local socket address
        /// </summary>
        public const string LocalSockAddrField = "LocalSockAddr";

        /// <summary>
        /// UDP remote socket address
        /// </summary>
        public const string RemoteSockAddrField = "RemoteSockAddr";

        /// <summary>
        /// Transfer Control block
        /// </summary>
        public const string TcbField = "Tcb";

        /// <summary>
        /// Local address
        /// </summary>
        public const string LocalAddressField = "LocalAddress";

        /// <summary>
        /// New State field name
        /// </summary>
        public const string NewStateField = "NewState";

        /// <summary>
        /// Remote address
        /// </summary>
        public const string RemoteAddressField = "RemoteAddress";

        /// <summary>
        /// ProcessId
        /// </summary>
        public const string ProcessIdField = "ProcessId";

        /// <summary>
        /// TCP Template type value
        /// </summary>
        public const string TemplateTypeField = "TemplateType";

        /// <summary>
        /// Used for virtual networks in Docker/WSL environments
        /// </summary>
        public const string CompartmentField = "Compartment";

        /// <summary>
        /// Used for process correlation
        /// </summary>
        public const string ProcessStartKey = "ProcessStartKey";

        /// <summary>
        /// Process Id
        /// </summary>
        public const string PidField = "Pid";

        /// <summary>
        /// Bytes Sent field
        /// </summary>
        public const string BytesSentField = "BytesSent";

        /// <summary>
        /// Sequence Number field
        /// </summary>
        public const string SeqNoField = "SeqNo";

        /// <summary>
        /// Number of received bytes
        /// </summary>
        public const string NumBytesField = "NumBytes";

        /// <summary>
        /// Send Unacknowledged Data
        /// </summary>
        public const string SndUnaField = "SndUna";

        /// <summary>
        /// Connection NtStatus field
        /// </summary>
        public static string StatusField = "Status";

        /// <summary>
        /// Send Next field
        /// </summary>
        public static string SndNxtField = "SndNxt";

        /// <summary>
        /// Injected field string.
        /// </summary>
        public static string InjectedField = "Injected";

        /// <summary>
        /// Number of retransmissions of a connection request
        /// </summary>
        public const string RexmitCountField = "RexmitCount";

        /// <summary>
        /// TCP connection state of a TCPIP_STATE ValueMap field (see <see cref="TCPIP_STATE"/>)
        /// </summary>
        public const string TcpStateField = "TcpState";
    }
}
