---
name: etw-analyzer
description: Analyze ETW (Event Tracing for Windows) performance traces with the ETWAnalyzer MCP server. Use when the user asks to extract or analyze .etl, .json7z or .json trace files, or investigates CPU usage, wait times, memory or handle leaks, exceptions, disk/file I/O, TCP retransmissions, DNS, thread pool starvation, slow startup, UI hangs or differences between two recordings.
metadata:
  version: "0.4.0"
---

# ETWAnalyzer MCP Server - Agent Documentation

This document describes how to use the ETWAnalyzer MCP (Model Context Protocol). The MCP server provides tools to analyze ETW (Event Tracing for Windows) performance traces without needing to manually run command-line tools.

## Overview

The ETWAnalyzer MCP server exposes ETWAnalyzer functionality as callable tools that can:
- Extract raw ETW recordings (.etl/.7z/.zip) into queryable .json7z extract files
- Extract only one or more trace relative time sub ranges (seconds since trace start) into separate extract files
- Load and manage ETW trace files (.json7z/.json extracts)
- Query CPU, memory, disk, network, exception, and other performance data
- Analyze cpu issues, memory and handle leaks, thread pool starvation, and other runtime issues
- All without switching to command-line tools manually

## Table of Contents

- [Getting Started](#getting-started)
- [Data Extraction](#data-extraction)
- [Session Management](#session-management)
- [Available Tools](#available-tools)
- [Root-Cause Investigation of Slow Operations](#root-cause-investigation-of-slow-operations)
- [Reference Files](#reference-files)
- [Best Practices](#best-practices)
- [Useful Queries Quick Reference](#useful-queries-quick-reference)

---

## Getting Started

### Prerequisites

1. **Extracted ETW data**: ETWAnalyzer works with extracted JSON files (.json7z or .json). Raw .etl/.7z/.zip files can be converted into extracts with `etw_extract` / `etw_extract_timerange`
   For extraction use the default MS symbol server or check config file ETWAnalyzer.dll.config which is besides ETWAnalyzer.exe. Look for xml nodes with name attribute values like SymbolServerxx where xx is symbol server shorthand name. Ask back
   which symbol server should be used and remember it for future extractions.
2. **File path**: Know the full path to your .etl file or extracted trace file(s)

### Basic Workflow

```
0. Optional: Extract .etl → etw_extract / etw_extract_timerange (produces .json7z files)
1. Load trace file(s)    → etw_load
2. Query data            → etw_dump_* (cpu, memory, process, etc.)
3. Analyze results       → Interpret output
4. Optional: Unload      → etw_unload
```

---

## Data Extraction

ETWAnalyzer analyzes extracted `.json7z`/`.json` files. Raw ETW recordings (`.etl`, or `.7z`/`.zip` archives containing an `.etl`) must first be
extracted. The MCP server can perform the extraction for you (each extraction job runs in its own ETWAnalyzer.exe process) so you do not need to run the command-line tool manually.

- Use `etw_extract` to extract a **full** trace.
- Use `etw_extract_timerange` to extract only one or more **time sub ranges** of the trace.

Both tools accept a single `.etl`/`.7z`/`.zip` file or a directory containing such files. The produced `.json7z` extract files are written by
default to an `Extract` subfolder besides the input file and can afterwards be loaded with `etw_load`.

### Choosing a Symbol Server

Extraction resolves method names using a symbol server. The default is the Microsoft public symbol server (`MS`). Additional shortcuts may be
configured in the `ETWAnalyzer.dll.config` file besides `ETWAnalyzer.exe` (look for xml nodes with a `name` attribute like `SymbolServerxx`).
If unsure which symbol server to use, ask the user and remember the choice for subsequent extractions. Pass it via `arguments`, e.g. `-symServer MS`.

### Extract a Full Trace

```
etw_extract:
  etlFile: "C:\Traces\Issue.etl"
  extractors: "All"
  arguments: "-symServer MS"
```

The `extractors` argument selects which data is extracted (default `All`). It is a space separated list, e.g. `CPU Disk File Network Stacktag`. `TCP` remains an alias for `Network`.

### Extract Only Time Sub Ranges

`etw_extract_timerange` extracts only one or more trace relative time regions expressed in **seconds since trace start**. Each region is written to
its own `xxx_Time_<start>-<end>.json7z` file which additionally records the `ExtractStartTime`/`ExtractEndTime` properties. All event based
extractors (CPU, Disk, File, Network, Stacktag, Exception, Dns, ObjectRef, VirtualAlloc, ThreadPool, TraceLog) honor the time region; extractors
which describe the machine/trace as a whole (e.g. Module, PMC) are extracted unfiltered.

```
etw_extract_timerange:
  etlFile: "C:\Traces\Issue.etl"
  regions: "1.0 2.0 3.0 4.0"
```

The `regions` value is a space separated list of start/end pairs. The example above extracts two regions: 1.0 - 2.0 s and 3.0 - 4.0 s.
An end value prefixed with `+` is a duration relative to its start, so `regions: "1.0 +2"` extracts the region 1.0 - 3.0 s.

After extraction, load the produced files with `etw_load` and query them with the `etw_dump_*` tools.

---

## Session Management

### Loading Files

**Load a single extracted trace file:**
```
User: "E:\Unsynced\Carbon\UserHandleLeak\Extract\ContainerStart.json7z"
```

The agent will call `etw_load` automatically. Files remain loaded for the entire session.

**Load multiple files or directories:**
```
etw_load:
  filePaths: "C:\Extract\Test1.json7z,C:\Extract\Test2.json7z"
  
etw_load:
  filePaths: "C:\Extract"
  recursive: true
```

**Add files to existing session (don't replace):**
```
etw_load:
  filePaths: "C:\Extract\NewTrace.json7z"
  keepOldFiles: true
```

### Listing Loaded Files

**Check what's currently loaded:**
```
User: "What files are loaded?"
→ Agent calls: etw_list
```

### Unloading Files

**Unload all files:**
```
etw_unload
```

**Unload specific files:**
```
etw_unload:
  filePaths: "C:\Extract\Test1.json7z"
```

---

## Available Tools

### Data Extraction Tools

These tools convert raw `.etl` / `.7z` / `.zip` recordings into `.json7z` extract files which can then be loaded with `etw_load` and analyzed with the `etw_dump_*` tools.

| Tool | Purpose | Key Arguments |
|------|---------|---------------|
| `etw_extract` | Extract ETW data from an .etl/.7z/.zip file or directory into .json7z extract files | `etlFile`, `extractors` (default `All`), `arguments` (e.g. `-symServer MS -outdir ...`) |
| `etw_extract_timerange` | Extract only one or more trace relative time regions (seconds since trace start). All event based extractors honor the region; ea

**Extract a full trace:**
```
etw_extract:
  etlFile: "C:\Traces\Issue.etl"
  extractors: "All"
```

**Extract only specific time regions (start end pairs, seconds since trace start):**
```
etw_extract_timerange:
  etlFile: "C:\Traces\Issue.etl"
  regions: "1.0 2.0 3.0 4.0"
```
An end value prefixed with `+` is a duration relative to its start, so `regions: "1.0 +2"` extracts the region 1.0 - 3.0 seconds.

### Core Analysis Tools

| Tool | Purpose | Key Arguments |
|------|---------|---------------|
| `etw_dump_cpu` | CPU consumption by process/method | `-topN`, `-topNMethods`, `-Methods`, `-StackTags`, `-ProcessName` |
| `etw_dump_memory` | Memory usage (WorkingSet, Commit) | `-topN`, `-ProcessName`, `-SortBy`, `-GlobalDiffMB` |
| `etw_dump_process` | Process info (start/stop, command line, return code) | `-ProcessName`, `-NewProcess`, `-SortBy`, `-Crash` |
| `etw_dump_exception` | .NET exceptions with stacks | `-Type`, `-ShowStack`, `-ProcessName` |
| `etw_dump_disk` | Disk I/O per directory/file/process | `-DirLevel`, `-ProcessName`, `-PerProcess`, `-MinMaxSize` |
| `etw_dump_file` | File I/O operations (read/write/open/close) | `-DirLevel`, `-ProcessName`, `-PerProcess`, `-FileOperation`, `-fileName` |
| `etw_dump_tcp` | TCP connection statistics | `-SortBy`, `-MinMaxRetransCount` |
| `etw_dump_network` | TCP and UDP traffic per connection | `-Protocol`, `-SortBy`, `-RemoteIpPort`, `-Details`, `-GroupBy` |
| `etw_dump_dns` | DNS query latency and results | `-DnsQueryFilter`, `-MinMaxTime` |
| `etw_dump_stats` | Trace metadata (OS, CPU, duration, etc.) | `-Properties *` |
| `etw_dump_version` | Module/DLL versions | `-dll`, `-ProcessName` |
| `etw_dump_objectref` | Handle/object tracking (leaks) | `-Leak`, `-ShowStack`, `-ProcessName` |
| `etw_dump_virtualalloc` | VirtualAlloc memory allocations | `-Details`, `-ShowStack`, `-TopNStacks` |
| `etw_dump_threadpool` | .NET ThreadPool starvation events | `-ProcessName` |
| `etw_dump_marker` | ETW marker events | `-MarkerFilter`, `-ZeroTime` |
| `etw_dump_tracelog` | Tracelogging events | `-Provider *:*` |
| `etw_dump_power` | Power profile settings | `-details`, `-Diff` |
| `etw_dump_pmc` | Performance Monitoring Counters | `-pn` |
| `etw_dump_lbr` | Last Branch Record CPU profiling | `-pn`, `-topnmethods`, `-showcaller` |

### Getting Help

**Get help for a specific command:**
```
etw_help:
  command: "CPU"
```

---

## Root-Cause Investigation of Slow Operations

**Ground conclusions in aggregate, event-backed data. Begin with method-agnostic queries; use representative stacks only to explain patterns established by the aggregates.**

### Investigation Workflow

1. Start with extracted aggregates, trace metadata, markers, and process comparisons. Identify candidate processes and the operation window without assuming which method is responsible. Check frontend and backend processes; the frontend may only be waiting for a service. Ignore asynchronous WPF render threads when attributing loading latency.
2. Keep the first query method-agnostic, but keep the investigation focused on the operation the user asked about. If the operation can block, the first blocking-data query must aggregate context-switch-derived wait and ready durations and interval counts by complete stack, scoped by the known process and time window. Include backend workers even if they use little CPU. If the caller is unknown, broaden process scope or query candidate processes separately; do not substitute the busiest process for the operation under investigation.
3. Use the ETW MCP CPU Scheduling `ThreadActivity` collection for blocking attribution: group by `SwitchInCallStack` and sum `WaitingDuration.Value` and `ReadyDuration.Value` separately. Verify that all filters were accepted. Identify the requested operation in the returned stacks, then use an observed caller or operation frame to isolate its total wait and rank the contributing blocking stacks. Break down the dominant contributors by thread as needed. Do not use sampled CPU stacks to attribute blocked time, and do not confuse the longest individual wait with the largest aggregate contributor.
4. Locate or refine the operation's time window with markers or event timestamps, then inspect worker activity within that window. First/last occurrences can span multiple bursts or idle gaps; they are not a measured continuous duration. For time-limited aggregates, use `etw_extract_timerange` and reload the resulting extract. A filter such as `-MinMaxFirst` does not clip all events to a time window.
5. Separate CPU time, blocked time, and ready-to-run delay. Group by worker and complete stack, and inspect ready-thread events for long waits. Correlate readying thread IDs and timestamps with their context-switch activity where possible; a readying thread is not necessarily the resource owner. Context-switch counts alone cannot explain latency.
6. Compare the same operation in the fast trace. Report build, dataset, and capture differences as caveats. Link the worker phase to request completion before assigning an exact portion of end-to-end latency.

**Before concluding:** For the requested operation, report the cumulative blocked and ready time, the top blocking stack groups and their shares of the operation's total blocked time, and the affected workers. Inspect readying stacks for the groups that contribute the most total wait, not just for the longest individual intervals. If any of this evidence is missing, say what could not be established and why. Do not conclude that another phase dominates end-to-end latency without showing how it gates request completion.

**Interpretation and tool-use safeguards:**

- Treat context-switch durations and counts as ground-truth evidence for blocked and ready time. Sampled CPU stacks describe sampled execution, not the cause or duration of a blocking wait.
- Cumulative waits across parallel threads can greatly exceed wall-clock duration. Do not equate aggregate method or frontend message-loop wait differences with the loading-time regression, or sum inclusive frames of the same stack.
- Missing dedicated operation events are not evidence that the operation was absent or fast. Before ruling out a blocking operation, check context-switch stacks for it. If those stacks are unavailable, incomplete, or unresolved, state that the operation's wait could not be determined from the capture.
- High logical I/O volume or sampled CPU in another phase shows that work occurred, not that it dominated the load or that the requested operation was cheap. Report the operation's own wait evidence separately from its end-to-end impact. A comparison with different workloads or builds limits attribution of the time difference; it does not invalidate waits directly observed in either trace.
- If critical-path analysis fails, verify the worker ID and valid time interval; continue with targeted scheduling/wait-stack queries rather than stopping at the failed call.
- Serialize ETWAnalyzer session commands: concurrent dump commands have produced interleaved or misassociated output. If a method-agnostic stack query is too large, split it by process or into non-overlapping time windows and merge the stack totals without counting any interval twice. Don't fall back to a handful of samples or stop at a different process's CPU profile.
- Discover the current ETW MCP schemas before constructing queries. Inspect errors returned by `start_new_query`: invalid conditions may be skipped while a query is still created. Fix missing filters before execution.
- Use the user's configured symbol server. If unresolved frames prevent attribution, resolve symbols before drawing a conclusion. Close ETL traces opened for the investigation when finished.


## Reference Files

Load these files only when the task needs them:

- [references/common-patterns.md](references/common-patterns.md) - Analysis recipes for initial investigation, CPU, memory, process, exception, handle leak, disk/file I/O, network and extended CPU metrics.
- [references/examples.md](references/examples.md) - Worked examples: UI hang, memory leak, slow startup, virus scanner impact, thread pool starvation, version comparison, extracting .etl files and time sub ranges.
- [references/troubleshooting.md](references/troubleshooting.md) - Common issues, filter syntax, time formats and process filters.
- [references/advanced-features.md](references/advanced-features.md) - StackTags, zero time, marker events and CSV export.

---

## Best Practices

1. **Start broad, then narrow:**
   - Begin with `-topN 10` to see big picture
   - Drill down with `-ProcessName` filters
   - Use `-Methods *pattern*` or `-Stacktags *pattern*` for specific investigations

2. **Use appropriate metrics:**
   - CPU analysis: Focus on `-topNMethods` and stacktags
   - Memory leaks: Use `-GlobalDiffMB` across traces
   - Hangs: Check `-SortBy Wait` and exception data

3. **Leverage multiple data sources:**
   - CPU + Exception + File I/O gives complete picture
   - Process + Memory + ObjectRef for leak investigations
   - TCP + DNS for network issues

4. **Time correlation:**
   - Use `-fld s s` to see when methods execute
   - Use `-ProcessFmt s` to see process timelines
   - Use `-ZeroTime` to align multiple traces

5. **Documentation:**
   - Use `etw_help` for command-specific details
   - Check `etw_dump_stats` for trace metadata
   - Verify data availability before deep analysis

---

## Useful Queries Quick Reference

```bash
# Quick overview
etw_dump_stats → "-Properties *"
etw_dump_process → "-SortBy StartTime"
etw_dump_cpu → "-topN 10"

# CPU deep dive
etw_dump_cpu → "-ProcessName myapp* -StackTags * -ShowTotal Method -topNMethods 150"

# Memory investigation
etw_dump_memory → "-topN 10 -Details"
etw_dump_virtualalloc → "-Details -ShowStack -TopNStacks 10"

# Exception analysis
etw_dump_exception → "-Type * -ShowStack"

# Network issues
etw_dump_tcp → "-SortBy RetransmissionCount"
etw_dump_tcp → "-SortBy RexmitBytes -MinMaxFastRetransCount 1 -Details"   # fast retransmits, congestion algorithm (CC)
etw_dump_dns → "-MinMaxTime 100ms"

# File I/O
etw_dump_file → "-PerProcess -fileName C:\\*"
etw_dump_disk → "-DirLevel 3"

# Handle leaks
etw_dump_objectref → "-Leak -ShowStack"

# Process crashes
etw_dump_process → "-Crash"
```

---

## Additional Resources

- **ETWAnalyzer GitHub:** https://github.com/Alois-xx/ETWAnalyzer
- **WPA (Windows Performance Analyzer):** For visual correlation with trace data
- **ETW Recording:** Use ETWController or wpr.exe to capture traces
- **Symbol Servers:** Configure `-SymServer` during extraction for full method names

---

## Version Information

This documentation is based on ETWAnalyzer version 4.5.0.1+ with MCP server integration.

For questions or issues with the MCP server, contact the ETWAnalyzer team or file an issue on the GitHub repository.
