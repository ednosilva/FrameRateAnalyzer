using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class StatisticsTests
{
    [Theory]
    [InlineData(new[] { 2.0, 8.0 }, 4.0)]
    [InlineData(new[] { 1.0, 10.0, 100.0 }, 10.0)]
    [InlineData(new[] { 60.0 }, 60.0)]
    public void GeometricMean_ReturnsNthRootOfProduct(double[] values, double expected)
    {
        Assert.Equal(expected, Statistics.GeometricMean(values), 9);
    }

    [Fact]
    public void GeometricMean_OfEmptyList_IsNaN()
    {
        Assert.True(double.IsNaN(Statistics.GeometricMean([])));
    }

    [Fact]
    public void WeightedGeometricMean_WithEqualWeights_EqualsGeometricMean()
    {
        double weighted = Statistics.WeightedGeometricMean([(2.0, 1.0), (8.0, 1.0)]);

        Assert.Equal(4.0, weighted, 9);
    }

    [Fact]
    public void WeightedGeometricMean_AppliesWeightsAsExponents()
    {
        // (2³ · 16)^(1/4) = (2³ · 2⁴)^(1/4) = 2^(7/4)
        double weighted = Statistics.WeightedGeometricMean([(2.0, 3.0), (16.0, 1.0)]);

        Assert.Equal(Math.Pow(2, 7.0 / 4), weighted, 9);
    }

    [Fact]
    public void WeightedGeometricMean_IgnoresZeroWeightValues_EvenNaN()
    {
        double weighted = Statistics.WeightedGeometricMean([(4.0, 1.0), (double.NaN, 0.0)]);

        Assert.Equal(4.0, weighted, 9);
    }

    [Fact]
    public void WeightedGeometricMean_WithoutPositiveWeights_IsNaN()
    {
        Assert.True(double.IsNaN(Statistics.WeightedGeometricMean([(4.0, 0.0), (9.0, 0.0)])));
    }

    [Fact]
    public void WeightedGeometricMean_WithNegativeWeight_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Statistics.WeightedGeometricMean([(4.0, 1.0), (9.0, -1.0)]));
    }
}
