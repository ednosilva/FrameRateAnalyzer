using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameCaptureRunTests
{
    /// <summary>
    /// 1000 frames: 990 de 10 ms e 10 de 20 ms. Os 10 frames lentos são exatamente o pior 1%.
    /// </summary>
    private static List<double> FrameTimesWithSlowOnePercent() =>
        [.. Enumerable.Repeat(10.0, 990), .. Enumerable.Repeat(20.0, 10)];

    [Fact]
    public void Average_IsOneThousandDividedByMeanFrameTime()
    {
        var run = new FrameCaptureRun("run", FrameTimesWithSlowOnePercent());

        // Frametime médio: (990 · 10 + 10 · 20) / 1000 = 10,1 ms.
        Assert.Equal(1000.0 / 10.1, run.Stats.Average, 9);
    }

    [Fact]
    public void Lows_AreMeanOfWorstFrameTimes_ConvertedToFps()
    {
        var run = new FrameCaptureRun("run", FrameTimesWithSlowOnePercent());

        // 10% low: piores 100 frames = 10 de 20 ms + 90 de 10 ms, média 11 ms.
        Assert.Equal(1000.0 / 11.0, run.Stats.TenPercentLowAverage, 9);
        // 1% low: piores 10 frames, todos de 20 ms.
        Assert.Equal(50.0, run.Stats.OnePercentLowAverage, 9);
        // 0,1% low: pior frame, de 20 ms.
        Assert.Equal(50.0, run.Stats.ZeroPointOnePercentLowAverage, 9);
    }

    [Fact]
    public void Stats_DoNotDependOnFrameOrder()
    {
        List<double> frameTimes = FrameTimesWithSlowOnePercent();
        List<double> shuffled = frameTimes.OrderBy(_ => Random.Shared.Next()).ToList();

        Assert.Equal(new FrameCaptureRun("a", frameTimes).Stats, new FrameCaptureRun("b", shuffled).Stats);
    }

    [Fact]
    public void ConstantFrameTimes_GiveTheSameFpsInAllMetrics()
    {
        var run = TestData.Run(fps: 120);

        Assert.Equal(120.0, run.Stats.Average, 9);
        Assert.Equal(120.0, run.Stats.TenPercentLowAverage, 9);
        Assert.Equal(120.0, run.Stats.OnePercentLowAverage, 9);
        Assert.Equal(120.0, run.Stats.ZeroPointOnePercentLowAverage, 9);
    }

    [Theory]
    [InlineData(499, true)]
    [InlineData(500, false)] // 0,5 frame arredonda para 1.
    [InlineData(501, false)]
    [InlineData(1000, false)]
    public void ZeroPointOnePercentLow_IsNaN_WhenRunHasTooFewFrames(int frameCount, bool expectedNaN)
    {
        var run = TestData.Run(fps: 60, frameCount: frameCount);

        Assert.Equal(expectedNaN, double.IsNaN(run.Stats.ZeroPointOnePercentLowAverage));
        Assert.False(double.IsNaN(run.Stats.OnePercentLowAverage));
    }

    [Theory]
    [InlineData(1500, 2)] // 1,5 → 2
    [InlineData(2500, 3)] // 2,5 → 3 (com o arredondamento padrão do .NET, seria 2)
    [InlineData(2499, 2)]
    public void Lows_RoundHalfFrameUp(int frameCount, int expectedWorstFrames)
    {
        // Frametimes 1, 2, ..., n ms, todos diferentes: cada quantidade de piores frames dá uma média diferente.
        // Os k piores são n, n-1, ..., n-k+1, com média n - (k-1)/2.
        List<double> frameTimes = Enumerable.Range(1, frameCount).Select(i => (double)i).ToList();
        double expected = 1000.0 / (frameCount - (expectedWorstFrames - 1) / 2.0);

        Assert.Equal(expected, new FrameCaptureRun("a", frameTimes).Stats.ZeroPointOnePercentLowAverage, 9);
    }

    [Theory]
    [InlineData(400, 4, 0)]
    [InlineData(2000, 20, 2)]
    [InlineData(9499, 95, 9)]
    [InlineData(9500, 95, 10)]
    public void LowFrameCounts_FollowRunLength(int frameCount, int expectedOnePercent, int expectedZeroPointOnePercent)
    {
        FrameCaptureRun run = TestData.Run(60, frameCount);

        Assert.Equal(expectedOnePercent, run.OnePercentLowFrameCount);
        Assert.Equal(expectedZeroPointOnePercent, run.ZeroPointOnePercentLowFrameCount);
    }

    [Fact]
    public void Constructor_RejectsEmptyFrameTimes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameCaptureRun("run", []));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_RejectsBlankHash(string hash)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FrameCaptureRun(hash, TestData.ConstantFrameTimes(60)));
    }
}
