# -Dump Tcp

When you have recorded ETW data with *Microsoft-Windows-TCPIP* ETW provider you get with ETWAnalyzer after extraction with 

```
ETWAnalyzer -extract All -fd xx.etl or 
ETWAnalyzer -extract Network xx.etl:
```

After extraction you can dump TCP connection data with 
```
ETWAnalyzer -console tcpTrace.json7z
.dump TCP -TopN 5
```

For each TCP connection the following data is extracted:
- **Connection**: Use ```-IpPort``` to filter for connections. As first value always the recording host IP and port is shown followed by remote destination and port. 
  IPv6 addresses which are wrapped IPv4 are shown in a non standard decimal format to make it easy to identify both addresses.
- **Connect/Disconnect Time:** Use ```-MinMaxConnect/Disconnect xx yy``` to filter for connections within a time range in ETW session time in seconds.
  To filter for connection with a specific duration use ```-MinMaxConnectionDurationS xx yy```.
- **Connection Reset Time:** Present when connection was reset because no connection could be established, or sending did fail due to too many retransmissions. Use ```-Reset -column +ResetTime``` flag to find all connections which were reset.
- **Client Connection Reset Time:** Use ```-MinMaxClientResetS xx yy``` e.g. ```-MinMaxClientResetS 0.1``` to find all connections which were reset by client.
- **Received/Sent Packets:** Use ```-MinMaxStatPackets/In/Out xx yy``` which are ```-MinMaxStatPackets``` for total packet count and ```-MinMaxStatPacketsIn``` and ```-MinMaxStatPacketsOut``` for
  incoming and outgoing packets.
- **Received/Sent Bytes:** Use ```-MinMax/SentBytes/Received/Bytes xx yy``` which are ```-MinMaxSentBytes```, ```-MinMaxReceivedBytes``` and ```-MinMaxBytes``` for total bytes.
  
- **TCP Retransmission** data:
    - Number of TCP retransmission events (sent and received).
    - Induced latency by summing up all retramission delays per connection.
    - Invidual TCP retransmission events with time (*-ShowRetransmit*). Default is local time. It can be changed with *[-timefmt s](DumpProcessCommand.md)* or *here* t          o 
      WPA time or you current analyzing machine time.
    - Min/Max/Median of all retransmission events (shown with *-Details*).
    - These events are only logged when the retransmission **timer** expires. With SACK and RACK (Windows default) most losses are repaired 
      by fast retransmit without a timer, so the following columns show the real packet loss repair:
    - **Fast Retrans Count** (```-column FastRetransCount```): Number of fast retransmit (loss recovery) episodes from *TcpLossRecoveryEntry* events. 
      One episode is counted each time the sender enters fast recovery, independent of how many segments are resent within it. 
      It matches the FastRetran value of the TcpConnectionSummary event.
    - **Rexmit Segments** (```-column RexmitSegments```): Number of sent segments the TCP send tracker marked for retransmission (*TcpSendTrackerMarkRexmit* events). 
      Includes fast retransmit, RACK and tail loss probe repairs.
    - **Rexmit Bytes** (shown with *-Details* or ```-column +RexmitBytes```): Bytes of all segments marked for retransmission. 
      It matches the BytesRetrans value of the TcpConnectionSummary event. 
    - Sort connections with ```-SortBy FastRetransCount```, ```-SortBy RexmitSegments``` or ```-SortBy RexmitBytes```. 
      Filter connections with ```-MinMaxFastRetransCount xx yy```, ```-MinMaxRexmitSegments xx yy``` and ```-MinMaxRexmitBytes xx yy```. 
      E.g. ```-dump TCP -SortBy RexmitBytes -MinMaxFastRetransCount 1 -TopN 10``` shows the 10 connections with the most retransmitted bytes which had at least one fast retransmit.
      Connections extracted with older ETWAnalyzer versions have no values and are treated as 0.
- **CC** (```-column CongestionAlgorithm```): Congestion control algorithm (CUBIC, BBR2, NewReno, CTCP, DCTCP, LEDBAT) of the connection from the TcpConnectionSummary event
  or, for connections which are still open at trace end, from the *TcpTemplateParameters* event logged when the connection was established. 
  This shows if e.g. ```netsh int tcp set supplemental template=internet congestionprovider=bbr2``` was in effect for a connection.
  Filter connections by algorithm with ```-Congestion xx``` which supports wildcards, e.g. ```-Congestion bbr*``` or ```-Congestion CUBIC```. 
  Connections without a known algorithm (extracted by older versions or opened before the trace started without rundown) have an empty value and are excluded by such filters.
