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

        const observer = new ResizeObserver(() => chart.resize());
        observer.observe(element);
        observers.set(element, observer);

        if (dotNetRef)
            chart.on("click", p => dotNetRef.invokeMethodAsync("OnChartClick", p.dataIndex));
    }

    const prepared = prepare(option);
    prepared.backgroundColor = "transparent";
    chart.setOption(prepared, true);
}

export function dispose(element) {
    observers.get(element)?.disconnect();
    observers.delete(element);
    echarts.getInstanceByDom(element)?.dispose();
}
