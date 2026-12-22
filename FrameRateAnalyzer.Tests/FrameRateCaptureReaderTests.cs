using System.Text;
using System.Text.Json;
using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Tests;

public class FrameRateCaptureReaderTests
{
    private readonly FrameRateCaptureReader reader = new();

    private static object Info(string gpu = "NVIDIA GeForce RTX 4070", string processor = "AMD Ryzen 7 7800X3D",
        string game = "Cyberpunk 2077", string comment = "Ultra 1440p", DateTime? created = null) => new
    {
        GameName = game,
        Comment = comment,
        Processor = processor,
        GPU = gpu,
        SystemRam = "32GB",
        CreationDate = created ?? new DateTime(2026, 1, 1)
    };

    private static object Run(string hash, double fps, int frames = 1000) => new
    {
        Hash = hash,
        CaptureData = new { MsBetweenPresents = TestData.ConstantFrameTimes(fps, frames) }
    };

    private static Stream Json(object value) => Json(JsonSerializer.Serialize(value));

    private static Stream Json(string json) => new MemoryStream(Encoding.UTF8.GetBytes(json));

    private Task<CapFrameXData> Read(object info, params object[] runs) =>
        reader.ReadFile(Json(new { Info = info, Runs = runs }), $"{Guid.NewGuid()}.json");

    [Fact]
    public async Task ReadFile_ParsesCapFrameXJson_AndKeepsFileName()
    {
        CapFrameXData data = await reader.ReadFile(Json(new { Info = Info(), Runs = new[] { Run("r1", 60) } }), "cp.json");

        Assert.Equal("cp.json", data.FileName);
        Assert.Equal("Cyberpunk 2077", data.Info!.GameName);
        Assert.Equal(1000, data.Runs!.Single()!.CaptureData!.MsBetweenPresents!.Count);
    }

    [Fact]
    public async Task ReadFile_IsCaseInsensitive()
    {
        string json = """{ "info": { "gameName": "Elden Ring", "gpu": "RTX 4070" }, "runs": [ { "hash": "r1", "captureData": { "msBetweenPresents": [16.6, 16.7] } } ] }""";

        CapFrameXData data = await reader.ReadFile(Json(json), "er.json");

        Assert.Equal("Elden Ring", data.Info!.GameName);
    }

