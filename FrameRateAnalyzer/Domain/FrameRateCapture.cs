namespace FrameRateAnalyzer.Domain;

public class FrameRateCapture : IFrameRateBenchmarkResult
{
    /// <summary>
    /// Diferença máxima aceita entre o FPS médio da melhor e o da pior run de uma mesma captura.
    /// Acima disso, as runs provavelmente não são da mesma configuração (por exemplo, um comentário
    /// de resolução errado juntou capturas de 1080p e 1440p).
    /// </summary>
    public const double MaxRunsAverageSpread = 0.10;

    public FrameRateCapture(string cpu, string gpu, string memory, string gameName, string captureDetails,
        string resolution, IList<FrameCaptureRun> runs, DateTime captureDate)
    {
        ArgumentNullException.ThrowIfNull(runs, nameof(runs));

        if (!runs.Any())
            throw new ArgumentOutOfRangeException(nameof(runs));

        Cpu = cpu;
        Gpu = gpu;
        Memory = memory;
        GameName = gameName;
        CaptureDetails = captureDetails;
        Resolution = resolution ?? string.Empty;
        CreationDate = captureDate;
        Runs = runs;

        IList<FrameRateStats> runStats = runs.Select(r => r.Stats).ToList();

        Stats = new FrameRateStats(
            runStats.Average(s => s.Average),
            runStats.Average(s => s.TenPercentLowAverage),
            runStats.Average(s => s.OnePercentLowAverage),
            runStats.Average(s => s.ZeroPointOnePercentLowAverage));

        RunsAverageSpread = runStats.Max(s => s.Average) / runStats.Min(s => s.Average) - 1;
    }

    public string Cpu { get; protected set; }

    public string Gpu { get; protected set; }

    public string Memory { get; protected set; }

    public FrameRateStats Stats { get; protected set; }

    public string GameName { get; }

    public string CaptureDetails { get; }

    /// <summary>
    /// Resolução informada pelo CapFrameX (ResolutionInfo). Costuma vir vazia; nesse caso a resolução
    /// só aparece se estiver no comentário da captura.
    /// </summary>
    public string Resolution { get; }

    /// <summary>
    /// Identifica o teste (jogo, configurações gráficas e resolução), independentemente do hardware.
    /// </summary>
    public string GameContext => string.IsNullOrWhiteSpace(Resolution)
        ? $"{GameName} {CaptureDetails}"
        : $"{GameName} {CaptureDetails} ({Resolution})";

    public DateTime CreationDate { get; }

    public IList<FrameCaptureRun> Runs { get; }

    /// <summary>
    /// Quanto o FPS médio da melhor run supera o da pior (0,05 = 5%).
    /// </summary>
    public double RunsAverageSpread { get; }

    public bool HasInconsistentRuns => RunsAverageSpread > MaxRunsAverageSpread;

    /// <summary>
    /// Frames do 1% low na run mais curta.
    /// </summary>
    public int OnePercentLowFrameCount => Runs.Min(r => r.OnePercentLowFrameCount);

    /// <summary>
    /// Frames do 0,1% low na run mais curta.
    /// </summary>
    public int ZeroPointOnePercentLowFrameCount => Runs.Min(r => r.ZeroPointOnePercentLowFrameCount);

    /// <summary>
    /// Alguma run tem menos de <see cref="FrameCaptureRun.MinReliableLowFrameCount"/> frames no 1% low.
    /// </summary>
    public bool HasUnreliableOnePercentLow => OnePercentLowFrameCount < FrameCaptureRun.MinReliableLowFrameCount;

    /// <summary>
    /// Alguma run tem menos de <see cref="FrameCaptureRun.MinReliableLowFrameCount"/> frames no 0,1% low
    /// (menos de 9500 frames), inclusive as que nem têm 0,1% low.
    /// </summary>
    public bool HasUnreliableZeroPointOnePercentLow =>
        ZeroPointOnePercentLowFrameCount < FrameCaptureRun.MinReliableLowFrameCount;

    public override bool Equals(object? obj)
    {
        return obj is FrameRateCapture other && new
        {
            Cpu,
            Gpu,
            Memory,
            GameName,
            CaptureDetails,
            Resolution,
            CreationDate
        }
        .Equals(new
        {
            other.Cpu,
            other.Gpu,
            other.Memory,
            other.GameName,
            other.CaptureDetails,
            other.Resolution,
            other.CreationDate
        });
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Cpu, Gpu, Memory, GameName, CaptureDetails, Resolution, CreationDate);
    }

    public override string ToString()
    {
        return $"{GameContext} - {Cpu} - {Gpu} - {Memory} - {CreationDate}";
    }
}