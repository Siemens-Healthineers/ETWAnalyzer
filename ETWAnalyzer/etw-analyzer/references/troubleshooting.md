# ETWAnalyzer Troubleshooting

Common issues, filter syntax, time formats and process filters. Loaded on demand from [SKILL.md](../SKILL.md).

## Common Issues

**1. "No files loaded"**
- Make sure to call `etw_load` before dump commands
- Check file path is correct (use full absolute path)
- Verify file extension is .json7z or .json

**2. "No data found"**
- The extractor may not have included this data type
- Check what was extracted: `etw_dump_stats`
- Re-extract with needed extractors (see ETWAnalyzer documentation)

**3. Empty results**
- Process name filter may be too restrictive
- Try without filters first: `etw_dump_process` to see all processes
- Use wildcards: `-ProcessName *partial*`

**4. Too much output**
- Use `-topN` to limit processes
- Use `-topNMethods` to limit methods
- Filter by CPU/time: `-MinMaxCpuMs 100`

**5. Need more detail**
- Add `-Details` for extended metrics
- Use `-ShowStack` for exception/objectref
- Use `-ShowModuleInfo` for version info
- Use `-ThreadCount` for thread information

## Filter Syntax

ETWAnalyzer uses consistent filter syntax:

- **Multiple filters:** Separate with `;`
  - Example: `*chrome*;*firefox*`

- **Exclusions:** Prefix with `!`
  - Example: `*chrome*;!*chromers*`

- **Wildcards:** 
  - `*` matches zero or more characters
  - `?` matches zero or one character

- **Case-insensitive:** All filters are case-insensitive

## Time Formats

Many commands support `-TimeFmt` for time display:

| Format | Description | Example |
|--------|-------------|---------|
| `s` | Seconds since trace start | `45.123` |
| `Local` | Local time with date | `2024-04-28 11:55:20.123` |
| `LocalTime` | Local time without date | `11:55:20.123` |
| `UTC` | UTC time with date | `2024-04-28 09:55:20.123` |
| `UTCTime` | UTC time without date | `09:55:20.123` |

## Process Filters

`-NewProcess` values:

| Value | Meaning |
|-------|---------|
| `0` | Processes running entire trace |
| `1` | Processes started during trace |
| `-1` | Processes exited during trace |
| `2` | Started but not stopped |
| `-2` | Stopped but not started |
