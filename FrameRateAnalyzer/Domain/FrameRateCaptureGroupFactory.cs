using System.Text.RegularExpressions;

namespace FrameRateAnalyzer.Domain
{
    public class FrameRateCaptureGroupFactory
    {
        /// <summary>
        /// Agrupa as capturas por hardware (CPU, GPU e memória). Cada grupo usa só os testes
        /// (<see cref="FrameRateCapture.GameContext"/>) feitos em todos os hardwares, para que as médias
        /// geométricas dos grupos sejam comparáveis entre si.
        /// </summary>
        public static IList<FrameRateCaptureGroup> Create(IList<FrameRateCapture> captures)
        {
            ArgumentNullException.ThrowIfNull(captures, nameof(captures));

            if (!captures.Any())
                throw new ArgumentOutOfRangeException(nameof(captures));

            ISet<string> commonGameContexts = CommonGameContexts(captures).ToHashSet();

            if (!commonGameContexts.Any())
                throw new InvalidOperationException(
                    "Nenhum jogo foi testado em todos os hardwares carregados. Carregue capturas comparáveis.");

            return captures
                .Where(c => commonGameContexts.Contains(c.GameContext))
                .GroupBy(HardwareKey)
                .Select(c => new FrameRateCaptureGroup(c.ToList()))
                .ToList();
        }

        /// <summary>
        /// Testes feitos em todos os hardwares carregados, em ordem alfabética.
        /// </summary>
        public static IList<string> CommonGameContexts(IList<FrameRateCapture> captures)
        {
            ArgumentNullException.ThrowIfNull(captures, nameof(captures));

            int hardwareCount = captures.Select(HardwareKey).Distinct().Count();

            return captures
                .GroupBy(c => c.GameContext)
                .Where(g => g.Select(HardwareKey).Distinct().Count() == hardwareCount)
                .Select(g => g.Key)
                .Order()
                .ToList();
        }

        /// <summary>
        /// Testes que ficam fora dos grupos porque não foram feitos em todos os hardwares.
        /// </summary>
        public static IList<string> ExcludedGameContexts(IList<FrameRateCapture> captures)
        {
            ArgumentNullException.ThrowIfNull(captures, nameof(captures));

            IList<string> commonGameContexts = CommonGameContexts(captures);

            return captures
                .Select(c => c.GameContext)
                .Distinct()
                .Except(commonGameContexts)
                .Order()
                .ToList();
        }

        private static string HardwareKey(FrameRateCapture capture)
        {
            return $"{capture.Cpu}|{capture.Gpu}|{capture.Memory}";
        }

        public static Func<IFrameRateBenchmarkResult, IList<string>> BenchmarkedPartsSelector(IList<FrameRateCapture> captures)
        {
            ArgumentNullException.ThrowIfNull(captures, nameof(captures));

            if (!captures.Any())
                throw new ArgumentOutOfRangeException(nameof(captures));

            int distinctCpus = captures.DistinctBy(c => c.Cpu).Count();
            int distinctGpus = captures.DistinctBy(c => c.Gpu).Count();
            int distinctMemory = captures.DistinctBy(c => c.Memory).Count();

            if (distinctCpus > 1)
            {
                if (distinctMemory > 1)
                {
                    if (distinctGpus > 1)
                        return g => [g.Cpu, g.Gpu, g.Memory];
                    else
                        return g => [g.Cpu, g.Memory];
                }
                else if (distinctGpus > 1)
                    return g => [g.Cpu, g.Gpu];
                else
                    return g => [g.Cpu];
            }
            else if (distinctGpus > 1)
            {
                if (distinctMemory > 1)
                    return g => [g.Gpu, g.Memory];
                else
                    return g => [g.Gpu];
            }
            else if (distinctMemory > 1)
            {
                return g => [g.Memory];
            }
            else
                return g => [g.Cpu, g.Gpu, g.Memory];

            throw new ArgumentOutOfRangeException(nameof(captures));
        }
    }
}