    [Fact]
    public async Task ReadFile_WithBrokenJson_ThrowsWithFileName()
    {
        var ex = await Assert.ThrowsAsync<CaptureFileException>(() => reader.ReadFile(Json("{ not json"), "broken.json"));

        Assert.Equal(CaptureFileError.InvalidJson, ex.Error);
        Assert.Equal("broken.json", ex.FileName);
        Assert.Contains("broken.json", ex.Message);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{ "Runs": [] }""")]
    public async Task ReadFile_WithoutInfo_SaysItIsNotACapFrameXCapture(string json)
    {
        var ex = await Assert.ThrowsAsync<CaptureFileException>(() => reader.ReadFile(Json(json), "other.json"));

        Assert.Equal(CaptureFileError.NotCapFrameX, ex.Error);
        Assert.Contains("não parece ser uma captura do CapFrameX", ex.Message);
    }

    [Fact]
    public async Task ReadFile_WithoutValidRuns_Throws()
    {
        object[] invalidRuns =
        [
            new { Hash = "", CaptureData = new { MsBetweenPresents = new[] { 16.6 } } },
            new { Hash = "r2", CaptureData = new { MsBetweenPresents = Array.Empty<double>() } },
            new { Hash = "r3" }
        ];

        var ex = await Assert.ThrowsAsync<CaptureFileException>(() => Read(Info(), invalidRuns));

        Assert.Equal(CaptureFileError.NoValidRuns, ex.Error);
        Assert.Contains("nenhuma run com frametimes", ex.Message);
    }

    [Fact]
    public async Task GetFrameRateCaptures_MergesRunsOfFilesWithSameTestAndHardware()
    {
        CapFrameXData first = await Read(Info(created: new DateTime(2026, 1, 1)), Run("r1", 60));
        CapFrameXData second = await Read(Info(created: new DateTime(2026, 2, 1)), Run("r2", 70));

        FrameRateCapture capture = reader.GetFrameRateCaptures([first, second]).Single();

        Assert.Equal(2, capture.Runs.Count);
        Assert.Equal(65.0, capture.Stats.Average, 9);
        Assert.Equal(new DateTime(2026, 2, 1), capture.CreationDate);
    }

    [Fact]
    public async Task GetFrameRateCaptures_CountsRepeatedRunOnce()
    {
        // O mesmo arquivo carregado com outro nome: a run r1 não pode pesar em dobro.
        CapFrameXData original = await Read(Info(), Run("r1", 60), Run("r2", 90));
        CapFrameXData copy = await Read(Info(), Run("r1", 60));

        FrameRateCapture capture = reader.GetFrameRateCaptures([original, copy]).Single();

        Assert.Equal(["r1", "r2"], capture.Runs.Select(r => r.Hash));
        Assert.Equal(75.0, capture.Stats.Average, 9);
    }

    [Fact]
    public async Task GetRunHashes_ListsValidRunsOnce()
    {
        CapFrameXData data = await Read(Info(), Run("r1", 60), Run("r1", 60), Run("r2", 60),
            new { Hash = "r3", CaptureData = new { MsBetweenPresents = Array.Empty<double>() } });

        Assert.Equal(["r1", "r2"], FrameRateCaptureReader.GetRunHashes(data));
    }

    [Fact]
    public async Task GetFrameRateCaptures_SeparatesDifferentSettingsAndHardware()
    {
        IList<CapFrameXData> data =
        [
            await Read(Info(comment: "Ultra 1440p"), Run("r1", 60)),
            await Read(Info(comment: "Ultra 4K"), Run("r2", 40)),
            await Read(Info(gpu: "AMD Radeon RX 7800 XT"), Run("r3", 70))
        ];

        Assert.Equal(3, reader.GetFrameRateCaptures(data).Count);
    }

    [Fact]
    public async Task GetFrameRateCaptures_SkipsInvalidRuns()
    {
        CapFrameXData data = await Read(Info(), Run("r1", 60), new { Hash = "r2", CaptureData = new { MsBetweenPresents = Array.Empty<double>() } });

        Assert.Single(reader.GetFrameRateCaptures([data]).Single().Runs);
    }

    [Fact]
    public async Task GetFrameRateCaptures_WithShortRun_KeepsZeroPointOnePercentLowAsNaN()
    {
        // Regressão: NaN era recusado como "negativo" e uma captura curta quebrava o carregamento inteiro.
        CapFrameXData data = await Read(Info(), Run("r1", 60, frames: 400));

        FrameRateCapture capture = reader.GetFrameRateCaptures([data]).Single();

        Assert.True(double.IsNaN(capture.Stats.ZeroPointOnePercentLowAverage));
        Assert.Equal(60.0, capture.Stats.Average, 9);
    }

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4070", "RTX 4070")]
    [InlineData("AMD Radeon RX 7800 XT", "RX 7800 XT")]
    public async Task GetFrameRateCaptures_RemovesBrandFromGpuName(string gpu, string expected)
    {
        CapFrameXData data = await Read(Info(gpu: gpu), Run("r1", 60));

        Assert.Equal(expected, reader.GetFrameRateCaptures([data]).Single().Gpu);
    }

    [Theory]
    [InlineData("AMD Ryzen 7 7800X3D", "Ryzen 7 7800X3D")]
    [InlineData("Intel Core i9-14900K", "Core i9-14900K")]
    public async Task GetFrameRateCaptures_RemovesBrandFromCpuName(string processor, string expected)
    {
        CapFrameXData data = await Read(Info(processor: processor), Run("r1", 60));

        Assert.Equal(expected, reader.GetFrameRateCaptures([data]).Single().Cpu);
    }

    [Fact]
    public async Task GetFrameRateCaptures_OrdersByTestThenFastestFirst()
    {
        IList<CapFrameXData> data =
        [
            await Read(Info(game: "Elden Ring", gpu: "RTX 4070"), Run("r1", 60)),
            await Read(Info(game: "Cyberpunk 2077", gpu: "RTX 4070"), Run("r2", 50)),
            await Read(Info(game: "Cyberpunk 2077", gpu: "AMD Radeon RX 7800 XT"), Run("r3", 80))
        ];

        List<FrameRateCapture> captures = reader.GetFrameRateCaptures(data);

        Assert.Equal(["Cyberpunk 2077/RX 7800 XT", "Cyberpunk 2077/RTX 4070", "Elden Ring/RTX 4070"],
            captures.Select(c => $"{c.GameName}/{c.Gpu}"));
    }
}
