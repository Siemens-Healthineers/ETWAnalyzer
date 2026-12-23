# ETWAnalyzer Common Patterns

Analysis recipes per area (CPU, memory, process, exception, handle, disk/file, network, extended CPU). Loaded on demand from [SKILL.md](../SKILL.md).

## 1. Initial Trace Investigation

**Load and get basic stats:**
```
etw_load → "E:\Traces\Issue.json7z"
etw_dump_stats → arguments: "-Properties *"
```

**Find top CPU consumers:**
```
etw_dump_cpu:
  arguments: "-topN 10"
```

**See process timeline:**
```
etw_dump_process:
  arguments: "-ProcessFmt s -SortBy StartTime"
```

## 2. CPU Analysis

**Top processes with method breakdown:**
```
etw_dump_cpu:
  arguments: "-topN 5 -topNMethods 150"
```

**Analyze specific process with stacktags:**
```
etw_dump_cpu:
  arguments: "-ProcessName *Viewing* -StackTags * -ShowTotal Process"
```

**Find methods waiting longest:**
```
etw_dump_cpu:
  arguments: "-Methods * -topNMethods 150 -SortBy wait"
```

**Find top CPU consumer methods deepest in stacktrace. Useful to find CPU hogs which a nearly stacktrace view by using aggregates.**
```
etw_dump_cpu:
  arguments: "-Methods * -topNMethods 150 -SortBy stackdepth"
```

**Find methods consuming most CPU:**
```
etw_dump_cpu:
  arguments: "-Methods * -topNMethods 150 -SortBy CPU"
```

**Show first/last occurrence of methods (for duration analysis):**
```
etw_dump_cpu:
  arguments: "-ProcessName myapp.exe -Methods *Initialize* -fld s s"
```

**Include thread count and module info:**
```
etw_dump_cpu:
  arguments: "-ProcessName myapp.exe -Methods * -ThreadCount -ShowModuleInfo"
```

**Filter by CPU time:**
```
etw_dump_cpu:
  arguments: "-MinMaxCpuMs 100 -ProcessName myapp.exe"
```

## 3. Memory Analysis

**Top memory consumers:**
```
etw_dump_memory:
  arguments: "-topN 10 -SortBy Commit"
```

**Find memory leaks across multiple traces:**
```
etw_dump_memory:
  arguments: "-GlobalDiffMB 500"
```

**Total machine memory:**
```
etw_dump_memory:
  arguments: "-TotalMemory"
```

## 4. Process Analysis

**Find crashed processes:**
```
etw_dump_process:
  arguments: "-Crash"
```

**Show process tree:**
```
etw_dump_process:
  arguments: "-SortBy Tree"
```

**New processes started during trace:**
```
etw_dump_process:
  arguments: "-NewProcess 1"
```

**Filter by process name:**
```
etw_dump_process:
  arguments: "-ProcessName *chrome*;!*chromers*"
```

## 5. Exception Analysis

**All exceptions with stacks:**
```
etw_dump_exception:
  arguments: "-ShowStack"
```

**Filter by exception type:**
```
etw_dump_exception:
  arguments: "-Type *TimeoutException* -ShowStack"
```

## 6. Handle Leak Investigation

**Find handle leaks:**
```
etw_dump_objectref:
  arguments: "-Leak -ShowStack -ProcessName myapp.exe"
```

**Show top stack traces:**
```
etw_dump_virtualalloc:
  arguments: "-Details -ShowStack -TopNStacks 10 -ProcessName myapp.exe"
```

## 7. Disk and File I/O

**Disk I/O by directory:**
```
etw_dump_disk:
  arguments: "-DirLevel 3 -PerProcess"
```

**File operations:**
```
etw_dump_file:
  arguments: "-PerProcess -fileName E:\\Data\\*"
```

## 8. Network Analysis

**TCP connections with retransmissions:**
```
etw_dump_tcp:
  arguments: "-SortBy RetransmissionCount -MinMaxRetransCount 1"
```

**DNS queries taking too long:**
```
etw_dump_dns:
  arguments: "-MinMaxTime 20ms"
```

## 9. Extended CPU Metrics

**Show detailed CPU data with frequency and ready percentile times:**
```
etw_dump_cpu:
  arguments: "-topN 3 -topNMethods 10 -Details"
```

**Normalized CPU time (for frequency comparison):**
```
etw_dump_cpu:
  arguments: "-topN 5 -Details -Normalize"
```

**Hide specific columns:**
```
etw_dump_cpu:
  arguments: "-topN 5 -Details -NoFrequency -NoReady"
```
