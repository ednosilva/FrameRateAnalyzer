# FrameRateAnalyzer

Ferramenta para comparar o desempenho de configurações de hardware (CPU, GPU e memória) em jogos, a partir de capturas de frametimes do [CapFrameX](https://www.capframex.com/).

Você carrega os arquivos `.json` exportados pelo CapFrameX. A ferramenta calcula, para cada captura, o FPS médio e as médias dos piores 10%, 1% e 0,1% dos frames. Depois junta os jogos de cada hardware numa média geométrica e mostra quanto cada configuração rende em relação à melhor.

A interface é um site em Blazor WebAssembly. Ele roda inteiro no navegador, então os arquivos não são enviados para nenhum servidor.

## Funcionalidades

- Leitura de vários arquivos JSON do CapFrameX de uma vez (até 100 por seleção, 20 MB cada).
- Tabela com uma linha por captura: jogo, configuração gráfica, CPU, GPU, memória, número de runs, variação entre runs e FPS (médio, 10% low, 1% low e 0,1% low). A tabela pode ser agrupada por coluna.
- Aviso quando as runs de uma mesma captura diferem mais de 10% no FPS médio. A linha fica destacada, porque isso costuma indicar capturas de resoluções ou configurações diferentes misturadas.
- Gráfico com as médias geométricas de cada hardware, considerando só os jogos testados em todos eles.
- Dois índices de desempenho, um com as quatro métricas e outro só com o FPS médio e o 1% low (veja [Índice de desempenho](#índice-de-desempenho)). Dá para usar um deles ou os dois juntos, para compará-los.
- Gráfico com o valor de cada índice por hardware, e gráfico de desempenho relativo com uma série por índice. A referência inicial é o hardware mais rápido; clicar numa barra torna aquele hardware a referência de todas as séries.
- Um gráfico por teste (jogo + configuração gráfica + resolução).
- Página em duas abas: **Files**, com os arquivos carregados, e **Analysis**, com filtros, gráficos e relatório.
- Filtros de seleção múltipla por jogo e por configuração gráfica, aplicados aos gráficos, à média geral e ao relatório.
- Botão **Report Performance**, que copia para a área de transferência um relatório separado por `;`, pronto para colar numa planilha.
- Arquivos inválidos (JSON quebrado, JSON que não é do CapFrameX, captura sem frametimes) são recusados com uma mensagem, e os demais arquivos da seleção são carregados normalmente.

## Como usar

### 1. Gravar as capturas no CapFrameX

A ferramenta usa os metadados que o CapFrameX grava no arquivo para saber o que foi testado e em qual hardware:

| Campo do CapFrameX | Uso na ferramenta |
| --- | --- |
| `Info.GameName` | Nome do jogo. |
| `Info.Comment` | Configuração gráfica do teste (aparece como *Capture Details*). |
| `Info.ResolutionInfo` | Resolução. Costuma vir vazio. |
| `Info.Processor`, `Info.GPU`, `Info.SystemRam` | Identificam o hardware. |
| `Runs[].CaptureData.MsBetweenPresents` | Frametimes de cada run, em milissegundos. |

Para que as comparações funcionem:

- **Use exatamente o mesmo comentário** para o mesmo teste em todos os hardwares, por exemplo `Ultra 1440p`. Comentários diferentes viram testes diferentes, e um teste que não existe em todos os hardwares fica fora da média geral.
- **Coloque a resolução no comentário**, já que o `ResolutionInfo` raramente vem preenchido.
- Arquivos com mesmo jogo, comentário, resolução e hardware são tratados como uma captura só, e as runs deles são somadas. Assim, você pode gravar as runs em arquivos separados.
- O texto de CPU, GPU e memória vem do CapFrameX. Se o texto da memória mudar entre duas capturas (por exemplo, outra frequência), elas contam como hardwares diferentes.

### 2. Carregar e analisar

1. Abra o site e, na aba **Files**, clique em **Load Capture Files**.
2. Selecione os `.json`. Você pode clicar de novo para adicionar mais arquivos; arquivos com o nome de um já carregado são ignorados. Para recomeçar do zero, recarregue a página.
3. Confira a tabela, que mostra tudo o que foi carregado. Linhas destacadas têm runs inconsistentes.
4. Abra a aba **Analysis** (ela fica desabilitada até haver capturas) para ver os gráficos. Se alguns testes ficaram fora da média geral, um aviso acima dos gráficos lista quais foram.
5. Se quiser, use os filtros **Games** e **Graphic Settings** para comparar só alguns jogos ou configurações (por exemplo, todos os testes em `Ultra 1440p`). Os dois aceitam mais de um item; sem nada marcado, valem todos. A média geral e o relatório são recalculados com o que estiver filtrado.
6. Escolha em **Aggregated Frame Rate** entre *All Stats Weighted Geomean*, *Avg and 1% Low Avg Geomean* ou *Both* (o padrão). A fórmula aparece embaixo do seletor. Com *Both*, os gráficos de índice e de desempenho relativo mostram as duas séries lado a lado, e o relatório traz as colunas dos dois; a ordem dos hardwares e a referência inicial seguem o *All Stats Weighted Geomean*.
7. Clique em **Report Performance** para copiar o relatório.

Os rótulos dos gráficos e do relatório mostram só as peças que variam entre as capturas. Se apenas a GPU muda, aparece só a GPU; se CPU e memória mudam, aparecem as duas.

## Como as métricas são calculadas

| Nível | Cálculo | Código |
| --- | --- | --- |
| **Run** | Os frametimes são ordenados do pior para o melhor. **Avg** é `1000 / média de todos os frametimes`. **X% low** é `1000 / média dos piores X% frametimes`, para 10%, 1% e 0,1%. É a média dos piores frames, não um percentil. | [FrameCaptureRun.cs](FrameRateAnalyzer/Domain/FrameCaptureRun.cs) |
| **Captura** (jogo + configuração + resolução + hardware) | Média aritmética de cada métrica entre as runs. A variação entre runs (*Runs Spread*) é `maior Avg / menor Avg − 1`. Acima de 10%, a captura é marcada como inconsistente. | [FrameRateCapture.cs](FrameRateAnalyzer/Domain/FrameRateCapture.cs) |
| **Hardware** (CPU + GPU + memória) | Média geométrica de cada métrica entre as capturas daquele hardware, usando só os testes feitos em todos os hardwares carregados. | [FrameRateCaptureGroup.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroup.cs), [FrameRateCaptureGroupFactory.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroupFactory.cs) |
| **Índice de desempenho** | Média geométrica ponderada das métricas do hardware, com os pesos do índice escolhido (abaixo). É usado para ordenar os resultados e para escolher a referência. | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) (`AggregatedFrameRate`), [AggregatedFrameRateWeights.cs](FrameRateAnalyzer/Domain/AggregatedFrameRateWeights.cs) |
| **Desempenho relativo** | Razão de cada métrica em relação à referência (1,000 = igual à referência). O índice relativo é a razão entre o índice do hardware e o da referência. | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) |

A média geométrica faz cada jogo pesar o mesmo na média geral, mesmo que um rode a 300 FPS e outro a 60.

Uma run com 500 frames ou menos não tem frames suficientes para o 0,1% low, que fica como `NaN`. Esse `NaN` se propaga para a média da captura e para a do hardware, então capture por tempo suficiente. O índice *Avg and 1% Low Avg Geomean* não usa o 0,1% low e por isso não é afetado.

### Índice de desempenho

| Índice | Fórmula | Quando usar |
| --- | --- | --- |
| **All Stats Weighted Geomean** (padrão) | `(Avg⁴ · 10%low³ · 1%low² · 0,1%low)^(1/10)` | Visão completa, com o FPS médio pesando mais e os lows mais extremos pesando menos. |
| **Avg and 1% Low Avg Geomean** | `√(Avg · 1%low)` | Índice mais simples, com média e fluidez com o mesmo peso. Não depende do 0,1% low, que é a métrica mais ruidosa. |

O cálculo é `FrameRateStats.AggregatedFrameRate(pesos)`, que usa a média geométrica ponderada de `Statistics`. Métricas com peso zero ficam fora do cálculo. Para criar outro índice, basta adicionar uma instância em `AggregatedFrameRateWeights` e incluí-la em `AggregatedFrameRateWeights.All`.

### Relatório (Report Performance)

O relatório tem uma linha por hardware, ordenadas pelo índice escolhido (com *Both*, pelo *All Stats Weighted Geomean*), e a referência é o hardware com o maior valor nesse índice. As colunas são:

1. `Model`: as peças que variam entre os hardwares.
2. `Relative Performance (<índice>)` e `Aggregated Frame Rate (<índice>)`, para cada índice escolhido: o índice relativo à referência (3 casas decimais) e o valor do índice em FPS.
3. `Relative Avg`, `Relative 10% Low Avg`, `Relative 1% Low Avg`, `Relative 0.1% Low Avg`: razões com 3 casas decimais.
4. `Avg Geomean`, `10% low Avg Geomean`, `1% Low Avg Geomean`, `0.1% Low Avg Geomean`: médias geométricas em FPS.
5. Para cada teste, quatro colunas com os FPS daquele teste. Ficam vazias se o hardware não tiver esse teste.

Os números são formatados na cultura atual, e o separador é `;`.

## Estrutura da solução

| Projeto | Pasta | Descrição |
| --- | --- | --- |
| `FrameRateAnalyzer` | [FrameRateAnalyzer/](FrameRateAnalyzer/) | Biblioteca (.NET 11) com o domínio e a leitura dos arquivos. Não depende de interface. |
| `FrameRateAnalyzer.Website` | [FrameRateAnalyzer.Website/](FrameRateAnalyzer.Website/) | Site em Blazor WebAssembly (.NET 11), com [MudBlazor](https://mudblazor.com/) e [Blazor-ApexCharts](https://github.com/apexcharts/Blazor-ApexCharts). |

```text
FrameRateAnalyzer/
├── Domain/
│   ├── FrameCaptureRun.cs              # uma run: frametimes → FPS e lows
│   ├── FrameRateCapture.cs             # runs de um teste num hardware
│   ├── FrameRateCaptureGroup.cs        # capturas de um hardware (média geométrica)
│   ├── FrameRateCaptureGroupFactory.cs # agrupa por hardware, acha os testes comuns, monta rótulos
│   ├── FrameRateStats.cs               # Avg/10%/1%/0,1% low e desempenho relativo
│   ├── AggregatedFrameRateWeights.cs   # pesos de cada índice de desempenho
│   ├── FrameRateBenchmarkResult.cs     # rótulo + estatísticas usados pelos gráficos
│   ├── IFrameRateBenchmarkResult.cs
│   └── Statistics.cs                   # média geométrica (simples e ponderada)
└── Infrastructure/
    ├── CapFrameXData.cs                # modelo do JSON do CapFrameX
    ├── FrameRateCaptureReader.cs       # lê o JSON e monta as capturas
    └── AggregatePerformanceReporter.cs # gera o relatório

FrameRateAnalyzer.Website/
├── Pages/
│   ├── Home.razor                      # página única, abas Files (upload e tabela) e Analysis (filtros, gráficos e relatório)
│   ├── FrameRateChart.razor            # barras Avg/10%/1%/0,1% low
│   ├── AggregatedFrameRateChart.razor  # valor de cada índice por hardware
│   └── RelativePerformanceChart.razor  # desempenho relativo por índice (clique muda a referência)
└── Layout/MainLayout.razor             # tema MudBlazor
```

## Compilar e executar

Pré-requisitos:

- [.NET SDK 11](https://dotnet.microsoft.com/download) ou mais recente (os projetos usam `net11.0`). Compila em Windows, Linux ou macOS.

Compilar tudo:

```powershell
dotnet build FrameRateAnalyzer.sln
```

Rodar o site em modo de desenvolvimento (abre em `http://localhost:5102`; o perfil `https` usa `https://localhost:7039`):

```powershell
dotnet run --project FrameRateAnalyzer.Website
```

Publicar o site. O resultado é um conjunto de arquivos estáticos que pode ser hospedado em qualquer servidor de arquivos estáticos:

```powershell
dotnet publish FrameRateAnalyzer.Website -c Release
```

## Estado atual

- **Pendente: dados do sistema de cada captura.** O JSON do CapFrameX traz placa-mãe, sistema operacional, driver da GPU, API, ReBAR, HAGS, Game Mode, modo de apresentação e resolução, mas o site ainda não mostra esses dados. A ideia é exibi-los ao clicar numa linha da tabela, como fazia a aba *System* do antigo app desktop.
- **Testes automatizados:** não há projeto de testes.
