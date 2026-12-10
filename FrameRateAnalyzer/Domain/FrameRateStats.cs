namespace FrameRateAnalyzer.Domain;

public record FrameRateStats
{
    public FrameRateStats(double average, double tenPercentLowAverage, double onePercentLowAverage,
        double zeroPointOnePercentLowAverage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(average, nameof(average));
        ArgumentOutOfRangeException.ThrowIfNegative(tenPercentLowAverage, nameof(tenPercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(onePercentLowAverage, nameof(onePercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(zeroPointOnePercentLowAverage, nameof(zeroPointOnePercentLowAverage));

        Average = average;
        TenPercentLowAverage = tenPercentLowAverage;
        OnePercentLowAverage = onePercentLowAverage;
        ZeroPointOnePercentLowAverage = zeroPointOnePercentLowAverage;
    }

    public double Average { get; }

    public double TenPercentLowAverage { get; }

    public double OnePercentLowAverage { get; }

    public double ZeroPointOnePercentLowAverage { get; }

    /// <summary>
    /// Média geométrica das métricas, ponderada pelos pesos informados. Métricas com peso zero ficam fora,
    /// então um 0,1% low ausente (NaN, em runs curtas) não afeta um agregado que não o usa.
    /// </summary>
    public double AggregatedFrameRate(AggregatedFrameRateWeights weights)
    {
        ArgumentNullException.ThrowIfNull(weights, nameof(weights));

        return Statistics.WeightedGeometricMean(
        [
            (Average, weights.Average),
            (TenPercentLowAverage, weights.TenPercentLowAverage),
            (OnePercentLowAverage, weights.OnePercentLowAverage),
            (ZeroPointOnePercentLowAverage, weights.ZeroPointOnePercentLowAverage)
        ]);
    }

    /// <summary>
    /// Razão de cada métrica em relação à referência. O FPS agregado das razões é igual à razão dos
    /// FPS agregados, para qualquer conjunto de pesos.
    /// </summary>
    public FrameRateStats RelativePerformance(FrameRateStats reference)
    {
        ArgumentNullException.ThrowIfNull(reference, nameof(reference));

        double average = Average / reference.Average;
        double tenPercentLowAverage = TenPercentLowAverage / reference.TenPercentLowAverage;
        double onePercentLowAverage = OnePercentLowAverage / reference.OnePercentLowAverage;
        double zeroPointOnePercentLowAverage = ZeroPointOnePercentLowAverage / reference.ZeroPointOnePercentLowAverage;

        return new FrameRateStats(average, tenPercentLowAverage, onePercentLowAverage, zeroPointOnePercentLowAverage);
    }
};