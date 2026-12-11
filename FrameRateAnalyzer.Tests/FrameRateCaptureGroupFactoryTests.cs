using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Tests;

public class FrameRateCaptureGroupFactoryTests
{
    /// <summary>
    /// Cyberpunk testado nas duas GPUs; Half-Life 2 só na RTX 4070.
    /// </summary>
    private static List<FrameRateCapture> CapturesWithOneUncommonTest() =>
    [
        TestData.Capture("RTX 4070", "Cyberpunk 2077", 60),
        TestData.Capture("RX 7800 XT", "Cyberpunk 2077", 75),
        TestData.Capture("RTX 4070", "Half-Life 2", 300)
    ];

    [Fact]
    public void Create_GroupsByHardware()
    {
        IList<FrameRateCaptureGroup> groups = FrameRateCaptureGroupFactory.Create(CapturesWithOneUncommonTest());

        Assert.Equal(["RTX 4070", "RX 7800 XT"], groups.Select(g => g.Gpu).Order());
    }

    [Fact]
    public void Create_KeepsOnlyTestsMadeOnAllHardware()
    {
        IList<FrameRateCaptureGroup> groups = FrameRateCaptureGroupFactory.Create(CapturesWithOneUncommonTest());

        Assert.All(groups, g => Assert.Equal(["Cyberpunk 2077 Ultra 1440p"], g.Captures.Select(c => c.GameContext)));
        // Se o Half-Life 2 entrasse, a média da RTX 4070 seria √(60 · 300), e não 60.
        Assert.Equal(60.0, groups.Single(g => g.Gpu == "RTX 4070").Stats.Average, 9);
    }

    [Fact]
    public void Create_WithShortCapture_StillComparesAverageAndOnePercentLow()
    {
        List<FrameRateCapture> captures =
        [
            new("Ryzen 7 7800X3D", "RTX 4070", "32GB", "Cyberpunk 2077", "Ultra 1440p", "",
                [TestData.Run(60, frameCount: 400)], new DateTime(2026, 1, 1)),
            TestData.Capture("RX 7800 XT", "Cyberpunk 2077", 75)
        ];

        IList<FrameRateCaptureGroup> groups = FrameRateCaptureGroupFactory.Create(captures);
        FrameRateCaptureGroup shortGroup = groups.Single(g => g.Gpu == "RTX 4070");

        Assert.True(double.IsNaN(shortGroup.Stats.AggregatedFrameRate(AggregatedFrameRateWeights.AllStats)));
        Assert.Equal(60.0, shortGroup.Stats.AggregatedFrameRate(AggregatedFrameRateWeights.AverageAndOnePercentLow), 9);
    }

    [Fact]
    public void Create_TreatsDifferentSettingsAsDifferentTests()
    {
        List<FrameRateCapture> captures =
        [
            TestData.Capture("RTX 4070", "Elden Ring", 60, details: "Ultra 1440p"),
            TestData.Capture("RX 7800 XT", "Elden Ring", 70, details: "Ultra 4K")
        ];

        Assert.Throws<InvalidOperationException>(() => FrameRateCaptureGroupFactory.Create(captures));
    }

    [Fact]
    public void Create_WithoutAnyCommonTest_Throws()
    {
        List<FrameRateCapture> captures =
        [
            TestData.Capture("RTX 4070", "Cyberpunk 2077", 60),
            TestData.Capture("RX 7800 XT", "Elden Ring", 75)
        ];

        var ex = Assert.Throws<InvalidOperationException>(() => FrameRateCaptureGroupFactory.Create(captures));
        Assert.Contains("Nenhum jogo", ex.Message);
    }

    [Fact]
    public void CommonAndExcludedGameContexts_SplitTheTests()
    {
        List<FrameRateCapture> captures = CapturesWithOneUncommonTest();

        Assert.Equal(["Cyberpunk 2077 Ultra 1440p"], FrameRateCaptureGroupFactory.CommonGameContexts(captures));
        Assert.Equal(["Half-Life 2 Ultra 1440p"], FrameRateCaptureGroupFactory.ExcludedGameContexts(captures));
    }

    [Fact]
    public void ExcludedGameContexts_IsEmpty_WhenEveryTestIsCommon()
    {
        List<FrameRateCapture> captures =
        [
            TestData.Capture("RTX 4070", "Cyberpunk 2077", 60),
            TestData.Capture("RX 7800 XT", "Cyberpunk 2077", 75)
        ];

        Assert.Empty(FrameRateCaptureGroupFactory.ExcludedGameContexts(captures));
    }

    [Fact]
    public void BenchmarkedPartsSelector_ShowsOnlyThePartsThatVary()
    {
        List<FrameRateCapture> onlyGpuVaries =
        [
            TestData.Capture("RTX 4070", "A", 60),
            TestData.Capture("RX 7800 XT", "A", 60)
        ];
        List<FrameRateCapture> cpuAndMemoryVary =
        [
            TestData.Capture("RTX 4070", "A", 60, cpu: "Ryzen 5 7600", memory: "32GB DDR5-6000"),
            TestData.Capture("RTX 4070", "A", 60, cpu: "Ryzen 7 7800X3D", memory: "32GB DDR5-6400")
        ];

        FrameRateCapture sample = cpuAndMemoryVary[0];

        Assert.Equal(["RTX 4070"], FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(onlyGpuVaries)(onlyGpuVaries[0]));
        Assert.Equal(["Ryzen 5 7600", "32GB DDR5-6000"], FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(cpuAndMemoryVary)(sample));
    }

    [Fact]
    public void BenchmarkedPartsSelector_ShowsAllParts_WhenNothingVaries()
    {
        List<FrameRateCapture> captures = [TestData.Capture("RTX 4070", "A", 60), TestData.Capture("RTX 4070", "B", 60)];

        Assert.Equal(["Ryzen 7 7800X3D", "RTX 4070", "32GB"],
            FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(captures)(captures[0]));
    }
}
