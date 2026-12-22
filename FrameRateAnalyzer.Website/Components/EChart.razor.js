// Ponte entre o componente EChart.razor e o Apache ECharts (wwwroot/lib/echarts, carregado no index.html).

const formats = {
    fixed1: v => v.toFixed(1),
    percent0: v => `${(v * 100).toFixed(0)}%`,
    percent1: v => `${(v * 100).toFixed(1)}%`
};

const observers = new WeakMap();

// O C# não manda funções: um formatter "fmt:<nome>" vira a função de `formats`. Também tira propriedades nulas
// (o ECharts trata algumas como valor), mas mantém os null dos arrays, que são valores ausentes (barra vazia).
function prepare(value, key) {
    if (Array.isArray(value))
        return value.map(item => prepare(item));

    if (value !== null && typeof value === "object") {
        const result = {};
        for (const [k, v] of Object.entries(value)) {
            if (v !== null)
                result[k] = prepare(v, k);
        }
        return result;
    }

    if (typeof value === "string" && value.startsWith("fmt:")) {
        const format = formats[value.substring(4)];
        const toText = v => (typeof v === "number" && isFinite(v) ? format(v) : "");
        // valueFormatter recebe o valor; formatter de rótulo recebe os parâmetros do ponto.
        return key === "valueFormatter" ? toText : p => toText(typeof p === "object" ? p.value : p);
    }

    return value;
}

// Cores do tema do site (Services/AppTheme.cs), lidas das variáveis que o MudThemeProvider põe na página. O gráfico
// é recriado quando o tema muda (@key no AnalysisTab), então ler na criação basta.
function siteColors() {
    const css = getComputedStyle(document.documentElement);
    const palette = name => css.getPropertyValue(`--mud-palette-${name}`).trim();

    return {
        text: palette("text-primary"),
        textSecondary: palette("text-secondary"),
        lines: palette("lines-default"),
        surface: palette("surface")
    };
}

// No lugar de um tema do ECharts (o "dark" tinha cores próprias, diferentes das do site): os textos, os eixos, a
// grade e o tooltip com as cores do site. Os valores dentro das barras continuam com a cor que o ECharts escolhe pela
// luminância da barra (veja EChartOptions.MetricColors).
function applySiteStyle(option, colors) {
    option.textStyle = { ...option.textStyle, color: colors.textSecondary };

    if (option.legend)
        option.legend = { ...option.legend, inactiveColor: colors.lines, textStyle: { ...option.legend.textStyle, color: colors.textSecondary } };

    if (option.tooltip) {
        option.tooltip = {
            ...option.tooltip,
            backgroundColor: colors.surface,
            borderColor: colors.lines,
            borderWidth: 1,
            padding: [8, 12],
            textStyle: { ...option.tooltip.textStyle, color: colors.text },
            extraCssText: "border-radius: 6px; box-shadow: 0 4px 16px rgba(16, 24, 40, 0.14);",
            axisPointer: { ...option.tooltip.axisPointer, shadowStyle: { color: "rgba(128, 128, 128, 0.1)" } }
        };
    }

    const xAxis = option.xAxis ?? {};
    option.xAxis = {
        ...xAxis,
        // Num gráfico estreito (celular), os números do eixo se encostariam: o ECharts esconde os que se sobrepõem.
        axisLabel: { ...xAxis.axisLabel, color: colors.textSecondary, hideOverlap: true },
        axisLine: { show: false },
        splitLine: { ...xAxis.splitLine, lineStyle: { ...xAxis.splitLine?.lineStyle, color: colors.lines } }
    };

    const yAxis = option.yAxis ?? {};
    option.yAxis = {
        ...yAxis,
        axisLabel: { ...yAxis.axisLabel, color: colors.text },
        axisLine: { lineStyle: { color: colors.lines } }
    };

    for (const s of option.series ?? []) {
        if (s.markLine) {
            s.markLine.lineStyle = { ...s.markLine.lineStyle, color: colors.textSecondary };
            s.markLine.label = { ...s.markLine.label, color: colors.textSecondary };
        }
    }

    return option;
}

