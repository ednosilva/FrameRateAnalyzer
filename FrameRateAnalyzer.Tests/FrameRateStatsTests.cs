using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameRateStatsTests
{
    private static readonly FrameRateStats Fast = new(100, 80, 50, 40);
    private static readonly FrameRateStats Slow = new(90, 60, 30, 20);

    private static readonly double Sqrt2 = Math.Sqrt(2);
    private static readonly double SqrtHalf = Math.Sqrt(0.5);

    [Fact]
    public void AggregatedFrameRate_AllStats_UsesWeights2_Sqrt2_1_SqrtHalf()
    {
        double expected = Math.Pow(Math.Pow(100, 2) * Math.Pow(80, Sqrt2) * 50 * Math.Pow(40, SqrtHalf), 1 / (3 + Sqrt2 + SqrtHalf));

        Assert.Equal(expected, Fast.AggregatedFrameRate(AggregatedFrameRateWeights.AllStats), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageAndOnePercentLow_UsesWeights2_1()
    {
        var stats = new FrameRateStats(100, 70, 12.5, 10);

        // (100² · 12,5)^(1/3) = 125000^(1/3) = 50
        Assert.Equal(50.0, stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageAndOnePercentLow), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageTenAndOnePercentLow_UsesWeights2_Sqrt2_1()
    {
        double expected = Math.Pow(Math.Pow(100, 2) * Math.Pow(80, Sqrt2) * 50, 1 / (3 + Sqrt2));

        Assert.Equal(expected, Fast.AggregatedFrameRate(AggregatedFrameRateWeights.AverageTenAndOnePercentLow), 9);
    }

    [Fact]
    public void AggregatedFrameRate_AverageOneAndZeroPointOnePercentLow_UsesWeights2_1_SqrtHalf()
    {
        double expected = Math.Pow(Math.Pow(100, 2) * 50 * Math.Pow(40, SqrtHalf), 1 / (3 + SqrtHalf));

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
        Assert.Equal(Math.Pow(100 * 100 * 50, 1.0 / 3), stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageAndOnePercentLow), 9);
        Assert.Equal(Math.Pow(Math.Pow(100, 2) * Math.Pow(80, Sqrt2) * 50, 1 / (3 + Sqrt2)), stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageTenAndOnePercentLow), 9);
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
