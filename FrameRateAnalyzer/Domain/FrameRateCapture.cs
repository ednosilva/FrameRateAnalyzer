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

        SetRunStats(runs);
    }

    private void SetRunStats(IList<FrameCaptureRun> runs)
    {
        IList<FrameRateStats> runStats = runs.Select(r => r.Stats).ToList();

        double average = runStats.Average(s => s.Average);
        double tenPercentLowAverage = runStats.Average(s => s.TenPercentLowAverage);
        double onePercentLowAverage = runStats.Average(s => s.OnePercentLowAverage);
        double zeroPointOnePercentLowAverage = runStats.Average(s => s.ZeroPointOnePercentLowAverage);

        Stats = new FrameRateStats(average, tenPercentLowAverage, onePercentLowAverage,
            zeroPointOnePercentLowAverage);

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
    public double RunsAverageSpread { get; private set; }

    public bool HasInconsistentRuns => RunsAverageSpread > MaxRunsAverageSpread;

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