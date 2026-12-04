//// SPDX-FileCopyrightText:  © 2026 Siemens Healthcare GmbH
//// SPDX-License-Identifier:   MIT

using System.Collections.Generic;

namespace ETWAnalyzer.Extract.Network
{
    /// <summary>
    /// UDP traffic aggregated per connection.
    /// </summary>
    public interface IUdpData
    {
        /// <summary>
        /// UDP connections
        /// </summary>
        IReadOnlyList<IUdpConnection> Connections { get; }
    }
}
