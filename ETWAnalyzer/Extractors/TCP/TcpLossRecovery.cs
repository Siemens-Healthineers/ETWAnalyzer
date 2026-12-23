//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using ETWAnalyzer.Extract;
using ETWAnalyzer.TraceProcessorHelpers;
using Microsoft.Windows.EventTracing.Events;
using System;

namespace ETWAnalyzer.Extractors.TCP
{
    /// <summary>
    /// Connection entered loss recovery (fast retransmit). Losses repaired this way do not produce TcpDataTransferRetransmitRound events
    /// which are only logged when the retransmission timer expires.
    /// </summary>
    internal class TcpLossRecoveryEntry
    {
        // Fields: Tcb:Pointer, SndUna:UInt32, SndMax:UInt32
        public ulong Tcb { get; }
        public DateTimeOffset Timestamp { get; }

        public TcpLossRecoveryEntry(IGenericEvent ev)
        {
            Tcb = (ulong)ev.Fields[TcpETWConstants.TcbField].AsAddress.Value;
            Timestamp = ev.Timestamp.ConvertToTime();
        }
    }

    /// <summary>
    /// The send tracker marked a sent segment for retransmission. Covers fast retransmit, RACK and tail loss probe repairs.
    /// </summary>
    internal class TcpSendTrackerMarkRexmit
    {
        // Fields: Tcb:Pointer, Start:UInt32, End:UInt32, Timestamps:UInt32, InFlightCount:UInt32, SackedBytes:UInt32, BytesInFlight:UInt32
        public ulong Tcb { get; }
        public DateTimeOffset Timestamp { get; }

        /// <summary>
        /// Segment size. Sequence numbers wrap around at 4 GB which unchecked subtraction handles.
        /// </summary>
        public uint Bytes { get; }

        public TcpSendTrackerMarkRexmit(IGenericEvent ev)
        {
            Tcb = (ulong)ev.Fields[TcpETWConstants.TcbField].AsAddress.Value;
            Timestamp = ev.Timestamp.ConvertToTime();
            Bytes = unchecked(ev.Fields[TcpETWConstants.EndField].AsUInt32 - ev.Fields[TcpETWConstants.StartField].AsUInt32);
        }
    }

    /// <summary>
    /// TCP template parameters committed for a connection when it is established. Used to get the congestion algorithm of
    /// connections which are still open when the trace ends and therefore have no connection summary.
    /// </summary>
    internal class TcpTemplateParameters
    {
        // Fields: Tcb, TemplateType, MinRto, EnableCwndRestart, InitialCwnd, CongestionAlgorithm, MaxDataRetransmissions, DelayedAckTicks, DelayedAckFrequency, Rack, TailLossProbe
        public ulong Tcb { get; }
        public DateTimeOffset Timestamp { get; }
        public string CongestionAlgorithm { get; }

        public TcpTemplateParameters(IGenericEvent ev)
        {
            Tcb = (ulong)ev.Fields[TcpETWConstants.TcbField].AsAddress.Value;
            Timestamp = ev.Timestamp.ConvertToTime();
            CongestionAlgorithm = TcpETWConstants.GetCongestionAlgorithmName(ev.Fields[TcpETWConstants.CongestionAlgorithmField].AsUInt32);
        }
    }
}
