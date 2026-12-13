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

export function render(element, option, isDarkMode, dotNetRef) {
    let chart = echarts.getInstanceByDom(element);

    if (!chart) {
        chart = echarts.init(element, isDarkMode ? "dark" : null, { renderer: "svg" });

        const observer = new ResizeObserver(() => {
            chart.resize();
            fitLabels(chart);
        });
        observer.observe(element);
        observers.set(element, observer);

        if (dotNetRef)
            chart.on("click", p => dotNetRef.invokeMethodAsync("OnChartClick", p.dataIndex));
    }

    const prepared = prepare(option);
    prepared.backgroundColor = "transparent";
    chart.setOption(prepared, true);
    fitLabels(chart);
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
    let changed = false;

    const series = option.series.map(s => {
        if (s.type !== "bar")
            return {};

        const overlap = s.barGap === "-100%";
        const fallback = overlap ? { show: false } : { position: "right" };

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
