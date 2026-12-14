namespace FrameRateAnalyzer.Domain;

/// <summary>
/// Pesos de cada métrica no FPS agregado (<see cref="FrameRateStats.AggregatedFrameRate"/>).
/// Uma métrica com peso zero fica fora do cálculo.
/// </summary>
/// <remarks>
/// Os conjuntos prontos usam os mesmos pesos para cada métrica e só diferem em quais métricas incluem. O peso é
/// √2^(log₁₀ do percentil), contando a média como 100%: Avg 2, 10% low √2, 1% low 1 e 0,1% low √½. Cada década
/// a menos no percentil divide o peso por √2, então os lows mais extremos, que são também os mais ruidosos, pesam menos.
/// </remarks>
public sealed record AggregatedFrameRateWeights
{
    /// <summary>Peso da média nos conjuntos prontos: √2^2.</summary>
    public const double StandardAverageWeight = 2;

    /// <summary>Peso do 10% low nos conjuntos prontos: √2^1.</summary>
    public const double StandardTenPercentLowWeight = 1.4142135623730951;

    /// <summary>Peso do 1% low nos conjuntos prontos: √2^0.</summary>
    public const double StandardOnePercentLowWeight = 1;

    /// <summary>Peso do 0,1% low nos conjuntos prontos: √2^-1.</summary>
    public const double StandardZeroPointOnePercentLowWeight = 0.7071067811865476;

    /// <summary>
    /// Usa as quatro métricas.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AllStats =
        new("All Stats Weighted Geomean", "(Avg² · 10% low^√2 · 1% low · 0.1% low^√½)^(1/(3 + √2 + √½))",
            StandardAverageWeight, StandardTenPercentLowWeight, StandardOnePercentLowWeight, StandardZeroPointOnePercentLowWeight);

    /// <summary>
    /// Usa só a média e o 1% low.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AverageAndOnePercentLow =
        new("Avg and 1% Low Weighted Geomean", "(Avg² · 1% low)^(1/3)",
            StandardAverageWeight, 0, StandardOnePercentLowWeight, 0);

    /// <summary>
    /// Usa todas as métricas menos o 0,1% low.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AverageTenAndOnePercentLow =
        new("Avg, 10% and 1% Low Weighted Geomean", "(Avg² · 10% low^√2 · 1% low)^(1/(3 + √2))",
            StandardAverageWeight, StandardTenPercentLowWeight, StandardOnePercentLowWeight, 0);

    /// <summary>
    /// Usa todas as métricas menos o 10% low.
    /// </summary>
    public static readonly AggregatedFrameRateWeights AverageOneAndZeroPointOnePercentLow =
        new("Avg, 1% and 0.1% Low Weighted Geomean", "(Avg² · 1% low · 0.1% low^√½)^(1/(3 + √½))",
            StandardAverageWeight, 0, StandardOnePercentLowWeight, StandardZeroPointOnePercentLowWeight);

    /// <summary>
    /// Todos os conjuntos prontos. O <see cref="AverageAndOnePercentLow"/> vem primeiro: quando vários são exibidos
    /// juntos, o primeiro define a ordem dos hardwares e a referência.
    /// </summary>
    public static IReadOnlyList<AggregatedFrameRateWeights> All { get; } =
        [AverageAndOnePercentLow, AverageTenAndOnePercentLow, AverageOneAndZeroPointOnePercentLow, AllStats];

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

    /// <summary>
    /// Fração do 0,1% low no total dos pesos (0 se ele não entra no cálculo).
    /// </summary>
    public double ZeroPointOnePercentLowShare =>
        ZeroPointOnePercentLowAverage / (Average + TenPercentLowAverage + OnePercentLowAverage + ZeroPointOnePercentLowAverage);

    public override string ToString() => Name;
}
