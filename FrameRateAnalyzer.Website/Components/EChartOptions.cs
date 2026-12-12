using FrameRateAnalyzer.Domain;

namespace FrameRateAnalyzer.Website.Components;

/// <summary>
/// Uma série de barras: um valor por categoria (hardware). <c>NaN</c> vira barra vazia.
/// </summary>
internal sealed record EChartSeries(string Name, IReadOnlyList<double> Values);

/// <summary>
/// Monta as opções dos gráficos de barras horizontais do ECharts. As opções são objetos anônimos serializados
/// em JSON; os formatters são strings "fmt:&lt;nome&gt;", trocadas por funções em <c>EChart.razor.js</c>.
/// </summary>
internal static class EChartOptions
{
    public const string FixedOneFormat = "fmt:fixed1";

    public const string PercentFormat = "fmt:percent1";

    public const string PercentAxisFormat = "fmt:percent0";

    /// <summary>
    /// Espessura das barras lado a lado: nos gráficos de métricas (Frame Rate Geomean e por teste) e, com mais de
    /// uma fórmula, no Relative Performance e no Aggregated Frame Rate.
    /// </summary>
    public const int ThinBar = 20;

    /// <summary>
    /// Espessura das barras sobrepostas nos gráficos de métricas e, com uma fórmula só, das barras do Relative
    /// Performance e do Aggregated Frame Rate.
    /// </summary>
    public const int ThickBar = 24;

    /// <summary>
    /// Espessura das barras do Relative Performance e do Aggregated Frame Rate: grossas com uma série só, finas com
    /// uma série por fórmula.
    /// </summary>
    public static int WeightsBarThickness(int weightsCount) => weightsCount > 1 ? ThinBar : ThickBar;

    /// <summary>
    /// Espaço entre barras da mesma categoria.
    /// </summary>
    private const int BarGap = 2;

    /// <summary>
    /// Espaço entre uma categoria (hardware) e a seguinte.
    /// </summary>
    private const int CategoryGap = 12;

    /// <summary>
    /// Tamanho da fonte dos rótulos, eixos e legenda (o padrão do ECharts é 12). Os nomes dos hardwares usam 1 a
    /// mais, e o tooltip 2 a mais.
    /// </summary>
    private const int FontSize = 12;

    /// <summary>
    /// Espaço reservado para a legenda, no topo dos gráficos com mais de uma série.
    /// </summary>
    private const int LegendHeight = 50;

    /// <summary>
    /// Margem à direita do grid, onde fica o rótulo da barra mais longa.
    /// </summary>
    private const int LabelMargin = 52;

    /// <summary>
    /// Cores das quatro métricas: azuis para a média, quentes para os lows (piores frames).
    /// </summary>
    public static string[] MetricColors(bool isDarkMode) => isDarkMode
        ? ["#2585d8", "#00b5a0", "#e8ac24", "#f05a3c"]
        : ["#1769aa", "#008f83", "#d99a00", "#d8432e"];

    /// <summary>
    /// Cores das séries de FPS agregado, uma por conjunto de pesos, na ordem de
    /// <see cref="AggregatedFrameRateWeights.All"/>. A primeira é a mesma da média em <see cref="MetricColors"/>,
    /// para os gráficos combinarem.
    /// </summary>
    public static string[] WeightsColors(bool isDarkMode) => isDarkMode
        ? ["#2585d8", "#a78bfa", "#34d399", "#f472b6"]
        : ["#1769aa", "#7c3aed", "#059669", "#db2777"];

