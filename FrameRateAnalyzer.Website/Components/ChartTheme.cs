using ApexCharts;
using MudBlazor;

namespace FrameRateAnalyzer.Website.Components;

/// <summary>
/// Cores dos gráficos no tema claro e no escuro. Os gráficos montam as opções só ao serem criados, então o
/// <c>AnalysisTab</c> inclui o tema na <c>@key</c> deles para recriá-los quando o tema muda.
/// </summary>
internal static class ChartTheme
{
    /// <summary>
    /// Cores das quatro métricas (Avg, 10%, 1% e 0,1% low).
    /// </summary>
    public static List<string> MetricColors(bool isDarkMode) => isDarkMode
        ? [Colors.Blue.Lighten3, Colors.Blue.Lighten2, Colors.Blue.Lighten1, Colors.Blue.Default]
        : [Colors.Blue.Darken1, Colors.Blue.Darken2, Colors.Blue.Darken3, Colors.Blue.Darken4];

    /// <summary>
    /// Cores das séries de FPS agregado, uma por conjunto de pesos.
    /// </summary>
    public static List<string> WeightsColors(bool isDarkMode) => isDarkMode
        ? [Colors.Blue.Lighten1, Colors.Blue.Lighten4]
        : [Colors.Blue.Darken3, Colors.Blue.Lighten1];

    /// <summary>
    /// Aplica o modo do ApexCharts (texto, eixos e grade) com fundo transparente, para o gráfico usar o fundo
    /// do MudPaper. No tema escuro, as barras são claras e os rótulos dentro delas ficam escuros.
    /// </summary>
    public static void Apply<TItem>(ApexChartOptions<TItem> options, bool isDarkMode) where TItem : class
    {
        options.Theme = new Theme { Mode = isDarkMode ? Mode.Dark : Mode.Light };
        options.Chart ??= new Chart();
        options.Chart.Background = "transparent";

        if (isDarkMode)
        {
            options.DataLabels ??= new DataLabels();
            options.DataLabels.Style = new DataLabelsStyle { Colors = ["rgba(0,0,0,0.87)"] };
        }
    }
}