- **Troubleshooting with loss columns:** The columns answer different questions. Rexmit Segments/Bytes tell **how much** was lost, Fast Retrans Count tells **how often** 
  the sender had to react (each episode reduces the congestion window once, regardless of how many segments were lost in it), 
  and Retransmit Count tells how often loss detection failed and the expensive retransmission timer (>= 300 ms stall) had to fire.
  Throughput of loss based algorithms (CUBIC, NewReno) depends on the episode rate and not on the lost byte count (Mathis: throughput ~ MSS/(RTT*sqrt(p)) where p is the loss event rate).

  | Derived value | Meaning |
  |---|---|
  | Rexmit Bytes / Sent Bytes | Packet loss rate on the path and wasted bandwidth. |
  | Fast Retrans Count / s or per MB sent | How often the congestion window was reduced. Determines throughput. Compare rates, not absolute counts, between traces of different length. |
  | Rexmit Segments / Fast Retrans Count | Loss pattern: isolated drops (~1) or bursts (> 3). |
  | Fast Retrans Count vs Retransmit Count | Is fast recovery working or are losses detected only by timer? |
  | CC | Which algorithm produced the observed behavior. |

  | Pattern | Likely cause |
  |---|---|
  | Segments/episode ~1, steady episode rate | Random link loss (WAN, WiFi, lossy line). More parallel connections or BBR helps, buffer tuning does not. |
  | Segments/episode > 3 | Burst loss: router queue overflow, policer/shaper, or sender overshoot (slow start, BBR probing). Check buffers and pacing. |
  | Many episodes, low loss rate | Every small loss costs a window cut. Throughput is congestion control limited, not bandwidth limited. |
  | Few episodes, high Retransmit Count | Window too small to trigger duplicate ACKs (chatty or application limited traffic). Each timeout stalls for >= RTO. |
  | Rexmit Segments without Fast Retrans Count | Repairs by tail loss probe or RACK timer, typical for small or application limited sends. |
  | High loss rate, few long episodes, low throughput | Heavy loss inside recovery. Check path quality. |

  Example: A 100 MBit/s WAN link with 1% random loss and 95 ms RTT showed for CUBIC a Fast Retrans Count of 95 and 116 Rexmit Segments (1.2 segments/episode = random loss). 
  The same link with BBR2 showed a Fast Retrans Count of 135 and 249 Rexmit Segments (1.8 segments/episode) because BBR2 keeps more data in flight per round trip so a single 
  round sees more losses, which triggers the BBR2 loss threshold (~2% per round) and reduces its bandwidth estimate. Retransmit Count was 0 for both connections.

  Caveats: When aggregating many connections (e.g. ```-GroupBy```) the sums hide skew between connections. Check ratios per connection first.
  Retransmitted segments can contain spurious retransmissions caused by packet reordering, which cannot be distinguished without D-SACK data.
- **LastSentTime:** Last time a packet was sent on this connection. The last send time includes be also zero sized keep alive or control packets. 
  Use -MinMaxLastSentS
- **MaxSendDelay:** Maximum time between to sent packets on this connection. Useful to find connections with their own keepalive implementation.
  Use ```-MinMaxSentDelayS```
- **LastReceivedTime:** Last time a packet was received on this connection. The last receive time includes be also zero sized keep alive or control packets.
  Use ```-MinMaxLastReceivedS```
- **MaxReceiveDelay:** Maximum time between two received packets on this connection. Useful to find connections with their own keepalive implementation.
  Use ```-MinMaxReceiveDelayS```
- **KeepAlive**: Windows has its own connection keepalive mechanism. When keepalive events are found the KeepAlive column gets a true value. To find all connections 
  where keepalive events were found use ```.dump tcp -KeepAlive -column +KeepAlive```
