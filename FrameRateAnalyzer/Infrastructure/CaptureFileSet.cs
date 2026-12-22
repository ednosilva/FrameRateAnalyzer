using FrameRateAnalyzer.Domain;
using System.Globalization;

namespace FrameRateAnalyzer.Infrastructure;

public enum CaptureFileMessageSeverity
{
    Warning,
    Error
}

/// <summary>
/// Aviso gerado ao carregar arquivos, para a interface mostrar. O texto é em inglês, como a interface; os nomes dos
/// arquivos vão nele.
/// </summary>
public sealed record CaptureFileMessage(CaptureFileMessageSeverity Severity, string Text);

/// <summary>
/// Arquivos do CapFrameX carregados e as capturas montadas a partir deles. Cuida de arquivos e runs repetidos,
/// de remover capturas e de achar os arquivos de onde cada captura veio.
/// </summary>
public class CaptureFileSet
{
    private readonly FrameRateCaptureReader reader = new();

    private List<CapFrameXData> files = [];

    /// <summary>
    /// Hash de cada run → arquivo que a trouxe primeiro, o único em que ela conta.
    /// </summary>
    private Dictionary<string, CapFrameXData> runOwners = [];

    public IReadOnlyList<CapFrameXData> Files => files;

    public IReadOnlyList<FrameRateCapture> Captures { get; private set; } = [];

    /// <summary>
    /// Adiciona arquivos já lidos. Ignora arquivos com o nome de um já carregado e arquivos cujas runs já foram
    /// todas carregadas (o mesmo arquivo com outro nome); as runs repetidas de um arquivo com runs novas ficam de
    /// fora da média. Avisa também sobre capturas que receberam runs agora e ficaram inconsistentes.
    /// </summary>
    public IList<CaptureFileMessage> Add(IEnumerable<CapFrameXData> newFiles)
    {
        ArgumentNullException.ThrowIfNull(newFiles, nameof(newFiles));

        var messages = new List<CaptureFileMessage>();
        var accepted = new List<CapFrameXData>();
        Dictionary<string, string> loadedRunFiles = runOwners.ToDictionary(o => o.Key, o => o.Value.FileName);

        foreach (CapFrameXData file in newFiles)
        {
            if (files.Concat(accepted).Any(f => f.FileName == file.FileName))
            {
                messages.Add(new(CaptureFileMessageSeverity.Warning, $"{file.FileName} is already loaded."));
                continue;
            }

            IList<string> runHashes = FrameRateCaptureReader.GetRunHashes(file).ToList();
            IList<string> repeatedHashes = runHashes.Where(loadedRunFiles.ContainsKey).ToList();
            string repeatedFrom = string.Join(", ", repeatedHashes.Select(h => loadedRunFiles[h]).Distinct());

            if (repeatedHashes.Count == runHashes.Count)
            {
                messages.Add(new(CaptureFileMessageSeverity.Warning,
                    $"{file.FileName} was skipped: all its runs were already loaded from {repeatedFrom}."));
                continue;
            }

            if (repeatedHashes.Any())
            {
                messages.Add(new(CaptureFileMessageSeverity.Warning,
                    $"{file.FileName}: {repeatedHashes.Count} of {runHashes.Count} runs were already loaded from " +
                    $"{repeatedFrom} and are ignored."));
            }

            foreach (string hash in runHashes)
                loadedRunFiles.TryAdd(hash, file.FileName);

            accepted.Add(file);
        }

        if (!accepted.Any())
            return messages;

        List<CapFrameXData> previousFiles = files;

        try
        {
            Rebuild([.. files, .. accepted]);
        }
        catch (Exception ex)
        {
            // Só guarda os arquivos novos se o processamento der certo; senão um arquivo problemático
            // ficaria na lista e quebraria todos os carregamentos seguintes.
            Rebuild(previousFiles);
            messages.Add(new(CaptureFileMessageSeverity.Error,
                $"Could not process the selected files: {ex.Message}"));
            return messages;
        }

        ISet<string> newRunHashes = accepted.SelectMany(FrameRateCaptureReader.GetRunHashes).ToHashSet();

        foreach (FrameRateCapture capture in Captures.Where(c => c.HasInconsistentRuns && c.Runs.Any(r => newRunHashes.Contains(r.Hash))))
        {
            messages.Add(new(CaptureFileMessageSeverity.Warning,
                string.Create(CultureInfo.InvariantCulture,
                    $"{capture.GameContext} on {capture.Cpu}, {capture.Gpu}, {capture.Memory}: the runs differ by {capture.RunsAverageSpread * 100:0}% in average FPS. Check that they all use the same resolution and settings.")));
        }

        return messages;
    }

    /// <summary>
    /// Arquivos cujas runs formam a captura, na ordem em que foram carregados.
    /// </summary>
    public IList<CapFrameXData> GetFiles(FrameRateCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture, nameof(capture));

        ISet<CapFrameXData> owners = capture.Runs
            .Select(r => runOwners.GetValueOrDefault(r.Hash))
            .OfType<CapFrameXData>()
            .ToHashSet();

        return files.Where(owners.Contains).ToList();
    }

    /// <summary>
    /// Remove os arquivos da captura e remonta as demais. Devolve os arquivos removidos.
    /// </summary>
    public IList<CapFrameXData> Remove(FrameRateCapture capture)
    {
        IList<CapFrameXData> removed = GetFiles(capture);

        Rebuild(files.Except(removed).ToList());

        return removed;
    }

    public void Clear() => Rebuild([]);

    private void Rebuild(List<CapFrameXData> newFiles)
    {
        List<FrameRateCapture> captures = reader.GetFrameRateCaptures(newFiles);

        // Mesma regra de GetFrameRateCaptures: a run conta no primeiro arquivo da lista que a tem.
        var owners = new Dictionary<string, CapFrameXData>();

        foreach (CapFrameXData file in newFiles)
            foreach (string hash in FrameRateCaptureReader.GetRunHashes(file))
                owners.TryAdd(hash, file);

        files = newFiles;
        runOwners = owners;
        Captures = captures;
    }
}
