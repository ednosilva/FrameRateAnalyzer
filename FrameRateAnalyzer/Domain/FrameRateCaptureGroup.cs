namespace FrameRateAnalyzer.Domain;

public class FrameRateCaptureGroup : IFrameRateBenchmarkResult
{
    public FrameRateCaptureGroup(IList<FrameRateCapture> captures)
    {
        ArgumentNullException.ThrowIfNull(captures, nameof(captures));

        if (!captures.Any() ||
            captures.DistinctBy(c => c.Cpu).Count() > 1 ||
            captures.DistinctBy(c => c.Gpu).Count() > 1 ||
            captures.DistinctBy(c => c.Memory).Count() > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(captures));
        }

        FrameRateCapture firstCapture = captures.First();

        Cpu = firstCapture.Cpu;
        Gpu = firstCapture.Gpu;
        Memory = firstCapture.Memory;
        Captures = captures;

        IList<FrameRateStats> captureStats = captures.Select(c => c.Stats).ToList();

        double averageGeoMean = Statistics.GeometricMean(captureStats.Select(s => s.Average));
        double tenPercentLowAverageGeoMean = Statistics.GeometricMean(captureStats.Select(s => s.TenPercentLowAverage));
        double onePercentLowAverageGeoMean = Statistics.GeometricMean(captureStats.Select(s => s.OnePercentLowAverage));
        double zeroPointOnePercentLowAverageGeoMean = Statistics.GeometricMean(captureStats.Select(s => s.ZeroPointOnePercentLowAverage));

        Stats = new FrameRateStats(averageGeoMean, tenPercentLowAverageGeoMean, onePercentLowAverageGeoMean,
            zeroPointOnePercentLowAverageGeoMean);
    }

    /// <summary>
    /// FPS agregado de cada teste deste hardware dividido pelo da referência no mesmo teste, por <see cref="FrameRateCapture.GameContext"/>.
    /// Fica NaN quando a referência não tem o teste ou quando algum dos dois não tem a métrica (por exemplo, 0,1% low
    /// de runs curtas). Sem NaN, a média geométrica destes valores é igual à razão entre os FPS agregados dos grupos.
    /// </summary>
    public IReadOnlyDictionary<string, double> RelativeAggregatedFrameRateByGame(FrameRateCaptureGroup reference,
        AggregatedFrameRateWeights weights)
    {
        ArgumentNullException.ThrowIfNull(reference, nameof(reference));
        ArgumentNullException.ThrowIfNull(weights, nameof(weights));

        Dictionary<string, FrameRateCapture> referenceCaptures = reference.Captures
            .DistinctBy(c => c.GameContext)
            .ToDictionary(c => c.GameContext);

        return Captures
            .DistinctBy(c => c.GameContext)
            .ToDictionary(
                c => c.GameContext,
                c => referenceCaptures.TryGetValue(c.GameContext, out FrameRateCapture? referenceCapture)
                    ? c.Stats.AggregatedFrameRate(weights) / referenceCapture.Stats.AggregatedFrameRate(weights)
                    : double.NaN);
    }

    public string Cpu { get; }

    public string Gpu { get; }

    public string Memory { get; }

    public IList<FrameRateCapture> Captures { get; }

    public FrameRateStats Stats { get; }

    public override string ToString()
    {
        return $"{Cpu} - {Gpu} - {Memory}";
    }
}