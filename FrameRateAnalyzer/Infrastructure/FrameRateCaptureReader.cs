using FrameRateAnalyzer.Domain;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FrameRateAnalyzer.Infrastructure
{
    public class FrameRateCaptureReader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Lê um arquivo JSON do CapFrameX. Lança <see cref="CaptureFileException"/> (um
        /// <see cref="InvalidOperationException"/>), com o nome do arquivo e o motivo, se ele não puder ser lido, se o
        /// JSON for inválido, não tiver <see cref="CapFrameXData.Info"/> ou não tiver nenhuma run válida.
        /// </summary>
        public async Task<CapFrameXData> ReadFile(Stream stream, string fileName)
        {
            CapFrameXData? data;

            try
            {
                if (stream.CanSeek)
                    stream.Position = 0;

                data = await JsonSerializer.DeserializeAsync<CapFrameXData>(stream, JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new CaptureFileException(fileName, CaptureFileError.InvalidJson,
                    $"Erro ao analisar JSON do arquivo {fileName}: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new CaptureFileException(fileName, CaptureFileError.ReadFailed,
                    $"Erro ao ler arquivo {fileName}: {ex.Message}", ex);
            }

            if (data?.Info == null)
            {
                throw new CaptureFileException(fileName, CaptureFileError.NotCapFrameX,
                    $"O arquivo {fileName} não parece ser uma captura do CapFrameX.");
            }

            if (!GetValidRuns(data).Any())
            {
                throw new CaptureFileException(fileName, CaptureFileError.NoValidRuns,
                    $"O arquivo {fileName} não tem nenhuma run com frametimes.");
            }

            data.FileName = fileName;

            return data;
        }

        private static bool IsValidRun([NotNullWhen(true)] CaptureRun? run)
        {
            return run != null &&
                !string.IsNullOrWhiteSpace(run.Hash) &&
                run.CaptureData?.MsBetweenPresents is { Count: > 0 };
        }

        /// <summary>
        /// Runs com hash e frametimes, cada hash uma vez só.
        /// </summary>
        private static IEnumerable<(string Hash, List<double> FrameTimes)> GetValidRuns(CapFrameXData data)
        {
            return (data.Runs ?? [])
                .Where(IsValidRun)
                .Select(r => (Hash: r!.Hash!, FrameTimes: r.CaptureData!.MsBetweenPresents!))
                .DistinctBy(r => r.Hash);
        }

        /// <summary>
        /// Hashes das runs válidas do arquivo. O CapFrameX dá um hash a cada run, então o mesmo hash em dois
        /// arquivos indica a mesma run (por exemplo, o mesmo arquivo carregado de novo com outro nome).
        /// </summary>
        public static IEnumerable<string> GetRunHashes(CapFrameXData data)
        {
            ArgumentNullException.ThrowIfNull(data, nameof(data));

            return GetValidRuns(data).Select(r => r.Hash);
        }

        /// <summary>
        /// Agrupa os arquivos por teste e hardware e junta as runs de cada grupo numa captura. Uma run repetida
        /// (mesmo hash, em qualquer arquivo) entra uma vez só, no primeiro arquivo da lista que a tem; senão pesaria
        /// em dobro na média.
        /// </summary>
        public List<FrameRateCapture> GetFrameRateCaptures(IList<CapFrameXData> capFrameXData)
        {
            var seenHashes = new HashSet<string>();

            var files = capFrameXData
                .Where(d => d.Info != null)
                .Select(d => (
                    Info: d.Info!,
                    Runs: GetValidRuns(d).Where(r => seenHashes.Add(r.Hash)).ToList()))
                .ToList();

            var captures = new List<FrameRateCapture>();

            var groupedCaptures = files.GroupBy(f => new
            {
                f.Info.GameName,
                f.Info.ResolutionInfo,
                f.Info.Comment,
                f.Info.Processor,
                f.Info.GPU,
                f.Info.SystemRam
            });

            foreach (var sameSettingsCaptures in groupedCaptures)
            {
                IList<FrameCaptureRun> runs = sameSettingsCaptures
                    .SelectMany(f => f.Runs)
                    .Select(r => new FrameCaptureRun(r.Hash, r.FrameTimes))
                    .ToList();

                if (!runs.Any())
                    continue;

                var key = sameSettingsCaptures.Key;

                string cpu = key.Processor?
                    .Replace("AMD", string.Empty)
                    .Replace("Intel", string.Empty)
                    .Trim() ?? "Unknown";

                string gpu = key.GPU?
                    .Replace("NVIDIA", string.Empty)
                    .Replace("NVidia", string.Empty)
                    .Replace("GeForce", string.Empty)
                    .Replace("AMD", string.Empty)
                    .Replace("Radeon", string.Empty)
                    .Trim() ?? "Unknown";

                string memory = key.SystemRam?.Trim() ?? "Unknown";
                string gameName = key.GameName?.Trim() ?? "Unknown";
                string captureDetails = key.Comment?.Trim() ?? "Unknown";
                string resolution = key.ResolutionInfo?.Trim() ?? string.Empty;

                DateTime creationDate = sameSettingsCaptures.Max(f => f.Info.CreationDate);

                captures.Add(new FrameRateCapture(cpu, gpu, memory, gameName, captureDetails, resolution, runs, creationDate));
            }

            return captures
                .OrderBy(c => c.GameContext)
                .ThenByDescending(c => c.Stats.Average)
                .ToList();
        }
    }
}
