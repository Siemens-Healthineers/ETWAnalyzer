using ETWAnalyzer.EventDump;
using Xunit;
using static ETWAnalyzer.EventDump.DumpDisk;

namespace ETWAnalyzer_uTest.EventDump
{
    public class DumpDiskTests
    {
        [Fact]
        public void Rows_Have_Same_Width_For_Small_And_Large_Values()
        {
            DumpDisk dumper = new();
            MatchData small = new();
            MatchData large = new()
            {
                DiskReadSizeInBytes = 200_000_000_000m,    // 200000 MB in 1s => 6 digit size and throughput
                DiskReadTimeInus = 1_000_000m,
                DiskWriteSizeInBytes = 1_000_000m,
                DiskWriteTimeInus = 12_345_678_901m,
                DiskFlushTimeInus = 123_456_789_000m,
            };

            DiskColumnWidths widths = GetDiskColumnWidths(new[] { small, large }, "F3", 8, 5);

            Assert.Equal(6, widths.Size);
            Assert.Equal(6, widths.Throughput);

            int Width(MatchData data)
            {
                (string read, string write) = dumper.FormatReadWrite(data, widths, "F3");
                return DumpFile.VisibleLength(read + write);
            }

            Assert.Equal(Width(small), Width(large));
        }
    }
}
