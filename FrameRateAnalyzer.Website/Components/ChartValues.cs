namespace FrameRateAnalyzer.Website.Components;

/// <summary>
/// Converte as métricas para os gráficos. Uma métrica pode ser NaN (o 0,1% low de runs curtas, e os FPS agregados
/// que o usam), e <c>(decimal)double.NaN</c> lança <see cref="OverflowException"/>; o ApexCharts aceita null, que
/// fica sem barra.
/// </summary>
public static class ChartValues
{
    /// <summary>
    /// Formatador dos rótulos de dados: não escreve nada nas barras sem valor.
    /// </summary>
    public const string FixedOneFormatter = "function (val) { return val == null ? '' : val.toFixed(1); }";

    public const string PercentFormatter = "function (val) { return val == null ? '' : (val * 100).toFixed(1) + '%'; }";

    public static decimal? ToDecimal(double value) => double.IsFinite(value) ? (decimal)value : null;

    /// <summary>
    /// Maior valor finito, ou null se não houver nenhum (o System.Text.Json não serializa NaN nas opções do gráfico).
    /// </summary>
    public static double? FiniteMax(IEnumerable<double> values)
    {
        double[] finite = values.Where(double.IsFinite).ToArray();

        return finite.Length > 0 ? finite.Max() : null;
    }
}