    /// <summary>
    /// Cores dos conjuntos de pesos escolhidos. Cada conjunto mantém a sua cor, qualquer que seja a seleção.
    /// </summary>
    public static string[] WeightsColors(bool isDarkMode, IEnumerable<AggregatedFrameRateWeights> weights)
    {
        string[] colors = WeightsColors(isDarkMode);
        return weights
            .Select(w => colors[Math.Max(0, IndexOf(AggregatedFrameRateWeights.All, w)) % colors.Length])
            .ToArray();

        static int IndexOf(IReadOnlyList<AggregatedFrameRateWeights> list, AggregatedFrameRateWeights item)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == item)
                    return i;
            return -1;
        }
    }

    /// <summary>
    /// Altura que dá a cada barra a mesma espessura, qualquer que seja o número de hardwares e de séries.
    /// </summary>
    /// <param name="barThickness">Espessura de cada barra (<see cref="ThinBar"/> ou <see cref="ThickBar"/>).</param>
    /// <param name="overlap">Séries sobrepostas numa barra só por categoria (veja <see cref="HorizontalBars"/>).</param>
    public static int Height(int categoryCount, int seriesCount, int barThickness, bool overlap = false)
    {
        int categoryHeight = overlap
            ? barThickness
            : seriesCount * (barThickness + BarGap) - BarGap;

        // Legenda (ou margem) em cima, eixo de valores embaixo.
        return (seriesCount > 1 ? LegendHeight : 16) + 40 + categoryCount * (categoryHeight + CategoryGap);
    }

    /// <summary>
    /// <c>NaN</c> e infinitos não existem em JSON; viram <c>null</c>, que o ECharts desenha como barra vazia.
    /// </summary>
    public static double? Value(double value) => double.IsFinite(value) ? value : null;

    /// <summary>
    /// Maior valor finito, ou null se não houver nenhum (para limites de eixo, que não podem ser NaN).
    /// </summary>
    public static double? FiniteMax(IEnumerable<double> values)
    {
        double[] finite = values.Where(double.IsFinite).ToArray();

        return finite.Length > 0 ? finite.Max() : null;
    }

    /// <summary>
    /// Barras horizontais, uma categoria por linha (a primeira em cima), com o valor na ponta de cada barra.
    /// </summary>
    /// <param name="barThickness">Espessura de cada barra; use a mesma passada a <see cref="Height"/>.</param>
    /// <param name="format">Formato dos rótulos e do tooltip.</param>
    /// <param name="axisFormat">Formato do eixo de valores (nulo = o padrão do ECharts).</param>
    /// <param name="referenceLine">Valor onde desenhar uma linha tracejada de referência (nulo = nenhuma).</param>
    /// <param name="overlap">
    /// Desenha as séries umas sobre as outras, numa barra só por categoria, cada uma por cima da anterior. Serve
    /// quando cada série é menor que a anterior (Avg, 10%, 1% e 0,1% low): todas ficam visíveis. O valor da primeira
    /// fica fora da barra; os das outras, dentro, na ponta de cada uma, e os que se sobrepõem são escondidos.
    /// </param>
    public static object HorizontalBars(
        IReadOnlyList<string> categories,
        IReadOnlyList<EChartSeries> series,
        IReadOnlyList<string> colors,
        int barThickness,
        string format,
        string? axisFormat = null,
        double? max = null,
        double? referenceLine = null,
        bool overlap = false)
    {
        bool hasLegend = series.Count > 1;

        // Sem limite fixo, o ECharts arredondaria o eixo para cima (100 para 94,7), deixando folga à direita da
        // barra mais longa; o limite no maior valor faz ela ir até a borda, com o rótulo na margem do grid.
        max ??= FiniteMax(series.SelectMany(s => s.Values));

        return new
        {
            color = colors,
            textStyle = new { fontFamily = "Roboto, 'Open Sans', sans-serif", fontSize = FontSize },
            animationDuration = 500,
            // Ao trocar a referência do Relative Performance, as barras não devem deslizar até a nova posição.
            animationDurationUpdate = 0,
            legend = new
            {
                show = hasLegend,
                top = 0,
                icon = "roundRect",
                itemWidth = 16,
                itemHeight = 12,
                textStyle = new { fontSize = FontSize }
            },
            tooltip = new
            {
                trigger = "axis",
                axisPointer = new { type = "shadow" },
                valueFormatter = format,
                textStyle = new { fontSize = FontSize + 2 }
            },
            // A margem direita só precisa caber o rótulo da barra mais longa ("100.0%").
            grid = new { left = 8, right = LabelMargin, top = hasLegend ? LegendHeight - 4 : 8, bottom = 8, containLabel = true },
            xAxis = new
            {
                type = "value",
                min = 0,
                max,
                // Um limite fixo raramente é um valor redondo; o rótulo dele ficaria colado no último tick.
                axisLabel = new
                {
                    formatter = axisFormat,
                    fontSize = FontSize,
                    showMaxLabel = max is null ? (bool?)null : false
                },
                splitLine = new { lineStyle = new { type = "dashed", opacity = 0.6 } }
            },
            yAxis = new
            {
                type = "category",
                inverse = true,
                data = categories,
                axisTick = new { show = false },
                axisLabel = new { fontSize = FontSize + 1, fontWeight = 500 }
            },
            series = series.Select((s, i) => new
            {
                type = "bar",
                name = s.Name,
                data = s.Values.Select(Value).ToArray(),
                barWidth = barThickness,
                barGap = overlap ? "-100%" : $"{100.0 * BarGap / barThickness}%",
                itemStyle = new { borderRadius = new[] { 0, 4, 4, 0 } },
                // Sobrepostas, destacar uma série apagaria as que estão por baixo dela.
                emphasis = new { focus = overlap ? "none" : "series" },
                label = new
                {
                    show = true,
                    position = overlap && i > 0 ? "insideRight" : "right",
                    formatter = format,
                    fontSize = FontSize,
                    fontWeight = 600
                },
                labelLayout = overlap ? new { hideOverlap = true } : null,
                markLine = i == 0 && referenceLine is { } line
                    ? new
                    {
                        silent = true,
                        symbol = "none",
                        data = new[] { new { xAxis = line } },
                        label = new { show = false },
                        lineStyle = new { type = "dashed", width = 1.5 }
                    }
                    : null
            }).ToArray()
        };
    }
}
