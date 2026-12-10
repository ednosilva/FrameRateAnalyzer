namespace FrameRateAnalyzer.Domain;

public record FrameRateStats
{
    private double? aggregatedFrameRate;

    public FrameRateStats(double average, double tenPercentLowAverage, double onePercentLowAverage,
        double zeroPointOnePercentLowAverage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(average, nameof(average));
        ArgumentOutOfRangeException.ThrowIfNegative(tenPercentLowAverage, nameof(tenPercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(onePercentLowAverage, nameof(onePercentLowAverage));
        ArgumentOutOfRangeException.ThrowIfNegative(zeroPointOnePercentLowAverage, nameof(zeroPointOnePercentLowAverage));

        Average = average;
        TenPercentLowAverage = tenPercentLowAverage;
        OnePercentLowAverage = onePercentLowAverage;
        ZeroPointOnePercentLowAverage = zeroPointOnePercentLowAverage;
    }

    public double Average { get; }

    public double TenPercentLowAverage { get; }

    public double OnePercentLowAverage { get; }

    public double ZeroPointOnePercentLowAverage { get; }

    public double AggregatedFrameRate
    {
        get
        {
            if (!aggregatedFrameRate.HasValue)
            {
                List<double> valuesToAggregate =
                [
                    Average,
                    Average,
                    Average,
                    Average,
                    TenPercentLowAverage,
                    TenPercentLowAverage,
                    TenPercentLowAverage,
                    OnePercentLowAverage,
                    OnePercentLowAverage,
                    ZeroPointOnePercentLowAverage
                ];

                aggregatedFrameRate = Statistics.GeometricMean(valuesToAggregate);
            }

            return aggregatedFrameRate.Value;
        }
    }

    public FrameRateStats RelativePerformance(FrameRateStats reference)
    {
        ArgumentNullException.ThrowIfNull(reference, nameof(reference));

        double average = Average / reference.Average;
        double tenPercentLowAverage = TenPercentLowAverage / reference.TenPercentLowAverage;
        double onePercentLowAverage = OnePercentLowAverage / reference.OnePercentLowAverage;
        double zeroPointOnePercentLowAverage = ZeroPointOnePercentLowAverage / reference.ZeroPointOnePercentLowAverage;

        return new FrameRateStats(average, tenPercentLowAverage, onePercentLowAverage, zeroPointOnePercentLowAverage);
    }
};