- **TCP Template:** Selected set of timings depending on connection latency during init. Use ```-Details``` or ```-column +template``` to show the used template.
- **TCB Pointer:** Transfer Control Block pointer which is used by the kernel during the lifetime of a connection. Use  ```-Tcb 0xdddddd``` to filter and ```-Details``` or ```-column +TCB``` to show its value. 
  This is helpful to correlate WPA data grouped by TCB and connection for further analysis together with ETWAnalyzer. 
- **TCP Rundown Data** 
    - The ETW Event **TcpConnectionSummary** contains data for all still open connections when the ETW trace is stopped
       - DataBytesIn/DataBytesOut
       - DataSegmentsIn/DataSegmentsOut
       - SegmentsOut/SegmentsIn are not used by ETWAnalyzer until now. 
    - Which TcpConnectionSummary data is mapped to columns
      -  **StatBytesIn/StatBytesIn:** Total number of data bytes sent/received on this connection.
      -  **StatPacketsIn/StatPacketsOut:** Total number of data packets sent/received on this connection.
 - Special Purpose fields used to analyze firewall issues:
    - **Posted Packets**: Data from TcpSendPosted with **Injected** Field = **posted** events which indicates posting a packets into the TCP send queue. 
    - **Injected Packets**: Data from TcpSendPosted with **Injected** Field = **injected**. This are usually packets where injected after packet inspected by a firewall.
      A firewall will usually remove previously posted packets and inject new packets after inspection.
 - **Process Name**
    - The associated process name can be wrong due to a number of reasons. For already existing connections no event exists to map a connection
      to a specific process. During connection creation we have often a good chance to identify the right process but not always. 
      TCP events are often processed inside DPC or ISR context where no process context is available. Since socket connections can also be shared between
      processes there is no 100% guarantee that the shown process name is correct. At best it can be used as a hint. 
    
Since ETWAnalyzer is all about performance the network data is sorted by TCP retransmission event count which indicates possible network issues and is a hint
to observed application delays. 

Below is a picture which shows typical use cases where you analyze a specific extracted ETL file. The used commands were

```
ETWAnalyzer -console ZScaler_Download_Slow_100KB_Over100MBit_MouseLags.json7z
.dump TCP -TopN 3 -NoCmdLine 
.dump TCP -TopN 3 -NoCmdLine -Details -Timefmt s -Column !*Reset*;!Template 
.dump TCP -TopN 3 -NoCmdLine -Details -Timefmt s -Column !*Reset*;!Template -ShowRetransmit
```

to analyze one file, dump the top 3 connection with highest TCP retransmission count. When you show individual retransmission events with
*-ShowRetransmit* you can limit the output with *-TopNRetrans*. Individual retransmission events are sorted by time occurrence, but you can also 
sort by latency with *-SortRetransmitBy Delay*. 


![](Images/DumpTCP.png)

## Identify broken connections
A common source of issues are long running connections which are suddenly failing leading to application errors just in a few deployments. 
First you need to have an error or even better an exception.
By looking at the logs a pattern has been found that whenever the Backend process did have an a SocketExcpeption with a timeout error of 1:05 
we were having issues with missing notifications in DistributionServer.NotifyClients. 
We can dump with recorded ETW data .NET Exceptions with the following query:

```.dump Exception -ShowStack -ShowTime -message *1:05* ```

![](Images/DumpExceptionNetwork.png)

This will print the Exception time in local time and WPA Session time. From the stacktrace we see that this is a WCF socket error which did try to send
data but failed with a timeout of 1:05 minutes. By just looking at the logs this error is unsolvable. One needs now either Wireshark data
which is hard to correlate, or we use ETW to record TCP and exception events for a longer period of time. 


From the Exception we know that our application has a socket issue in DistributionServer.NotifyClients at 300.102s in WPA session time. 
Let's now correlate that with TCP events. We can dump all connections that stopped sending between 300 and 301s. Because we usually
get back multiple connections, we add the TCB pointer to the output to be able to filter for a specific connection. If you have no clue,
you would first use ```-details``` to dump all connection data. 

