using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Infrastructure
{
    public class AggregatePerformanceReporter
    {
        public string ReportPerformance(IList<FrameRateCaptureGroup> captureGroups,
            FrameRateCaptureGroup referenceCaptureGroup,
            Func<IFrameRateBenchmarkResult, IList<string>> benchmarkedPartsSelector, string delimiter)
        {
            captureGroups = captureGroups
                .OrderByDescending(p => p.Stats.AggregatedFrameRate)
                .ToList();

            var resultRows = new List<string>();

            string header = $"Model{delimiter}";

            header += $"Relative Avg{delimiter}";
            header += $"Relative 10% Low Avg{delimiter}";
            header += $"Relative 1% Low Avg{delimiter}";
            header += $"Relative 0.1% Low Avg{delimiter}";

            header += $"Avg Geomean{delimiter}";
            header += $"10% low Avg Geomean{delimiter}";
            header += $"1% Low Avg Geomean{delimiter}";
            header += $"0.1% Low Avg Geomean{delimiter}";

            // As colunas por jogo vêm da lista de testes, e cada grupo é lido por teste, e não pela
            // posição das capturas, para um grupo sem algum jogo não deslocar os números de coluna.
            IList<FrameRateCapture> gameContextCaptures = captureGroups
                .SelectMany(g => g.Captures)
                .DistinctBy(c => c.GameContext)
                .OrderBy(c => c.GameContext)
                .ToList();

            foreach (FrameRateCapture capture in gameContextCaptures)
            {
                string gameContext = $"{capture.CaptureDetails} {capture.GameName}";

                if (!string.IsNullOrWhiteSpace(capture.Resolution))
                    gameContext += $" ({capture.Resolution})";

                header += $"{gameContext} Avg{delimiter}";
                header += $"{gameContext} 10% Low Avg{delimiter}";
                header += $"{gameContext} 1% Low Avg{delimiter}";
                header += $"{gameContext} 0.1% Low Avg{delimiter}";
            }

            foreach (var group in captureGroups)
            {
                var relativePerformance = group.Stats.RelativePerformance(referenceCaptureGroup.Stats);

                string row = $"{string.Join(' ', benchmarkedPartsSelector(group))}{delimiter}";

                row += $"{relativePerformance.Average:N3}{delimiter}";
                row += $"{relativePerformance.TenPercentLowAverage:N3}{delimiter}";
                row += $"{relativePerformance.OnePercentLowAverage:N3}{delimiter}";
                row += $"{relativePerformance.ZeroPointOnePercentLowAverage:N3}{delimiter}";

                row += $"{group.Stats.Average:N1}{delimiter}";
                row += $"{group.Stats.TenPercentLowAverage:N1}{delimiter}";
                row += $"{group.Stats.OnePercentLowAverage:N1}{delimiter}";
                row += $"{group.Stats.ZeroPointOnePercentLowAverage:N1}{delimiter}";

                foreach (FrameRateCapture gameContextCapture in gameContextCaptures)
                {
                    FrameRateCapture? capture = group.Captures
                        .FirstOrDefault(c => c.GameContext == gameContextCapture.GameContext);

                    if (capture == null)
                    {
                        row += $"{delimiter}{delimiter}{delimiter}{delimiter}";
                        continue;
                    }

                    row += $"{capture.Stats.Average:N1}{delimiter}";
                    row += $"{capture.Stats.TenPercentLowAverage:N1}{delimiter}";
                    row += $"{capture.Stats.OnePercentLowAverage:N1}{delimiter}";
                    row += $"{capture.Stats.ZeroPointOnePercentLowAverage:N1}{delimiter}";
                }

                resultRows.Add(row);
            }

            resultRows.Insert(0, header);

            return string.Join("\r\n", resultRows);
        }
    }
}
