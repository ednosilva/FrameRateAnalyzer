namespace FrameRateAnalyzer.Domain;

public record FrameRateStats
{
    /// <summary>
    /// As métricas não podem ser negativas, mas podem ser NaN: o 0,1% low de uma run com menos de 500 frames
    /// não existe e fica NaN.
    /// </summary>
    public FrameRateStats(double average, double tenPercentLowAverage, double onePercentLowAverage,
        double zeroPointOnePercentLowAverage)
    {
        // Não use ArgumentOutOfRangeException.ThrowIfNegative: ele olha o bit de sinal, e double.NaN tem esse
        // bit ligado, então NaN seria recusado como negativo. Comparações com NaN são sempre falsas.
        ThrowIfNegative(average, nameof(average));
        ThrowIfNegative(tenPercentLowAverage, nameof(tenPercentLowAverage));
        ThrowIfNegative(onePercentLowAverage, nameof(onePercentLowAverage));
        ThrowIfNegative(zeroPointOnePercentLowAverage, nameof(zeroPointOnePercentLowAverage));

        Average = average;
        TenPercentLowAverage = tenPercentLowAverage;
        OnePercentLowAverage = onePercentLowAverage;
        ZeroPointOnePercentLowAverage = zeroPointOnePercentLowAverage;
    }

    private static void ThrowIfNegative(double value, string paramName)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(paramName, value, "As métricas de FPS não podem ser negativas.");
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