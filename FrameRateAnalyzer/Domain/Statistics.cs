using System;
using System.Collections.Generic;
using System.Linq;

namespace FrameRateAnalyzer.Domain
{
    public static class Statistics
    {
        public static double GeometricMean(IEnumerable<double> values)
        {
            ArgumentNullException.ThrowIfNull(values, nameof(values));

            return WeightedGeometricMean(values.Select(v => (v, 1.0)));
        }

        /// <summary>
        /// Média geométrica ponderada: <c>exp(Σ peso·ln(valor) / Σ peso)</c>. Valores com peso zero ficam
        /// fora do cálculo, para que um valor ausente (NaN) que não deveria contar não contamine o resultado.
        /// Sem nenhum valor com peso positivo, retorna NaN.
        /// </summary>
        public static double WeightedGeometricMean(IEnumerable<(double Value, double Weight)> weightedValues)
        {
            ArgumentNullException.ThrowIfNull(weightedValues, nameof(weightedValues));

            var terms = weightedValues.ToList();

            if (terms.Any(t => t.Weight < 0))
                throw new ArgumentOutOfRangeException(nameof(weightedValues), "Os pesos não podem ser negativos.");

            terms = terms.Where(t => t.Weight > 0).ToList();

            if (!terms.Any())
                return double.NaN;

            double weightedLogSum = terms.Sum(t => t.Weight * Math.Log(t.Value));
            double totalWeight = terms.Sum(t => t.Weight);

            return Math.Exp(weightedLogSum / totalWeight);
        }
    }
}
