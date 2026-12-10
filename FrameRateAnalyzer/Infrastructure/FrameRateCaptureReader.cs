using FrameRateAnalyzer.Domain;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FrameRateAnalyzer.Infrastructure
{
    public class FrameRateCaptureReader
    {
        private JsonSerializerOptions jsonOptions;
        
        public FrameRateCaptureReader()
        {
            jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new JsonStringEnumConverter() }
            };
        }
        
        /// <summary>
        /// Lê um arquivo JSON do CapFrameX
        /// </summary>
        public async Task<CapFrameXData> ReadFile(Stream stream, string fileName)
        {
            CapFrameXData? data;

            try
            {
                if (stream.CanSeek)
                    stream.Position = 0;

                data = await JsonSerializer.DeserializeAsync<CapFrameXData>(stream, jsonOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Erro ao analisar JSON do arquivo {fileName}: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Erro ao ler arquivo {fileName}: {ex.Message}");
            }

            if (data?.Info == null)
                throw new InvalidOperationException($"O arquivo {fileName} não parece ser uma captura do CapFrameX.");

            if (data.Runs == null || !data.Runs.Any(IsValidRun))
                throw new InvalidOperationException($"O arquivo {fileName} não tem nenhuma run com frametimes.");

            data.FileName = fileName;

            return data;
        }

        private static bool IsValidRun(CaptureRun? run)
        {
            return run != null &&
                !string.IsNullOrWhiteSpace(run.Hash) &&
                run.CaptureData?.MsBetweenPresents is { Count: > 0 };
        }

        public List<FrameRateCapture> GetFrameRateCaptures(IList<CapFrameXData> capFrameXData)
        {
            var captures = new List<FrameRateCapture>();

            var groupedCaptures = capFrameXData
                .GroupBy(c => new
                {
                    c.Info.GameName,
                    c.Info.ResolutionInfo,
                    c.Info.Comment,
                    c.Info.Processor,
                    c.Info.GPU,
                    c.Info.SystemRam                    
                });

            foreach (var sameSettingsCaptures in groupedCaptures)
            {
                string cpu = sameSettingsCaptures.Key.Processor?
                    .Replace("AMD", string.Empty)
                    .Replace("Intel", string.Empty)
                    .Trim() ?? "Unknown";

                string gpu = sameSettingsCaptures.Key.GPU?
                    .Replace("NVIDIA", string.Empty)
                    .Replace("NVidia", string.Empty)
                    .Replace("GeForce", string.Empty)
                    .Replace("AMD", string.Empty)
                    .Replace("Radeon", string.Empty)
                    .Trim() ?? "Unknown";

                string memory = sameSettingsCaptures.Key.SystemRam?.Trim() ?? "Unknown";

                string gameName = sameSettingsCaptures.Key.GameName?.Trim() ?? "Unknown";

                string captureDetails = sameSettingsCaptures.Key.Comment?.Trim() ?? "Unknown";

                string resolution = sameSettingsCaptures.Key.ResolutionInfo?.Trim() ?? string.Empty;

                var gameAndSettingsCaptureData = sameSettingsCaptures.ToList();

                IList<FrameCaptureRun> runs = gameAndSettingsCaptureData
                    .SelectMany(data => data.Runs ?? [])
                    .Where(IsValidRun)
                    .Select(r => new FrameCaptureRun(r.Hash, r.CaptureData.MsBetweenPresents))
                    .ToList();

                var creationDate = gameAndSettingsCaptureData.OrderBy(d => d.Info.CreationDate).Last().Info.CreationDate;

                if (!runs.Any())
                    continue;

                var capture = new FrameRateCapture(cpu, gpu, memory, gameName, captureDetails, resolution, runs,
                    creationDate);

                captures.Add(capture);
            }

            return captures
                .OrderBy(c => c.GameContext)
                .ThenByDescending(c => c.Stats.AggregatedFrameRate)
                .ToList();
        }
    }
}