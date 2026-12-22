using System.Text;
using System.Text.Json;
using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Tests;

public class CaptureFileSetTests
{
    private readonly CaptureFileSet set = new();

    /// <summary>
    /// Arquivo lido pelo leitor de verdade, com uma run de FPS constante para cada hash.
    /// </summary>
    private static CapFrameXData File(string name, string gpu = "NVIDIA GeForce RTX 4070", string game = "Cyberpunk 2077",
        string comment = "Ultra 1440p", params (string Hash, double Fps)[] runs)
    {
        string json = JsonSerializer.Serialize(new
        {
            Info = new { GameName = game, Comment = comment, Processor = "AMD Ryzen 7 7800X3D", GPU = gpu, SystemRam = "32GB", Motherboard = $"Board {name}" },
            Runs = runs.Select(r => new { r.Hash, CaptureData = new { MsBetweenPresents = TestData.ConstantFrameTimes(r.Fps) } })
        });

        return new FrameRateCaptureReader().ReadFile(new MemoryStream(Encoding.UTF8.GetBytes(json)), name).GetAwaiter().GetResult();
    }

    [Fact]
    public void Add_BuildsCaptures_WithoutMessages()
    {
        IList<CaptureFileMessage> messages = set.Add([File("a.json", runs: ("r1", 60)), File("b.json", runs: ("r2", 62))]);

        Assert.Empty(messages);
        Assert.Equal(2, set.Files.Count);
        Assert.Equal(61.0, set.Captures.Single().Stats.Average, 9);
    }

    [Fact]
    public void Add_IgnoresFileNameAlreadyLoaded()
    {
        set.Add([File("a.json", runs: ("r1", 60))]);

        IList<CaptureFileMessage> messages = set.Add([File("a.json", runs: ("r2", 70))]);

        Assert.Single(set.Files);
        Assert.Equal("a.json is already loaded.", Assert.Single(messages).Text);
    }

    [Fact]
    public void Add_IgnoresRenamedCopy()
    {
        set.Add([File("original.json", runs: [("r1", 60), ("r2", 90)])]);

        IList<CaptureFileMessage> messages = set.Add([File("copia.json", runs: [("r1", 60), ("r2", 90)])]);

        Assert.Single(set.Files);
        Assert.Equal("copia.json was skipped: all its runs were already loaded from original.json.",
            Assert.Single(messages).Text);
    }

    [Fact]
    public void Add_IgnoresRepeatedRunsOfPartialCopy()
    {
        set.Add([File("original.json", runs: [("r1", 100), ("r2", 50)])]);

        IList<CaptureFileMessage> messages = set.Add([File("parcial.json", runs: [("r2", 50), ("r3", 80)])]);

        Assert.Contains(messages, m => m.Text == "parcial.json: 1 of 2 runs were already loaded from original.json and are ignored.");
        Assert.Equal(["r1", "r2", "r3"], set.Captures.Single().Runs.Select(r => r.Hash));
    }

    [Fact]
    public void RepeatedRun_InFileWithOtherComment_CountsOnlyOnce()
    {
        // O mesmo arquivo salvo de novo com outro comentário, mais uma run nova.
        set.Add([File("ultra.json", comment: "Ultra", runs: ("r1", 60))]);
        set.Add([File("high.json", comment: "High", runs: [("r1", 60), ("r2", 80)])]);

        Assert.Equal(["r1"], set.Captures.Single(c => c.CaptureDetails == "Ultra").Runs.Select(r => r.Hash));
        Assert.Equal(["r2"], set.Captures.Single(c => c.CaptureDetails == "High").Runs.Select(r => r.Hash));
    }

    [Fact]
    public void Add_WarnsAboutInconsistentRuns()
    {
        IList<CaptureFileMessage> messages = set.Add([File("a.json", runs: [("r1", 60), ("r2", 90)])]);

        Assert.Contains("the runs differ by 50% in average FPS", Assert.Single(messages).Text);
    }

    [Fact]
    public void GetFiles_ReturnsTheFilesOfTheCapture()
    {
        set.Add([
            File("a.json", runs: ("r1", 60)),
            File("b.json", runs: ("r2", 62)),
            File("other.json", gpu: "AMD Radeon RX 7800 XT", runs: ("r3", 70))
        ]);

        FrameRateCapture rtx = set.Captures.Single(c => c.Gpu == "RTX 4070");

        Assert.Equal(["a.json", "b.json"], set.GetFiles(rtx).Select(f => f.FileName));
        Assert.Equal("Board a.json", set.GetFiles(rtx)[0].Info!.Motherboard);
    }

    [Fact]
    public void Remove_DropsTheCaptureFiles_AndKeepsTheOthers()
    {
        set.Add([
            File("a.json", runs: ("r1", 60)),
            File("other.json", gpu: "AMD Radeon RX 7800 XT", runs: ("r3", 70))
        ]);

        IList<CapFrameXData> removed = set.Remove(set.Captures.Single(c => c.Gpu == "RTX 4070"));

        Assert.Equal(["a.json"], removed.Select(f => f.FileName));
        Assert.Equal(["other.json"], set.Files.Select(f => f.FileName));
        Assert.Equal("RX 7800 XT", set.Captures.Single().Gpu);
    }

    [Fact]
    public void Remove_LetsTheSameFileBeLoadedAgain()
    {
        set.Add([File("a.json", runs: ("r1", 60))]);
        set.Remove(set.Captures.Single());

        Assert.Empty(set.Add([File("a.json", runs: ("r1", 60))]));
        Assert.Single(set.Captures);
    }

    [Fact]
    public void Remove_PromotesRunThatWasRepeatedInAnotherFile()
    {
        set.Add([File("ultra.json", comment: "Ultra", runs: ("r1", 60))]);
        set.Add([File("high.json", comment: "High", runs: [("r1", 60), ("r2", 80)])]);

        set.Remove(set.Captures.Single(c => c.CaptureDetails == "Ultra"));

        // Sem o arquivo original, a run r1 passa a contar no arquivo que também a tinha.
        Assert.Equal(["r1", "r2"], set.Captures.Single().Runs.Select(r => r.Hash));
    }

    [Fact]
    public void Clear_RemovesEverything()
    {
        set.Add([File("a.json", runs: ("r1", 60))]);

        set.Clear();

        Assert.Empty(set.Files);
        Assert.Empty(set.Captures);
    }
}
