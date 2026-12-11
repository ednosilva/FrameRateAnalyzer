using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameRateCaptureTests
{
    private static FrameRateCapture CaptureWithRuns(params double[] runFps) =>
        new("Ryzen 7 7800X3D", "RTX 4070", "32GB", "Cyberpunk 2077", "Ultra 1440p", string.Empty,
            runFps.Select(fps => TestData.Run(fps)).ToList(), new DateTime(2026, 1, 1));

    [Fact]
    public void Stats_AreArithmeticMeanOfRuns()
    {
        FrameRateCapture capture = CaptureWithRuns(100, 110);

        Assert.Equal(105.0, capture.Stats.Average, 9);
        Assert.Equal(105.0, capture.Stats.OnePercentLowAverage, 9);
    }

    [Fact]
    public void RunsAverageSpread_IsBestOverWorstAverageMinusOne()
    {
        FrameRateCapture capture = CaptureWithRuns(100, 105, 102);

        Assert.Equal(0.05, capture.RunsAverageSpread, 9);
    }

    [Theory]
    [InlineData(105, false)]
    [InlineData(109, false)]
    [InlineData(111, true)]
    [InlineData(130, true)]
    public void HasInconsistentRuns_WhenSpreadExceedsTenPercent(double secondRunFps, bool expected)
    {
        Assert.Equal(expected, CaptureWithRuns(100, secondRunFps).HasInconsistentRuns);
    }

    [Fact]
    public void GameContext_IncludesResolution_OnlyWhenPresent()
    {
        Assert.Equal("Elden Ring Ultra", TestData.Capture("RTX 4070", "Elden Ring", 60, details: "Ultra").GameContext);
        Assert.Equal("Elden Ring Ultra (2560x1440)",
            TestData.Capture("RTX 4070", "Elden Ring", 60, details: "Ultra", resolution: "2560x1440").GameContext);
    }

    [Theory]
    [InlineData(new[] { 9500, 20000 }, 10, false)]
    [InlineData(new[] { 20000, 9499 }, 9, true)] // vale a run mais curta
    [InlineData(new[] { 400 }, 0, true)]
    public void ZeroPointOnePercentLow_IsUnreliable_WhenShortestRunHasFewerThanTenFrames(int[] runFrames,
        int expectedFrameCount, bool expectedUnreliable)
    {
        var capture = new FrameRateCapture("cpu", "gpu", "mem", "game", "details", "",
            runFrames.Select(frames => TestData.Run(60, frames)).ToList(), DateTime.Now);

        Assert.Equal(expectedFrameCount, capture.ZeroPointOnePercentLowFrameCount);
        Assert.Equal(expectedUnreliable, capture.HasUnreliableZeroPointOnePercentLow);
    }

    [Theory]
    [InlineData(949, true)]
    [InlineData(950, false)]
    public void OnePercentLow_IsUnreliable_BelowNineHundredFiftyFrames(int frames, bool expectedUnreliable)
    {
        var capture = new FrameRateCapture("cpu", "gpu", "mem", "game", "details", "", [TestData.Run(60, frames)], DateTime.Now);

        Assert.Equal(expectedUnreliable, capture.HasUnreliableOnePercentLow);
    }

    [Fact]
    public void Constructor_RejectsEmptyRuns()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FrameRateCapture("cpu", "gpu", "mem", "game", "details", "", [], DateTime.Now));
    }
}