```.dump tcp -minmaxlastsents 300 301 -column +tcb;+ConnectTime;+DisconnectTime```
![](Images/DumpTcpMinMaxLastSentS300_301.png)
Here we have a nice correlation that the connection 172.21.156.14:32914 -> 172.21.64.98:60935 was closed at 16:00:03.504, we did get an exception at 16:00:03.501 which is just 3 ms apart. 
We have 9 retransmit events with a total retransmission delay of 20.299s. 
We can dump individual retransmission events with *-ShowRetransmit* to see when the retransmissions happened. 
```.dump tcp -tcb 0xFFFFC38F1E1DFB00 -column +tcb;+ConnectTime;+DisconnectTime  -ShowRetransmit```
![](Images/DumpTcpShowRetransmit.png)
Here we see that 3 packets were tried to be sent, but the first one with a size of 65536 did not get through the network. The used TCP template
was DataCenter, which starts with a MinRto of 20ms. This is doubled with every round until Windows gives up after 20.3 seconds and resets the connection.
A deeper analysis of other files preceding that one showed that no network activity was happening on that connection for over 1 hour. 

This is a known issue where connections that have been idle for much longer than a few minutes are closed by firewalls without prior notice.
When such an implicitly closed
connection is used, the firewall will drop the packets and we get into a situation where a never-closed connection stops working. 
If the firewall is considerate, it can send a TCP RST packet to the sender to indicate that the connection is closed.
You can filter for connections that received "server" reset packets with ```-Reset -column +ResetTime``` to find all connections that were reset.
To resolve the issue, one needs to increase the firewall connection idle timeout setting. This approach has limits because firewalls need to keep
track of all open connections, including those from DDoS attacks. Firewalls usually have a setting in the range of 30–60 minutes but not many hours. 
To address the root cause, you need to implement your own keepalive mechanism. In WCF, you can achieve this with a custom behavior. 
It is not sufficient to send zero-sized ACK packets because these are usually filtered out by firewalls. This approach is used by Windows Sockets if you 
enable the SO_KEEPALIVE socket option, but that is not reliable. The only reliable approach is to send packets with a 
payload > 0 bytes (where the payload is not null).

## Used TCP Template
When a TCP connection is initiated Windows Server editions measure the connection latency. Depending on the measured latency value and other factors Windows 
uses different TCP settings.
There are 4 possible values
- Auto
- DataCenter
- Internet
- DataCenterCustom
- InternetCustom

The default is Auto which uses for Windows Server editions DataCenter for low latency connections or Internet for the rest. The biggest
difference is the retransmission timeout which is 300ms for Internet template and 20ms for the Datacenter template. 
Client operating systems always use the Internet template (a default transport filter maps all ports and destinations to it, see *Get-NetTransportFilter*). 
The TCP Template settings can be seen for existing connection with the powershell command Get-NetTCPConnection

```
PS > Get-NetTCPConnection -remoteAddress 146*

LocalAddress                        LocalPort RemoteAddress                       RemotePort State       AppliedSetting OwningProcess
------------                        --------- -------------                       ---------- -----       -------------- -------------
144.145.88.141                      7680      146.254.175.208                     57194      Established Internet       10560
144.145.88.141                      7680      146.254.175.208                     57476      Established Internet       10560
```

Get-NetTCPSetting (or netsh int tcp show supplemental template=internet) displays the corresponding tuning parameters for each network scenario.

```
PS> Get-NetTCPSetting


SettingName                     : Automatic
...

SettingName                     : Datacenter
MinRto(ms)                      : 20
InitialCongestionWindow(MSS)    : 10
CongestionProvider              : CUBIC
CwndRestart                     : False
DelayedAckTimeout(ms)           : 10
DelayedAckFrequency             : 2
MemoryPressureProtection        : Enabled
AutoTuningLevelLocal            : Normal
AutoTuningLevelGroupPolicy      : NotConfigured
AutoTuningLevelEffective        : Local
EcnCapability                   : Disabled
Timestamps                      : Disabled
InitialRto(ms)                  : 1000
ScalingHeuristics               : Disabled
DynamicPortRangeStartPort       : 49152
DynamicPortRangeNumberOfPorts   : 16358
AutomaticUseCustom              : Disabled
NonSackRttResiliency            : Disabled
ForceWS                         : Enabled
MaxSynRetransmissions           : 4
AutoReusePortRangeStartPort     : 0
AutoReusePortRangeNumberOfPorts : 0

SettingName                     : Internet
MinRto(ms)                      : 300
InitialCongestionWindow(MSS)    : 10
CongestionProvider              : CUBIC
CwndRestart                     : False
DelayedAckTimeout(ms)           : 40
DelayedAckFrequency             : 2
MemoryPressureProtection        : Enabled
AutoTuningLevelLocal            : Normal
AutoTuningLevelGroupPolicy      : NotConfigured
AutoTuningLevelEffective        : Local
EcnCapability                   : Disabled
Timestamps                      : Disabled
InitialRto(ms)                  : 1000
ScalingHeuristics               : Disabled
DynamicPortRangeStartPort       : 49152
DynamicPortRangeNumberOfPorts   : 16358
AutomaticUseCustom              : Disabled
NonSackRttResiliency            : Disabled
ForceWS                         : Enabled
MaxSynRetransmissions           : 4
AutoReusePortRangeStartPort     : 0
AutoReusePortRangeNumberOfPorts : 0
...
```

