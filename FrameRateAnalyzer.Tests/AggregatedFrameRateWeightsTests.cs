using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class AggregatedFrameRateWeightsTests
{
    [Fact]
    public void All_ListsEveryWeightSet_WithAverageAndOnePercentLowFirst()
    {
        Assert.Equal(
            [
                AggregatedFrameRateWeights.AverageAndOnePercentLow,
                AggregatedFrameRateWeights.AverageTenAndOnePercentLow,
                AggregatedFrameRateWeights.AverageOneAndZeroPointOnePercentLow,
                AggregatedFrameRateWeights.AllStats
            ],
            AggregatedFrameRateWeights.All);
    }

    [Fact]
    public void All_HasDistinctNames()
    {
        Assert.Equal(AggregatedFrameRateWeights.All.Count, AggregatedFrameRateWeights.All.Select(w => w.Name).Distinct().Count());
    }

    [Fact]
    public void AverageTenAndOnePercentLow_IgnoresZeroPointOnePercentLow_WithWeights4_3_2()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageTenAndOnePercentLow;

        Assert.Equal((4.0, 3.0, 2.0, 0.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AverageOneAndZeroPointOnePercentLow_IgnoresTenPercentLow_WithWeights55_35_1()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageOneAndZeroPointOnePercentLow;

        Assert.Equal((5.5, 0.0, 3.5, 1.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AllStats_WeightsAreFourThreeTwoOne()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AllStats;

        Assert.Equal((4.0, 3.0, 2.0, 1.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AverageAndOnePercentLow_IgnoresTenAndZeroPointOnePercentLows()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageAndOnePercentLow;

        Assert.Equal((1.0, 0.0, 1.0, 0.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void ToString_ReturnsName()
    {
        Assert.Equal(AggregatedFrameRateWeights.AllStats.Name, AggregatedFrameRateWeights.AllStats.ToString());
    }

    [Fact]
    public void Constructor_RejectsNegativeWeight()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AggregatedFrameRateWeights("x", "f", 1, -1, 1, 1));
    }

    [Fact]
    public void Constructor_RequiresAtLeastOnePositiveWeight()
    {
        Assert.Throws<ArgumentException>(() => new AggregatedFrameRateWeights("x", "f", 0, 0, 0, 0));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_RejectsBlankName(string name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new AggregatedFrameRateWeights(name, "f", 1, 1, 1, 1));
    }
}
