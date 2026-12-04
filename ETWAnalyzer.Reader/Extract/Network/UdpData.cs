//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using System.Collections.Generic;

namespace ETWAnalyzer.Extract.Network
{
    /// <summary>
    /// Contains UDP traffic aggregated per connection.
    /// </summary>
    public class UdpData : IUdpData
    {
        /// <summary>
        /// UDP connections
        /// </summary>
        public List<UdpConnection> Connections { get; set; } = new();

        IReadOnlyList<IUdpConnection> IUdpData.Connections => Connections;
    }
}
