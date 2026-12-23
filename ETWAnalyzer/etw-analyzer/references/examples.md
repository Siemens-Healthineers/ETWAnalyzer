# ETWAnalyzer Real-World Examples

Worked investigations. Loaded on demand from [SKILL.md](../SKILL.md).

## Example 1: Investigating UI Hang

**Scenario:** Application UI becomes unresponsive for several seconds

```
1. Load trace
   etw_load → "C:\Traces\UIHang.json7z"

2. Check CPU during hang window
   etw_dump_cpu → "-Methods * -MinMaxFirst 45 50 -topNMethods 30"
   
3. Look for long waits
   etw_dump_cpu → "-SortBy Wait -topN 5 -topNMethods 50"
   
4. Check for exceptions
   etw_dump_exception → "-ShowStack"
```

## Example 2: Memory Leak Detection

**Scenario:** Process memory grows over time

```
1. Load multiple sequential traces
   etw_load → "C:\Traces\LongRun" (directory with multiple files)
   recursive: true
   
2. Find leaking processes
   etw_dump_memory → "-GlobalDiffMB 100"
   
3. Investigate VirtualAlloc patterns
   etw_dump_virtualalloc → "-ProcessName leaky.exe -Details -ShowStack -TopNStacks 20"
   
4. Check handle leaks
   etw_dump_objectref → "-Leak -ProcessName leaky.exe -ShowStack"
```

## Example 3: Slow Startup Investigation

**Scenario:** Application startup time has regressed

```
1. Load trace
   etw_load → "C:\Traces\Startup.json7z"
   
2. See process start order
   etw_dump_process → "-ProcessFmt s -SortBy StartTime"
   
3. Analyze startup CPU
   etw_dump_cpu → "-ProcessName myapp.exe -Methods * -fld s s -SortBy CPU -topnmethods 150"

4. Analyze startup wait
   etw_dump_cpu → "-ProcessName myapp.exe -Methods * -fld s s -SortBy wait -topnmethods 150"
   
5. Check for file I/O delays
   etw_dump_file → "-ProcessName myapp.exe -PerProcess"
   
6. Look for network delays
   etw_dump_tcp → "-ProcessName myapp.exe"
   etw_dump_dns → "-MinMaxTime 50ms"
```

## Example 4: Finding Virus Scanner Impact

**Scenario:** Suspecting AV software slowing down operations

```
1. Load trace
   etw_load → "C:\Traces\Performance.json7z"
   
2. Check for AV drivers
   etw_dump_cpu → "-ShowModuleInfo Driver -topN 50"
   
3. Look for antivirus stacktaqs
   etw_dump_cpu → "-StackTags *Virus*"
   
4. Check disk I/O patterns
   etw_dump_disk → "-PerProcess"
```

## Example 5: Thread Pool Starvation

**Scenario:** .NET application has delayed task execution

```
1. Load trace
   etw_load → "C:\Traces\ThreadIssue.json7z"
   
2. Check for thread starvation events
   etw_dump_threadpool → "-ProcessName myapp.exe"
  
3. Analyze wait times
   etw_dump_cpu → "-ProcessName myapp.exe -SortBy Wait -topNMethods 150"
```

## Example 6: Comparing Performance Between Versions

**Scenario:** Need to compare two builds

```
1. Load both traces
   etw_load → "C:\Traces\Baseline.json7z"
   etw_load → "C:\Traces\New.json7z" (keepOldFiles: true)
   
2. Compare CPU totals
   etw_dump_cpu → "-ProcessName myapp.exe -ShowTotal Process"
   
3. Compare specific methods
   etw_dump_cpu → "-Methods *Initialize* -ProcessName myapp.exe"
   
4. Compare memory usage
   etw_dump_memory → "-ProcessName myapp.exe"
```

## Example 7: Extracting a Raw .etl Recording

**Scenario:** You only have a raw `.etl` recording and need to analyze it

```
1. Extract the full trace into .json7z files
   etw_extract → etlFile: "C:\Traces\Issue.etl", extractors: "All", arguments: "-symServer MS"

2. Load the produced extract
   etw_load → "C:\Traces\Extract\Issue.json7z"

3. Query the data
   etw_dump_stats → "-Properties *"
   etw_dump_cpu   → "-topN 10"
```

## Example 8: Extracting Only a Time Sub Range

**Scenario:** A large trace where only a few seconds around the problem are relevant

```
1. Extract only the interesting time window (seconds since trace start)
   etw_extract_timerange → etlFile: "C:\Traces\Big.etl", regions: "45.0 50.0"
   (or a duration relative to start: regions: "45.0 +5")

2. Load the time sliced extract
   etw_load → "C:\Traces\Extract\Big_Time_45-50.json7z"

3. Focus analysis on that window
   etw_dump_cpu → "-Methods * -topNMethods 50 -SortBy CPU"
```
