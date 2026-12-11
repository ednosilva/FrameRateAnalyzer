using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Infrastructure
{
    public class AggregatePerformanceReporter
    {
        /// <summary>
        /// Relatório em CSV, com <paramref name="delimiter"/> como separador. Veja <see cref="CreateRows"/>.
        /// </summary>
        public string ReportPerformance(IList<FrameRateCaptureGroup> captureGroups,
            FrameRateCaptureGroup referenceCaptureGroup,
            Func<IFrameRateBenchmarkResult, IList<string>> benchmarkedPartsSelector,
            IReadOnlyList<AggregatedFrameRateWeights> aggregationWeights, string delimiter)
        {
            return CsvWriter.Write(
                CreateRows(captureGroups, referenceCaptureGroup, benchmarkedPartsSelector, aggregationWeights),
                delimiter);
        }

        /// <summary>
        /// Cabeçalho mais uma linha por hardware, ordenadas pelo FPS agregado dos primeiros pesos. Os números usam a
        /// cultura atual.
        /// </summary>
        public IList<IReadOnlyList<string>> CreateRows(IList<FrameRateCaptureGroup> captureGroups,
            FrameRateCaptureGroup referenceCaptureGroup,
            Func<IFrameRateBenchmarkResult, IList<string>> benchmarkedPartsSelector,
            IReadOnlyList<AggregatedFrameRateWeights> aggregationWeights)
        {
            ArgumentNullException.ThrowIfNull(captureGroups, nameof(captureGroups));
            ArgumentNullException.ThrowIfNull(referenceCaptureGroup, nameof(referenceCaptureGroup));
            ArgumentNullException.ThrowIfNull(benchmarkedPartsSelector, nameof(benchmarkedPartsSelector));
            ArgumentNullException.ThrowIfNull(aggregationWeights, nameof(aggregationWeights));

            if (!aggregationWeights.Any())
                throw new ArgumentOutOfRangeException(nameof(aggregationWeights));

            // As linhas seguem os primeiros pesos; os demais entram só como colunas, para comparação.
            captureGroups = captureGroups
                .OrderByDescending(p => p.Stats.AggregatedFrameRate(aggregationWeights[0]))
                .ToList();

            var header = new List<string> { "Model" };

            foreach (AggregatedFrameRateWeights weights in aggregationWeights)
            {
                header.Add($"Relative Performance ({weights.Name})");
                header.Add($"Aggregated Frame Rate ({weights.Name})");
            }

            header.AddRange(["Relative Avg", "Relative 10% Low Avg", "Relative 1% Low Avg", "Relative 0.1% Low Avg"]);
            header.AddRange(["Avg Geomean", "10% low Avg Geomean", "1% Low Avg Geomean", "0.1% Low Avg Geomean"]);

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

                header.AddRange([$"{gameContext} Avg", $"{gameContext} 10% Low Avg", $"{gameContext} 1% Low Avg",
                    $"{gameContext} 0.1% Low Avg"]);
            }

            var rows = new List<IReadOnlyList<string>> { header };

            foreach (var group in captureGroups)
            {
                var relativePerformance = group.Stats.RelativePerformance(referenceCaptureGroup.Stats);

                var row = new List<string> { string.Join(' ', benchmarkedPartsSelector(group)) };

                foreach (AggregatedFrameRateWeights weights in aggregationWeights)
                {
                    double aggregated = group.Stats.AggregatedFrameRate(weights);
                    double referenceAggregated = referenceCaptureGroup.Stats.AggregatedFrameRate(weights);

                    row.Add($"{aggregated / referenceAggregated:N3}");
                    row.Add($"{aggregated:N1}");
                }

                row.AddRange(Format(relativePerformance, "N3"));
                row.AddRange(Format(group.Stats, "N1"));

                foreach (FrameRateCapture gameContextCapture in gameContextCaptures)
                {
                    FrameRateCapture? capture = group.Captures
                        .FirstOrDefault(c => c.GameContext == gameContextCapture.GameContext);

                    row.AddRange(capture == null ? ["", "", "", ""] : Format(capture.Stats, "N1"));
                }

                rows.Add(row);
            }

            return rows;
        }

        private static IEnumerable<string> Format(FrameRateStats stats, string format) =>
        [
            stats.Average.ToString(format),
            stats.TenPercentLowAverage.ToString(format),
            stats.OnePercentLowAverage.ToString(format),
            stats.ZeroPointOnePercentLowAverage.ToString(format)
        ];
    }
}