On Windows Server you can change the Template settings with *Set-NetTCPSetting* and assign specific IP addresses with *New-NetTransportFilter* a hard coded
TCP template if the automatic detection mechanism does not work for you. 

On Windows 11 client editions a subset of the Internet (and InternetCustom) template settings can be changed with *netsh* as Administrator:

| Setting | Server | Windows 11 Client | Example |
|---|---|---|---|
| Congestion provider (CUBIC, BBR2, NewReno, ...) | Yes | Yes | ```netsh int tcp set supplemental template=internet congestionprovider=bbr2``` |
| Congestion window restart | Yes | Yes | ```netsh int tcp set supplemental template=internet enablecwndrestart=enabled``` |
| MinRto, initial congestion window, delayed ACK timeout/frequency, RACK, tail loss probe | Yes | No (*The request is not supported*) | ```netsh int tcp set supplemental template=internet minrto=300``` |
| Any setting via *Set-NetTCPSetting* | Yes | No (*Property ... is read-only*) | ```Set-NetTCPSetting -SettingName Internet -MinRtoMs 300``` |
| Datacenter templates | Yes | No | |

The change is applied to new connections. Use the **CC** column of ```-dump TCP``` to verify which congestion algorithm a connection actually used. 
To revert use ```netsh int tcp set supplemental template=internet congestionprovider=cubic enablecwndrestart=disabled```.

The most important setting is MinRto(ms) which defines
the minimum retransmission timeout. It is the time the TCP stack of Windows will resend packets if after the MinRto time no ACK from the receiver was returned.
If that did not work Windows will resend the missing packet with a delay of MinRto where the delay is doubled on each round until ca. 9 retransmissions have occurred.
After n failed retransmits Windows waits additionally ca. 10s and then resets the TCP connection by sending a RST packet (TcpDisconnectTcbRtoTimeout event) and close the connection on his side. 
If the connection could not be established after the initial SYN packet because no one did answer TcpConnectRestransmit events are logged which can be used to check
if invalid or not reachable hosts were tried to connect to.

## Recording Hints
The *Microsoft-Windows-TCPIP* provider traces many events which are internal to how TCP works on Windows. To record data for some minutes you need to filter out the irrelevant events.
The supplied profile https://raw.githubusercontent.com/Alois-xx/etwcontroller/refs/heads/master/ETWController/ETW/MultiProfile.wprp contains the Network profile which collects CPU sampling data, DNS and filtered network events
which should provide a good start. 
```
wpr -start MultipProfile.wprp!Network
```

### Long Term Recording
To capture sporadic network and other issues you can use since ETWController 2.5.5 the powershell script ```LongTermRecording.ps1``` which is part of ETWController. To get network data collected you just
need to start ETWController and select the profile ```Longterm - Network``` to record files into the c:\ETL folder where a new file create every 10 minutes.
Recording will stop automatically if the disk has less than 6 GB of free space. 

UDP traffic from the UdpEndpointSendMessages (1169) and UdpEndpointReceiveMessages (1170) events of the Microsoft-Windows-TCPIP provider is included in the Network extraction (`-extract network`, with `-extract tcp` kept as an alias). Like TCP it is aggregated per connection (socket endpoint lifetime, local/remote IP and port, process) in the `Network.UdpData.Connections` JSON node with connect (UdpBindEndpointComplete)/disconnect (UdpCloseEndpointBound) time, sent/received event counts and bytes and first/last send and receive time. Use [-dump Network](DumpNetworkCommand.md) to show TCP and UDP traffic.
