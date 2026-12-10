using System;
using System.Collections.Generic;
using System.Linq;

namespace FrameRateAnalyzer.Domain
{
    public static class Statistics
    {
        public static double GeometricMean(IEnumerable<double> values)
        {
            if (!values.Any())
                return double.NaN;

            return Math.Exp(values.Average(Math.Log));
        }
    }
}
