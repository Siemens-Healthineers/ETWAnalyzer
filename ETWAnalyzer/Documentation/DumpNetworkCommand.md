# -Dump Network

`-dump Network` shows TCP and UDP traffic per connection in one list. A Protocol column shows whether a row is a TCP or UDP connection.
The data is extracted from the Microsoft-Windows-TCPIP ETW provider with

```
ETWAnalyzer -extract Network xx.etl
```

`-extract TCP` is an alias for `-extract Network`. After extraction you can dump TCP and UDP traffic with

```
ETWAnalyzer -fd xx.json7z -dump Network
```

For each connection the following data is shown:

- Source and destination IP and port, protocol and process
- Number of sent/received packets and sent/received bytes. For UDP this is the number of UdpEndpointSendMessages/UdpEndpointReceiveMessages events.
- Connect and disconnect time (shown with `-Details`). For TCP this is the connection open/close time, for UDP the socket bind/close time.
- Duration in seconds between connect and disconnect (shown with `-Details` and exported to CSV as `Connection Duration in s`). It is empty when the connect or disconnect time is missing or for `-GroupBy` aggregated rows.
  Use `-MinMaxConnectionDurationS xx yy` to filter by connection lifetime. A missing disconnect time is replaced by trace end.

Every column can be filtered: `-IpPort`/`-SourceIpPort`/`-RemoteIpPort` (Connection), `-Protocol`, `-MinMaxSent/Received/Packets`, `-MinMaxSent/Received/Bytes`,
`-MinMaxConnect`, `-MinMaxDisconnect`, `-MinMaxConnectionDurationS`, `-MinMaxFirstSentS`, `-MinMaxLastSentS`, `-MinMaxFirstReceivedS`, `-MinMaxLastReceivedS`,
`-Endpoint` (UDP endpoint/TCP TCB, `-Tcb` is an alias), `-ProcessName` and `-CmdLine`.
- Last send and receive time (shown with `-Details`). First send and receive time are only available for UDP.
- TCP TCB or UDP endpoint pointer (shown with `-Details`)

TCP specific data like retransmissions, TCP template or OS connection statistics is only shown by [-dump TCP](DumpTCPCommand.md).
With `-GroupBy` TCP and UDP connections are never aggregated together. The UDP numbers match the WPA Network view (TCP/IP table) for the UDP protocol.
Use `-Protocol TCP` or `-Protocol UDP` to show only one protocol. The Protocol column is then hidden unless enabled with `-Column +Protocol`.

## UDP Connections
UDP is connectionless. A UDP "connection" is the traffic of one socket endpoint of a process to one remote IP and port during one bind/close lifetime of the socket.
The Microsoft-Windows-TCPIP provider logs these UDP socket lifecycle events:

| Event | Id | Used | Reason |
| ----- | -- | ---- | ------ |
| UdpCreateEndpointComplete | 1391 | No | Socket was created but has no address yet. It is followed within a few microseconds by UdpBindEndpointComplete when the socket is used. |
| UdpBindEndpointComplete | 1396 | Connect time | Socket was bound to a local address and port. No data is sent or received before this event. |
| UdpCloseEndpointBound | 1397 | Disconnect time | Bound socket was closed. |
| UdpCloseEndpointUnBound | 1398 | No | Never bound socket was closed. Such sockets never send or receive data. |

The kernel reuses UDP endpoint pointers after a socket was closed. Traffic is therefore assigned to the bind/close lifetime of the endpoint
which contains the send/receive event time. Sockets which were already bound at trace start have no connect time, sockets which were still
open at trace end have no disconnect time. Use `-MinMaxConnect`, `-MinMaxDisconnect`, `-MinMaxConnectionDurationS` and `-SortBy ConnectTime/DisconnectTime` to filter/sort by these times.

## Examples

Dump all TCP and UDP connections sorted by total bytes:
```
ETWAnalyzer -fd xx.json7z -dump Network
```

Dump all DNS traffic with connect/disconnect and first/last send and receive times in WPA time:
```
ETWAnalyzer -fd xx.json7z -dump Network -RemoteIpPort *:53 -Details -TimeFmt s
```

Dump only UDP connections:
```
ETWAnalyzer -fd xx.json7z -dump Network -Protocol UDP
```

Find connections which have sent data but never received anything:
```
ETWAnalyzer -fd xx.json7z -dump Network -MinMaxSentPackets 1 -MinMaxReceivedPackets 0 0
```

Find short lived connections which were opened and closed within 10 ms:
```
ETWAnalyzer -fd xx.json7z -dump Network -MinMaxConnectionDurationS 0 10ms -MinMaxDisconnect 0.001 -Details -TimeFmt s
```

Show TCP and UDP traffic of one process with connect/disconnect times in WPA time:
```
ETWAnalyzer -fd xx.json7z -dump Network -pn chrome.exe -Details -TimeFmt s
```

Show the top 10 remote IPs by total traffic aggregated per protocol:
```
ETWAnalyzer -fd xx.json7z -dump Network -GroupBy SourceIpRemoteIp -SortBy TotalSize -TopN 10
```

Use `ETWAnalyzer -dump Network -help` to get the full list of options.
