using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class AggregatedFrameRateWeightsTests
{
    [Fact]
    public void All_ListsBothWeightSets_WithAllStatsFirst()
    {
        Assert.Equal([AggregatedFrameRateWeights.AllStats, AggregatedFrameRateWeights.AverageAndOnePercentLow],
            AggregatedFrameRateWeights.All);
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
