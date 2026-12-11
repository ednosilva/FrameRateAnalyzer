using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameRateCaptureGroupTests
{
    [Fact]
    public void Stats_AreGeometricMeanOfCaptures_PerMetric()
    {
        var group = new FrameRateCaptureGroup(
        [
            TestData.Capture(new FrameRateStats(50, 40, 20, 10), game: "A"),
            TestData.Capture(new FrameRateStats(200, 160, 80, 40), game: "B")
        ]);

        Assert.Equal(new FrameRateStats(100, 80, 40, 20).Average, group.Stats.Average, 9);
        Assert.Equal(80.0, group.Stats.TenPercentLowAverage, 9);
        Assert.Equal(40.0, group.Stats.OnePercentLowAverage, 9);
        Assert.Equal(20.0, group.Stats.ZeroPointOnePercentLowAverage, 9);
    }

    [Fact]
    public void RelativeAggregatedFrameRateByGame_DividesEachGameByReference()
    {
        var fast = new FrameRateCaptureGroup([TestData.Capture("RTX 4070", "A", 120), TestData.Capture("RTX 4070", "B", 60)]);
        var slow = new FrameRateCaptureGroup([TestData.Capture("RX 7800 XT", "A", 90), TestData.Capture("RX 7800 XT", "B", 66)]);

        IReadOnlyDictionary<string, double> relative =
            slow.RelativeAggregatedFrameRateByGame(fast, AggregatedFrameRateWeights.AllStats);

        Assert.Equal(0.75, relative["A Ultra 1440p"], 9);
        Assert.Equal(1.10, relative["B Ultra 1440p"], 9);
    }

    [Fact]
    public void RelativeAggregatedFrameRateByGame_GeometricMeanEqualsOverallRatio()
    {
        // Métricas diferentes por jogo, para o resultado depender dos pesos.
        var reference = new FrameRateCaptureGroup(
        [
            TestData.Capture(new FrameRateStats(100, 80, 60, 40), gpu: "RTX 4070", game: "A"),
            TestData.Capture(new FrameRateStats(200, 150, 90, 70), gpu: "RTX 4070", game: "B")
        ]);
        var other = new FrameRateCaptureGroup(
        [
            TestData.Capture(new FrameRateStats(90, 70, 40, 20), gpu: "RX 7800 XT", game: "A"),
            TestData.Capture(new FrameRateStats(230, 160, 100, 75), gpu: "RX 7800 XT", game: "B")
        ]);

        foreach (AggregatedFrameRateWeights weights in AggregatedFrameRateWeights.All)
        {
            double overall = other.Stats.AggregatedFrameRate(weights) / reference.Stats.AggregatedFrameRate(weights);
            double byGame = Statistics.GeometricMean(other.RelativeAggregatedFrameRateByGame(reference, weights).Values);

            Assert.Equal(overall, byGame, 9);
        }
    }

    [Fact]
    public void RelativeAggregatedFrameRateByGame_IsNaN_WhenReferenceLacksTheGame()
    {
        var reference = new FrameRateCaptureGroup([TestData.Capture("RTX 4070", "A", 60)]);
        var other = new FrameRateCaptureGroup([TestData.Capture("RX 7800 XT", "A", 60), TestData.Capture("RX 7800 XT", "B", 60)]);

        IReadOnlyDictionary<string, double> relative =
            other.RelativeAggregatedFrameRateByGame(reference, AggregatedFrameRateWeights.AverageAndOnePercentLow);

        Assert.Equal(1.0, relative["A Ultra 1440p"], 9);
        Assert.True(double.IsNaN(relative["B Ultra 1440p"]));
    }

    [Fact]
    public void RelativeAggregatedFrameRateByGame_ToItself_IsOne()
    {
        var group = new FrameRateCaptureGroup([TestData.Capture("RTX 4070", "A", 60), TestData.Capture("RTX 4070", "B", 144)]);

        Assert.All(group.RelativeAggregatedFrameRateByGame(group, AggregatedFrameRateWeights.AllStats).Values,
            v => Assert.Equal(1.0, v, 9));
    }

    [Fact]
    public void TakesHardwareFromCaptures()
    {
        var group = new FrameRateCaptureGroup([TestData.Capture("RX 7800 XT", "A", 60)]);

        Assert.Equal(("Ryzen 7 7800X3D", "RX 7800 XT", "32GB"), (group.Cpu, group.Gpu, group.Memory));
    }

    [Fact]
    public void Constructor_RejectsCapturesFromDifferentHardware()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameRateCaptureGroup(
            [TestData.Capture("RTX 4070", "A", 60), TestData.Capture("RX 7800 XT", "A", 60)]));
    }

    [Fact]
    public void Constructor_RejectsEmptyList()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameRateCaptureGroup([]));
    }
}