export function render(element, option, dotNetRef) {
    let chart = echarts.getInstanceByDom(element);

    if (!chart) {
        chart = echarts.init(element, null, { renderer: "svg" });

        const observer = new ResizeObserver(() => {
            chart.resize();
            fitCategoryLabels(chart, element);
            fitLabels(chart);
        });
        observer.observe(element);
        observers.set(element, observer);

        if (dotNetRef)
            chart.on("click", p => dotNetRef.invokeMethodAsync("OnChartClick", p.dataIndex));
    }

    const prepared = applySiteStyle(prepare(option), siteColors());
    prepared.backgroundColor = "transparent";
    maxCategoryLabelWidths.set(element, prepared.yAxis?.axisLabel?.width);
    chart.setOption(prepared, true);
    fitCategoryLabels(chart, element);
    fitLabels(chart);
}

// Largura máxima dos nomes dos hardwares que veio do C# (EChartOptions.MaxCategoryLabelWidth), por gráfico.
const maxCategoryLabelWidths = new WeakMap();

// Os nomes dos hardwares quebram em linhas acima de uma largura máxima. Num gráfico estreito (celular), essa largura
// tomaria metade dele: o limite passa a ser 40% da largura do gráfico.
function fitCategoryLabels(chart, element) {
    const max = maxCategoryLabelWidths.get(element);
    if (!max)
        return;

    const width = Math.min(max, Math.round(element.clientWidth * 0.4));
    if (chart.getOption().yAxis?.[0]?.axisLabel?.width !== width)
        chart.setOption({ yAxis: { axisLabel: { width } } });
}

let measureContext;

function textWidth(text, font) {
    measureContext ??= document.createElement("canvas").getContext("2d");
    measureContext.font = font;
    return measureContext.measureText(text).width;
}

// Os rótulos ficam dentro das barras ("insideRight"). Uma barra mais curta que o seu valor o teria cortado ou
// vazando sobre os nomes dos hardwares, então o rótulo dela vai para fora, logo à direita (há espaço: a barra mais
// longa é que vai até a borda). Com as barras sobrepostas, fora dela o rótulo cairia sobre a barra de baixo, então
// ele é escondido (o valor continua no tooltip); os que se sobrepõem entre si o ECharts já esconde (hideOverlap).
// Depende da largura do gráfico, por isso roda também ao redimensionar.
function fitLabels(chart) {
    const option = chart.getOption();
    const fontFamily = option.textStyle?.[0]?.fontFamily ?? option.textStyle?.fontFamily ?? "sans-serif";
    const zero = chart.convertToPixel({ xAxisIndex: 0 }, 0);
    const outsideColor = siteColors().text;
    let changed = false;

    const series = option.series.map(s => {
        if (s.type !== "bar")
            return {};

        const overlap = s.barGap === "-100%";
        // Fora da barra, o valor fica sobre o fundo do cartão: a cor do texto do site, e não a escolhida pela barra.
        const fallback = overlap ? { show: false } : { position: "right", color: outsideColor };

        const label = s.label ?? {};
        const font = `${label.fontWeight ?? "normal"} ${label.fontSize ?? 12}px ${fontFamily}`;
        const padding = 2 * 5 + 4; // distância do insideRight (5 px) dos dois lados, mais uma folga.

        const data = s.data.map(item => {
            const value = item !== null && typeof item === "object" ? item.value : item;
            if (typeof value !== "number" || !isFinite(value))
                return item;

            const text = typeof label.formatter === "function" ? label.formatter({ value }) : String(value);
            const barWidth = chart.convertToPixel({ xAxisIndex: 0 }, value) - zero;
            const outside = textWidth(text, font) + padding > barWidth;
            const wasOutside = item !== null && typeof item === "object" && item.label !== undefined;

            if (outside !== wasOutside)
                changed = true;

            return outside ? { value, label: fallback } : value;
        });

        return { data };
    });

    if (changed)
        chart.setOption({ series });
}

export function dispose(element) {
    observers.get(element)?.disconnect();
    observers.delete(element);
    echarts.getInstanceByDom(element)?.dispose();
}
