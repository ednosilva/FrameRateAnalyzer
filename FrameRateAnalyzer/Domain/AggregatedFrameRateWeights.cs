namespace FrameRateAnalyzer.Domain;

/// <summary>
/// Pesos de cada métrica no FPS agregado (<see cref="FrameRateStats.AggregatedFrameRate"/>).
/// Uma métrica com peso zero fica fora do cálculo.
/// </summary>
public sealed record AggregatedFrameRateWeights
{
    /// <summary>
    /// Usa as quatro métricas, com pesos Avg 4, 10% low 3, 1% low 2 e 0,1% low 1.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AllStats = new(
        "All Stats Weighted Geomean", "(Avg⁴ · 10% low³ · 1% low² · 0.1% low)^(1/10)", 4, 3, 2, 1);

    /// <summary>
    /// Usa só a média e o 1% low, com o mesmo peso.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AverageAndOnePercentLow = new(
        "Avg and 1% Low Avg Geomean", "√(Avg · 1% low)", 1, 0, 1, 0);

    public static IReadOnlyList<AggregatedFrameRateWeights> All { get; } = [AllStats, AverageAndOnePercentLow];

    public AggregatedFrameRateWeights(string name, string formula, double average, double tenPercentLowAverage,
        double onePercentLowAverage, double zeroPointOnePercentLowAverage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));
        ArgumentOutOfRangeException.ThrowIfNegative(average, nameof(average));
        ArgumentOutOfRangeException.ThrowIfNegative(tenPercentLowAverage, nameof(tenPercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(onePercentLowAverage, nameof(onePercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(zeroPointOnePercentLowAverage, nameof(zeroPointOnePercentLowAverage));

        if (average + tenPercentLowAverage + onePercentLowAverage + zeroPointOnePercentLowAverage <= 0)
            throw new ArgumentException("Pelo menos uma métrica precisa ter peso positivo.");

        Name = name;
        Formula = formula;
        Average = average;
        TenPercentLowAverage = tenPercentLowAverage;
        OnePercentLowAverage = onePercentLowAverage;
        ZeroPointOnePercentLowAverage = zeroPointOnePercentLowAverage;
    }

    public string Name { get; }

    /// <summary>
    /// Fórmula para exibição.
    /// </summary>
    public string Formula { get; }

    public double Average { get; }

    public double TenPercentLowAverage { get; }

    public double OnePercentLowAverage { get; }

    public double ZeroPointOnePercentLowAverage { get; }

    public override string ToString() => Name;
}
