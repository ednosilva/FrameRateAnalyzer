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
    public void StandardWeights_AreSquareRootOfTwoToTheLog10OfThePercentile()
    {
        // Avg conta como 100% (log₁₀ = 2), 10% → 1, 1% → 0, 0,1% → -1.
        // As constantes vão como "expected" porque o analisador do xUnit (xUnit2000) exige; o teste é o mesmo.
        Assert.Equal(AggregatedFrameRateWeights.StandardAverageWeight, Math.Pow(Math.Sqrt(2), 2), 12);
        Assert.Equal(AggregatedFrameRateWeights.StandardTenPercentLowWeight, Math.Pow(Math.Sqrt(2), 1), 12);
        Assert.Equal(AggregatedFrameRateWeights.StandardOnePercentLowWeight, Math.Pow(Math.Sqrt(2), 0), 12);
        Assert.Equal(AggregatedFrameRateWeights.StandardZeroPointOnePercentLowWeight, Math.Pow(Math.Sqrt(2), -1), 12);
    }

    [Fact]
    public void All_UseTheStandardWeightOrZeroForEachMetric()
    {
        foreach (AggregatedFrameRateWeights weights in AggregatedFrameRateWeights.All)
        {
            Assert.Contains(weights.Average, new[] { 0, AggregatedFrameRateWeights.StandardAverageWeight });
            Assert.Contains(weights.TenPercentLowAverage, new[] { 0, AggregatedFrameRateWeights.StandardTenPercentLowWeight });
            Assert.Contains(weights.OnePercentLowAverage, new[] { 0, AggregatedFrameRateWeights.StandardOnePercentLowWeight });
            Assert.Contains(weights.ZeroPointOnePercentLowAverage, new[] { 0, AggregatedFrameRateWeights.StandardZeroPointOnePercentLowWeight });
        }
    }

    [Fact]
    public void AllStats_UsesEveryMetric()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AllStats;

        Assert.Equal((2.0, Math.Sqrt(2), 1.0, Math.Sqrt(0.5)),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AverageAndOnePercentLow_IgnoresTenAndZeroPointOnePercentLows()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageAndOnePercentLow;

        Assert.Equal((2.0, 0.0, 1.0, 0.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AverageTenAndOnePercentLow_IgnoresZeroPointOnePercentLow()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageTenAndOnePercentLow;

        Assert.Equal((2.0, Math.Sqrt(2), 1.0, 0.0),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void AverageOneAndZeroPointOnePercentLow_IgnoresTenPercentLow()
    {
        AggregatedFrameRateWeights weights = AggregatedFrameRateWeights.AverageOneAndZeroPointOnePercentLow;

        Assert.Equal((2.0, 0.0, 1.0, Math.Sqrt(0.5)),
            (weights.Average, weights.TenPercentLowAverage, weights.OnePercentLowAverage, weights.ZeroPointOnePercentLowAverage));
    }

    [Fact]
    public void ZeroPointOnePercentLowShare_IsItsFractionOfTheTotalWeight()
    {
        Assert.Equal(Math.Sqrt(0.5) / (3 + Math.Sqrt(2) + Math.Sqrt(0.5)), AggregatedFrameRateWeights.AllStats.ZeroPointOnePercentLowShare, 12);
        Assert.Equal(0.0, AggregatedFrameRateWeights.AverageAndOnePercentLow.ZeroPointOnePercentLowShare);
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
