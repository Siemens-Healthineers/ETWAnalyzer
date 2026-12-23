# ETWAnalyzer Advanced Features

StackTags, zero time, marker events and CSV export. Loaded on demand from [SKILL.md](../SKILL.md).

## StackTags

StackTags group CPU consumption by semantic categories (e.g., .NET GC, JIT, WPF rendering, SQL queries).

**View all stacktags:**
```
etw_dump_cpu:
  arguments: "-StackTags * -ProcessName myapp.exe -ShowTotal Method"
```

**Filter specific categories:**
```
etw_dump_cpu:
  arguments: "-StackTags *GC*;*JIT* -ShowTotal Process"
```

## Zero Time

Shift time baseline for relative analysis:

**Relative to first method occurrence:**
```
etw_dump_cpu:
  arguments: "-Methods *Initialize* -ZeroTime First *OnClick* -fld s s"
```

**Relative to process start:**
```
etw_dump_cpu:
  arguments: "-ZeroTime ProcessStart -ZeroProcessName myapp.exe -fld s s"
```

## Marker Events

Correlate with custom ETW markers:

```
etw_dump_marker:
  arguments: "-MarkerFilter *TestStart* -ZeroTime marker *TestStart*"
```

## CSV Export

All dump commands support `-csv` for exporting to files. These can be examined further. 

```
etw_dump_cpu:
  arguments: "-ProcessName myapp.exe -Methods * -csv C:\\Results\\cpu_data.csv"
```
