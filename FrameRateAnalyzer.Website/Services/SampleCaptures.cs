using FrameRateAnalyzer.Infrastructure;
using System.IO.Compression;

namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Capturas de exemplo, para quem ainda não tem as suas. São um zip só em <c>wwwroot/samples</c>, o mesmo que a tela
/// oferece para baixar; ele só é buscado quando a pessoa pede.
/// </summary>
public sealed class SampleCaptures(HttpClient http)
{
    public const string ZipUrl = "samples/capframex-samples.zip";

    public async Task<IReadOnlyList<CapFrameXData>> LoadAsync()
    {
        using var content = new MemoryStream(await http.GetByteArrayAsync(ZipUrl));
        using var zip = new ZipArchive(content, ZipArchiveMode.Read);

        var reader = new FrameRateCaptureReader();
        var files = new List<CapFrameXData>();

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            await using Stream stream = entry.Open();
            files.Add(await reader.ReadFile(stream, entry.Name));
        }

        return files;
    }
}
