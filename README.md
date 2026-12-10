# FrameRateAnalyzer

Ferramenta para comparar o desempenho de configurações de hardware (CPU, GPU e memória) em jogos, a partir de capturas de frametimes do [CapFrameX](https://www.capframex.com/).

Você carrega os arquivos `.json` exportados pelo CapFrameX. A ferramenta calcula, para cada captura, o FPS médio e as médias dos piores 10%, 1% e 0,1% dos frames. Depois junta os jogos de cada hardware numa média geométrica e mostra quanto cada configuração rende em relação à melhor.

A interface é um site em Blazor WebAssembly. Ele roda inteiro no navegador, então os arquivos não são enviados para nenhum servidor.

## Funcionalidades

- Leitura de vários arquivos JSON do CapFrameX de uma vez (até 100 por seleção, 20 MB cada).
- Tabela com uma linha por captura: jogo, configuração gráfica, CPU, GPU, memória, número de runs, variação entre runs e FPS (médio, 10% low, 1% low e 0,1% low). A tabela pode ser agrupada por coluna.
- Aviso quando as runs de uma mesma captura diferem mais de 10% no FPS médio. A linha fica destacada, porque isso costuma indicar capturas de resoluções ou configurações diferentes misturadas.
- Gráfico com as médias geométricas de cada hardware, considerando só os jogos testados em todos eles.
- Gráfico de desempenho relativo. A referência inicial é o hardware mais rápido; clicar numa barra torna aquele hardware a referência.
- Um gráfico por teste (jogo + configuração gráfica + resolução).
- Filtros por jogo e por configuração gráfica, aplicados à tabela, aos gráficos, à média geral e ao relatório.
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

1. Abra o site e clique em **Load Capture Files**.
2. Selecione os `.json`. Você pode clicar de novo para adicionar mais arquivos; arquivos com o nome de um já carregado são ignorados. Para recomeçar do zero, recarregue a página.
3. Confira a tabela. Linhas destacadas têm runs inconsistentes.
4. Veja os gráficos abaixo da tabela. Se alguns testes ficaram fora da média geral, uma notificação lista quais foram.
5. Se quiser, use os filtros **Game** e **Graphic Settings** para comparar só um jogo ou só uma configuração (por exemplo, todos os testes em `Ultra 1440p`). A média geral e o relatório são recalculados com o que estiver filtrado.
6. Clique em **Report Performance** para copiar o relatório.

Os rótulos dos gráficos e do relatório mostram só as peças que variam entre as capturas. Se apenas a GPU muda, aparece só a GPU; se CPU e memória mudam, aparecem as duas.

## Como as métricas são calculadas

| Nível | Cálculo | Código |
| --- | --- | --- |
| **Run** | Os frametimes são ordenados do pior para o melhor. **Avg** é `1000 / média de todos os frametimes`. **X% low** é `1000 / média dos piores X% frametimes`, para 10%, 1% e 0,1%. É a média dos piores frames, não um percentil. | [FrameCaptureRun.cs](FrameRateAnalyzer/Domain/FrameCaptureRun.cs) |
| **Captura** (jogo + configuração + resolução + hardware) | Média aritmética de cada métrica entre as runs. A variação entre runs (*Runs Spread*) é `maior Avg / menor Avg − 1`. Acima de 10%, a captura é marcada como inconsistente. | [FrameRateCapture.cs](FrameRateAnalyzer/Domain/FrameRateCapture.cs) |
| **Hardware** (CPU + GPU + memória) | Média geométrica de cada métrica entre as capturas daquele hardware, usando só os testes feitos em todos os hardwares carregados. | [FrameRateCaptureGroup.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroup.cs), [FrameRateCaptureGroupFactory.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroupFactory.cs) |
| **FPS agregado** | Média geométrica ponderada das quatro métricas: `(Avg⁴ · 10%low³ · 1%low² · 0,1%low¹)^(1/10)`. É usada para ordenar os resultados e para escolher a referência. | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) |
| **Desempenho relativo** | Razão de cada métrica em relação à referência (1,000 = igual à referência). | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) |

A média geométrica faz cada jogo pesar o mesmo na média geral, mesmo que um rode a 300 FPS e outro a 60.

Uma run com 500 frames ou menos não tem frames suficientes para o 0,1% low, que fica como `NaN`. Esse `NaN` se propaga para a média da captura e para a do hardware, então capture por tempo suficiente.

### Relatório (Report Performance)

O relatório tem uma linha por hardware, ordenadas pelo FPS agregado, e a referência é o hardware mais rápido. As colunas são:

1. `Model`: as peças que variam entre os hardwares.
2. `Relative Avg`, `Relative 10% Low Avg`, `Relative 1% Low Avg`, `Relative 0.1% Low Avg`: razões com 3 casas decimais.
3. `Avg Geomean`, `10% low Avg Geomean`, `1% Low Avg Geomean`, `0.1% Low Avg Geomean`: médias geométricas em FPS.
4. Para cada teste, quatro colunas com os FPS daquele teste. Ficam vazias se o hardware não tiver esse teste.

Os números são formatados na cultura atual, e o separador é `;`.

## Estrutura da solução

| Projeto | Pasta | Descrição |
| --- | --- | --- |
| `FrameRateAnalyzer` | [FrameRateAnalyzer/](FrameRateAnalyzer/) | Biblioteca (.NET 9) com o domínio e a leitura dos arquivos. Não depende de interface. |
| `FrameRateAnalyzer.Website` | [FrameRateAnalyzer.Website/](FrameRateAnalyzer.Website/) | Site em Blazor WebAssembly (.NET 9), com [MudBlazor](https://mudblazor.com/) e [Blazor-ApexCharts](https://github.com/apexcharts/Blazor-ApexCharts). |

```text
FrameRateAnalyzer/
├── Domain/
│   ├── FrameCaptureRun.cs              # uma run: frametimes → FPS e lows
│   ├── FrameRateCapture.cs             # runs de um teste num hardware
│   ├── FrameRateCaptureGroup.cs        # capturas de um hardware (média geométrica)
│   ├── FrameRateCaptureGroupFactory.cs # agrupa por hardware, acha os testes comuns, monta rótulos
│   ├── FrameRateStats.cs               # Avg/10%/1%/0,1% low, FPS agregado e relativo
│   ├── FrameRateBenchmarkResult.cs     # rótulo + estatísticas usados pelos gráficos
│   ├── IFrameRateBenchmarkResult.cs
│   └── Statistics.cs                   # média geométrica
└── Infrastructure/
    ├── CapFrameXData.cs                # modelo do JSON do CapFrameX
    ├── FrameRateCaptureReader.cs       # lê o JSON e monta as capturas
    └── AggregatePerformanceReporter.cs # gera o relatório

FrameRateAnalyzer.Website/
├── Pages/
│   ├── Home.razor                      # página única: upload, tabela, gráficos e relatório
│   ├── FrameRateChart.razor            # barras Avg/10%/1%/0,1% low
│   └── RelativePerformanceChart.razor  # barras de desempenho relativo (clique muda a referência)
└── Layout/MainLayout.razor             # tema MudBlazor
```

## Compilar e executar

Pré-requisitos:

- [.NET SDK 9](https://dotnet.microsoft.com/download) ou mais recente (os projetos usam `net9.0`). Compila em Windows, Linux ou macOS.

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
