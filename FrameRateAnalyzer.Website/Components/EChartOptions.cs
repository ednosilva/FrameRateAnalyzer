using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Website.Services;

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
    /// Espessura das barras dos gráficos de métricas (Frame Rate Geomean e por teste) com as métricas lado a lado.
    /// É o mínimo para o valor (fonte de 12 px) caber dentro da barra com folga.
    /// </summary>
    public const int ThinBar = 20;

    /// <summary>
    /// Espessura das barras dos gráficos de métricas com as métricas sobrepostas e, sempre, das barras do Relative
    /// Performance e do Aggregated Frame Rate (com qualquer número de fórmulas). 1,4 vez a <see cref="ThinBar"/>,
    /// para a diferença entre as duas se notar.
    /// </summary>
    public const int ThickBar = 28;

    /// <summary>
    /// Espaço entre barras da mesma categoria: só separa as cores, sem desfazer o grupo.
    /// </summary>
    private const int BarGap = 2;

    /// <summary>
    /// Espaço entre uma categoria (hardware) e a seguinte quando ela tem uma barra só (métricas sobrepostas ou uma
    /// fórmula): a barra ocupa 70% da faixa de cada hardware. Múltiplo de 4, como os espaçamentos do MudBlazor.
    /// </summary>
    private const int SingleBarCategoryGap = 12;

    /// <summary>
    /// Espaço entre uma categoria e a seguinte quando ela tem várias barras: da ordem de uma barra, bem maior que
    /// <see cref="BarGap"/>, para cada hardware se ler como um grupo separado do próximo.
    /// </summary>
    private const int MultiBarCategoryGap = 24;

    /// <summary>
    /// Tamanho da fonte dos rótulos, eixos e legenda (o padrão do ECharts é 12). Os nomes dos hardwares usam 1 a
    /// mais, e o tooltip 2 a mais.
    /// </summary>
    private const int FontSize = 12;

    /// <summary>
    /// Espaço reservado para a legenda, no topo dos gráficos com mais de uma série.
    /// </summary>
    private const int LegendHeight = 40;

    /// <summary>
    /// Largura máxima dos nomes dos hardwares no eixo; acima dela, o nome quebra em linhas.
    /// </summary>
    private const int MaxCategoryLabelWidth = 180;

    /// <summary>
    /// Espaço acima do grid para o rótulo "Reference" da linha de referência, quando não há legenda.
    /// </summary>
    private const int ReferenceLabelHeight = 22;

    /// <summary>
    /// Margem à direita do grid. Os rótulos ficam dentro das barras, então a barra mais longa pode ir quase até a
    /// borda do gráfico.
    /// </summary>
    private const int RightMargin = 12;

    /// <summary>
    /// Cores das quatro métricas: azuis para a média, quentes para os lows (piores frames). O ECharts escreve o valor
    /// dentro da barra em escuro se a luminância da cor passar de 0,5, e em branco se não passar. No tema escuro,
    /// todas as cores (aqui e em <see cref="WeightsColors(bool)"/>) ficam acima de 0,55, com os números em preto; no
    /// claro, abaixo de 0,45, com os números em branco (por isso o amarelo do 1% low é um âmbar escuro).
    /// </summary>
    public static string[] MetricColors(bool isDarkMode) => isDarkMode
        ? ["#5aa7ec", "#2cc9b3", "#e8ac24", "#f47a5e"]
        : ["#1769aa", "#008f83", "#a66b00", "#d8432e"];

    /// <summary>
    /// Cores das séries de FPS agregado, uma por conjunto de pesos, na ordem de
    /// <see cref="AggregatedFrameRateWeights.All"/>. A primeira é a mesma da média em <see cref="MetricColors"/>,
    /// para os gráficos combinarem. As regras de luminância são as de <see cref="MetricColors"/>.
    /// </summary>
    public static string[] WeightsColors(bool isDarkMode) => isDarkMode
        ? ["#5aa7ec", "#a78bfa", "#34d399", "#f472b6"]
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
    /// <param name="referenceLine">O gráfico tem linha de referência (com rótulo em cima; veja <see cref="HorizontalBars"/>).</param>
    public static int Height(int categoryCount, int seriesCount, int barThickness, bool overlap = false, bool referenceLine = false)
    {
        bool singleBar = overlap || seriesCount <= 1;
        int categoryHeight = singleBar
            ? barThickness
            : seriesCount * (barThickness + BarGap) - BarGap;

        // A espessura das barras é fixa; o ECharts distribui a sobra da faixa de cada categoria como espaço entre elas.
        int categoryGap = singleBar ? SingleBarCategoryGap : MultiBarCategoryGap;

        // Legenda (ou margem, ou o rótulo da referência) em cima, eixo de valores embaixo.
        return TopMargin(seriesCount > 1, referenceLine) + 48 + categoryCount * (categoryHeight + categoryGap);
    }

    /// <summary>
    /// Espaço entre o topo do gráfico e o grid: a legenda, se houver; senão, o rótulo da referência ou uma margem.
    /// </summary>
    private static int TopMargin(bool hasLegend, bool referenceLine) =>
        hasLegend ? LegendHeight : referenceLine ? ReferenceLabelHeight : 8;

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
    /// Barras horizontais, uma categoria por linha (a primeira em cima), com o valor dentro da barra, na ponta. Uma
    /// barra curta demais para o valor o tem logo à direita, fora dela, ou, se as barras forem sobrepostas, sem
    /// rótulo (veja <c>EChart.razor.js</c>, que mede as barras e os textos).
    /// </summary>
    /// <param name="barThickness">Espessura de cada barra; use a mesma passada a <see cref="Height"/>.</param>
    /// <param name="format">Formato dos rótulos e do tooltip.</param>
    /// <param name="axisFormat">Formato do eixo de valores (nulo = o padrão do ECharts).</param>
    /// <param name="referenceLine">Valor onde desenhar uma linha tracejada de referência (nulo = nenhuma).</param>
    /// <param name="overlap">
    /// Desenha as séries umas sobre as outras, numa barra só por categoria, cada uma por cima da anterior. Serve
    /// quando cada série é menor que a anterior (Avg, 10%, 1% e 0,1% low): todas ficam visíveis. O valor de cada uma
    /// fica na ponta dela; quando dois se sobrepõem, o da série menor é escondido (o do Avg nunca some).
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
        // barra mais longa; o limite no maior valor faz ela ir até a borda.
        max ??= FiniteMax(series.SelectMany(s => s.Values));

        return new
        {
            color = colors,
            textStyle = new { fontFamily = $"'{AppTheme.FontFamily}', system-ui, sans-serif", fontSize = FontSize },
            animationDuration = 500,
            // Ao trocar a referência do Relative Performance, as barras não devem deslizar até a nova posição.
            animationDurationUpdate = 0,
            // Alinhada à esquerda, sob o título do cartão.
            legend = new
            {
                show = hasLegend,
                top = 0,
                left = 0,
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
            // À esquerda, 8 px: com menos, o containLabel cortava a primeira letra dos nomes dos hardwares.
            grid = new { left = 8, right = RightMargin, top = TopMargin(hasLegend, referenceLine is not null), bottom = 8, containLabel = true },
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
                // Grade leve: tracejada e com a cor das linhas do site (EChart.razor.js).
                splitLine = new { lineStyle = new { type = "dashed" } }
            },
            yAxis = new
            {
                type = "category",
                inverse = true,
                data = categories,
                axisTick = new { show = false },
                // Nomes longos (várias peças no rótulo) quebram em linhas, em vez de espremer o gráfico.
                axisLabel = new { fontSize = FontSize + 1, width = MaxCategoryLabelWidth, overflow = "break", lineHeight = FontSize + 4 }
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
                    position = "insideRight",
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
                        // "Reference" acima da linha, terminando nela: a linha costuma ficar na borda direita. Com o
                        // eixo das categorias invertido (inverse), o começo ("start") da linha é o alto.
                        label = new
                        {
                            show = true,
                            position = "start",
                            formatter = "Reference",
                            align = "right",
                            fontSize = FontSize - 1
                        },
                        lineStyle = new { type = "dashed", width = 1.5 }
                    }
                    : null
            }).ToArray()
        };
    }
}
