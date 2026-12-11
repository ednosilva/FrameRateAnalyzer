using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

/// <summary>
/// Monta runs e capturas com valores conhecidos, para que os resultados esperados possam ser calculados à mão.
/// </summary>
internal static class TestData
{
    /// <summary>
    /// Frametimes constantes, que resultam no FPS informado em todas as métricas.
    /// </summary>
    public static List<double> ConstantFrameTimes(double fps, int frameCount = 1000) =>
        Enumerable.Repeat(1000.0 / fps, frameCount).ToList();

    public static FrameCaptureRun Run(double fps, int frameCount = 1000, string? hash = null) =>
        new(hash ?? Guid.NewGuid().ToString(), ConstantFrameTimes(fps, frameCount));

    public static FrameRateCapture Capture(string gpu, string game, double fps, string details = "Ultra 1440p",
        string cpu = "Ryzen 7 7800X3D", string memory = "32GB", string resolution = "") =>
        new(cpu, gpu, memory, game, details, resolution, [Run(fps)], new DateTime(2026, 1, 1));

    public static FrameRateCapture Capture(FrameRateStats stats, string gpu = "RTX 4070", string game = "Game") =>
        new StatsCapture(gpu, game, stats);

    /// <summary>
    /// Captura com estatísticas definidas diretamente, para testar agregações sem depender de frametimes.
    /// </summary>
    private sealed class StatsCapture : FrameRateCapture
    {
        public StatsCapture(string gpu, string game, FrameRateStats stats)
            : base("Ryzen 7 7800X3D", gpu, "32GB", game, "Ultra 1440p", string.Empty, [Run(60)], new DateTime(2026, 1, 1))
        {
            Stats = stats;
        }
    }
}
