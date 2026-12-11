using System.Globalization;
using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Infrastructure;

/// <summary>
/// Tabela de capturas (uma linha por captura) para exportar em CSV.
/// </summary>
public static class CaptureCsvExporter
{
    public static IReadOnlyList<string> Header { get; } =
    [
        "Game", "Capture Details", "Resolution", "CPU", "GPU", "Memory", "Runs", "Runs Spread %",
        "Avg FPS", "10% Low FPS", "1% Low FPS", "0.1% Low FPS", "1% Low Frames", "0.1% Low Frames", "Date"
    ];

    /// <summary>
    /// Cabeçalho mais uma linha por captura, com os números na cultura informada. FPS NaN (0,1% low de runs
    /// curtas) fica vazio.
    /// </summary>
    public static IList<IReadOnlyList<string>> CreateRows(IEnumerable<FrameRateCapture> captures, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(captures, nameof(captures));
        ArgumentNullException.ThrowIfNull(culture, nameof(culture));

        var rows = new List<IReadOnlyList<string>> { Header };

        foreach (FrameRateCapture capture in captures)
        {
            rows.Add(
            [
                capture.GameName,
                capture.CaptureDetails,
                capture.Resolution,
                capture.Cpu,
                capture.Gpu,
                capture.Memory,
                capture.Runs.Count.ToString(culture),
                (capture.RunsAverageSpread * 100).ToString("F1", culture),
                Fps(capture.Stats.Average, culture),
                Fps(capture.Stats.TenPercentLowAverage, culture),
                Fps(capture.Stats.OnePercentLowAverage, culture),
                Fps(capture.Stats.ZeroPointOnePercentLowAverage, culture),
                capture.OnePercentLowFrameCount.ToString(culture),
                capture.ZeroPointOnePercentLowFrameCount.ToString(culture),
                capture.CreationDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            ]);
        }

        return rows;
    }

    private static string Fps(double value, CultureInfo culture) =>
        double.IsFinite(value) ? value.ToString("F1", culture) : string.Empty;
}
