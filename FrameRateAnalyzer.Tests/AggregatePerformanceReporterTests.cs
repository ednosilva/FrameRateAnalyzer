using System.Globalization;
using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Tests;

public class AggregatePerformanceReporterTests : IDisposable
{
    private readonly CultureInfo originalCulture = CultureInfo.CurrentCulture;

    // O relatório usa a cultura atual; fixá-la deixa os números previsíveis ("1.000", e não "1,000").
    public AggregatePerformanceReporterTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    public void Dispose() => CultureInfo.CurrentCulture = originalCulture;

    private static (IList<FrameRateCaptureGroup> Groups, FrameRateCaptureGroup Reference, Func<IFrameRateBenchmarkResult, IList<string>> Parts) Setup()
    {
        List<FrameRateCapture> captures =
        [
            TestData.Capture("RTX 4070", "Cyberpunk 2077", 60),
            TestData.Capture("RX 7800 XT", "Cyberpunk 2077", 75),
            TestData.Capture("RTX 4070", "Elden Ring", 90),
            TestData.Capture("RX 7800 XT", "Elden Ring", 120)
        ];

        IList<FrameRateCaptureGroup> groups = FrameRateCaptureGroupFactory.Create(captures);

        return (groups, groups.Single(g => g.Gpu == "RX 7800 XT"), FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(captures));
    }

    private static string[][] Report(IReadOnlyList<AggregatedFrameRateWeights> weights)
    {
        var (groups, reference, parts) = Setup();

        return new AggregatePerformanceReporter()
            .CreateRows(groups, reference, parts, weights)
            .Select(row => row.ToArray())
            .ToArray();
    }

    [Fact]
    public void ReportPerformance_IsCsvOfTheRows_WithoutTrailingDelimiter()
    {
        var (groups, reference, parts) = Setup();

        string csv = new AggregatePerformanceReporter().ReportPerformance(groups, reference, parts, AggregatedFrameRateWeights.All, ";");
        string[] lines = csv.Split("\r\n");

        Assert.Equal(4, lines.Length); // cabeçalho, duas linhas e o vazio depois da última quebra
        Assert.StartsWith("Model;Relative Performance (", lines[0]);
        Assert.False(lines[0].EndsWith(';'));
        Assert.Equal(Report(AggregatedFrameRateWeights.All)[1], lines[1].Split(';'));
    }

    [Fact]
    public void Report_HasHeaderPlusOneRowPerHardware_FastestFirst()
    {
        string[][] lines = Report(AggregatedFrameRateWeights.All);

        Assert.Equal(3, lines.Length);
        Assert.Equal("Model", lines[0][0]);
        Assert.Equal(["RX 7800 XT", "RTX 4070"], lines.Skip(1).Select(l => l[0]));
    }

    [Fact]
    public void Report_HasRelativeAndAbsoluteColumns_ForEachWeightSet()
    {
        string[] header = Report(AggregatedFrameRateWeights.All)[0];

        foreach (AggregatedFrameRateWeights weights in AggregatedFrameRateWeights.All)
        {
            Assert.Contains($"Relative Performance ({weights.Name})", header);
            Assert.Contains($"Aggregated Frame Rate ({weights.Name})", header);
        }
    }

    [Fact]
    public void Report_WithOneWeightSet_HasOnlyItsColumns()
    {
        string[] header = Report([AggregatedFrameRateWeights.AverageAndOnePercentLow])[0];

        Assert.DoesNotContain($"Aggregated Frame Rate ({AggregatedFrameRateWeights.AllStats.Name})", header);
        Assert.Contains($"Aggregated Frame Rate ({AggregatedFrameRateWeights.AverageAndOnePercentLow.Name})", header);
    }

    [Fact]
    public void Report_ValuesAreRelativeToReference()
    {
        string[][] lines = Report([AggregatedFrameRateWeights.AllStats]);
        int relative = Array.IndexOf(lines[0], $"Relative Performance ({AggregatedFrameRateWeights.AllStats.Name})");
        int absolute = Array.IndexOf(lines[0], $"Aggregated Frame Rate ({AggregatedFrameRateWeights.AllStats.Name})");

        // RX 7800 XT: √(75 · 120) = 94,87; RTX 4070: √(60 · 90) = 73,48; 73,48 / 94,87 = 0,775.
        Assert.Equal(["1.000", "94.9"], new[] { lines[1][relative], lines[1][absolute] });
        Assert.Equal(["0.775", "73.5"], new[] { lines[2][relative], lines[2][absolute] });
    }

    [Fact]
    public void Report_HasFourColumnsPerTest()
    {
        string[] header = Report(AggregatedFrameRateWeights.All)[0];

        foreach (string game in new[] { "Cyberpunk 2077", "Elden Ring" })
            Assert.Equal(4, header.Count(h => h.Contains(game)));
    }

    [Fact]
    public void Report_WithoutWeights_Throws()
    {
        var (groups, reference, parts) = Setup();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AggregatePerformanceReporter().ReportPerformance(groups, reference, parts, [], ";"));
    }
}
