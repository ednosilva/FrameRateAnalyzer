namespace FrameRateAnalyzer.Domain;

public record FrameCaptureRun
{
    /// <summary>
    /// Menor quantidade de frames para um low ser confiável. Com menos, um único engasgo muda bastante o valor:
    /// o 0,1% low de uma run de 2000 frames é a média de só 2 frames.
    /// </summary>
    public const int MinReliableLowFrameCount = 10;

    public const double TenPercent = 0.1;

    public const double OnePercent = 0.01;

    public const double ZeroPointOnePercent = 0.001;

    public FrameCaptureRun(string hash, IList<double> frameTimes)
    {
        ArgumentOutOfRangeException.ThrowIfNullOrWhiteSpace(hash, nameof(hash));

        if (frameTimes == null || !frameTimes.Any())
            throw new ArgumentOutOfRangeException(nameof(frameTimes));

        Hash = hash;
        FrameTimes = frameTimes;
        Stats = CalculateStats(frameTimes);
    }

    public string Hash { get; }

    public IList<double> FrameTimes { get; }

    public FrameRateStats Stats { get; }

    /// <summary>
    /// Quantos frames entram no 1% low. Abaixo de <see cref="MinReliableLowFrameCount"/>, o valor é pouco confiável.
    /// </summary>
    public int OnePercentLowFrameCount => LowFrameCount(FrameTimes.Count, OnePercent);

    /// <summary>
    /// Quantos frames entram no 0,1% low. Zero quando a run tem menos de 500 frames (o 0,1% low fica NaN).
    /// </summary>
    public int ZeroPointOnePercentLowFrameCount => LowFrameCount(FrameTimes.Count, ZeroPointOnePercent);

    /// <summary>
    /// Quantos dos piores frames entram num low. Meio frame arredonda para cima: o padrão do Math.Round
    /// (MidpointRounding.ToEven) faria 500 frames terem 0 frames no 0,1% low (0,5 → 0), e 1500 frames terem 2
    /// (1,5 → 2), mas 2500 também 2 (2,5 → 2).
    /// </summary>
    public static int LowFrameCount(int frameCount, double fraction) =>
        (int)Math.Round(frameCount * fraction, MidpointRounding.AwayFromZero);

    private static FrameRateStats CalculateStats(IList<double> frameTimes)
    {
        var sortedFrameTimes = new List<double>(frameTimes);
        sortedFrameTimes.Sort((a, b) => b.CompareTo(a));

        return new FrameRateStats(
            GetFrameRateLowAverage(sortedFrameTimes, 1.0),
            GetFrameRateLowAverage(sortedFrameTimes, TenPercent),
            GetFrameRateLowAverage(sortedFrameTimes, OnePercent),
            GetFrameRateLowAverage(sortedFrameTimes, ZeroPointOnePercent));
    }

    private static double GetFrameRateLowAverage(List<double> sortedFrameTimes, double fraction)
    {
        int frameCount = LowFrameCount(sortedFrameTimes.Count, fraction);

        if (frameCount == 0)
            return double.NaN;

        double averageFrameTime = sortedFrameTimes.Take(frameCount).Average();

        return 1000.0 / averageFrameTime;
    }
}
