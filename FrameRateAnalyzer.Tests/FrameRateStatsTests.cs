using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameRateStatsTests
{
    private static readonly FrameRateStats Fast = new(100, 80, 50, 40);
    private static readonly FrameRateStats Slow = new(90, 60, 30, 20);

    [Fact]
    public void AggregatedFrameRate_AllStats_UsesWeights4321()
    {
        double expected = Math.Pow(Math.Pow(100, 4) * Math.Pow(80, 3) * Math.Pow(50, 2) * 40, 1.0 / 10);

        Assert.Equal(expected, Fast.AggregatedFrameRate(AggregatedFrameRateWeights.AllStats), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageAndOnePercentLow_IsSquareRootOfProduct()
    {
        var stats = new FrameRateStats(100, 70, 25, 10);

        Assert.Equal(50.0, stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageAndOnePercentLow), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageTenAndOnePercentLow_UsesWeights4_3_2()
    {
        var stats = new FrameRateStats(64, 32, 8, 4);

        // ((2⁶)⁴ · (2⁵)³ · (2³)²)^(1/9) = (2^(24 + 15 + 6))^(1/9) = 2⁵
        Assert.Equal(32.0, stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageTenAndOnePercentLow), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageOneAndZeroPointOnePercentLow_UsesWeights55_35_1()
    {
        double expected = Math.Pow(Math.Pow(100, 5.5) * Math.Pow(50, 3.5) * 40, 1.0 / 10);

        Assert.Equal(expected, Fast.AggregatedFrameRate(AggregatedFrameRateWeights.AverageOneAndZeroPointOnePercentLow), 9);
    }

    [Fact]
    public void AggregatedFrameRate_OfEqualMetrics_IsThatValue()
    {
        var stats = new FrameRateStats(60, 60, 60, 60);

        foreach (AggregatedFrameRateWeights weights in AggregatedFrameRateWeights.All)
            Assert.Equal(60.0, stats.AggregatedFrameRate(weights), 9);
    }

    [Fact]
    public void MissingZeroPointOnePercentLow_OnlyAffectsAggregatesThatUseIt()
    {
        var stats = new FrameRateStats(100, 80, 50, double.NaN);

        Assert.True(double.IsNaN(stats.AggregatedFrameRate(AggregatedFrameRateWeights.AllStats)));
        Assert.Equal(Math.Sqrt(100 * 50), stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageAndOnePercentLow), 9);
        Assert.Equal(Math.Pow(Math.Pow(100, 4) * Math.Pow(80, 3) * Math.Pow(50, 2), 1.0 / 9), stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageTenAndOnePercentLow), 9);
        Assert.True(double.IsNaN(stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageOneAndZeroPointOnePercentLow)));
    }

    [Fact]
    public void RelativePerformance_DividesEachMetricByReference()
    {
        FrameRateStats relative = Slow.RelativePerformance(Fast);

        Assert.Equal(0.9, relative.Average, 9);
        Assert.Equal(0.75, relative.TenPercentLowAverage, 9);
        Assert.Equal(0.6, relative.OnePercentLowAverage, 9);
        Assert.Equal(0.5, relative.ZeroPointOnePercentLowAverage, 9);
    }

    [Fact]
    public void AggregatedFrameRateOfRatios_EqualsRatioOfAggregatedFrameRates()
    {
        FrameRateStats relative = Slow.RelativePerformance(Fast);

        foreach (AggregatedFrameRateWeights weights in AggregatedFrameRateWeights.All)
        {
            double ratioOfAggregates = Slow.AggregatedFrameRate(weights) / Fast.AggregatedFrameRate(weights);

            Assert.Equal(ratioOfAggregates, relative.AggregatedFrameRate(weights), 9);
        }
    }

    [Fact]
    public void RelativePerformance_ToItself_IsOne()
    {
        FrameRateStats relative = Fast.RelativePerformance(Fast);

        Assert.Equal(new FrameRateStats(1, 1, 1, 1), relative);
    }

    [Fact]
    public void Constructor_RejectsNegativeValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameRateStats(60, 50, -1, 30));
    }
}
