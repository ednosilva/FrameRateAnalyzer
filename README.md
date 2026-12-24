# FrameRateAnalyzer

Ferramenta para comparar o desempenho de configurações de hardware (CPU, GPU e memória) em jogos, a partir de capturas de frametimes do [CapFrameX](https://www.capframex.com/).

Você carrega os arquivos `.json` exportados pelo CapFrameX. A ferramenta calcula, para cada captura, o FPS médio e as médias dos piores 10%, 1% e 0,1% dos frames. Depois junta os jogos de cada hardware numa média geométrica e mostra quanto cada configuração rende em relação à melhor.

A interface é um site em Blazor WebAssembly. Ele roda inteiro no navegador, então os arquivos não são enviados para nenhum servidor.

## Funcionalidades

- Leitura de vários arquivos JSON do CapFrameX de uma vez (até 100 por seleção, 20 MB cada).
- Capturas de exemplo, para experimentar sem ter as suas: **Try with sample data**, na tela Files vazia, carrega dois jogos em seis configurações de memória e abre a tela Analysis. O mesmo conjunto pode ser baixado em [capframex-samples.zip](FrameRateAnalyzer.Website/wwwroot/samples/capframex-samples.zip).
- Tabela com uma linha por captura: jogo, configuração gráfica, CPU, GPU, memória, número de runs, variação entre runs, FPS (médio, 10% low, 1% low e 0,1% low) e quantos frames entram no 0,1% low. A tabela pode ser agrupada por coluna.
- Dados do sistema de cada captura: expandir a linha mostra os arquivos dela, com placa-mãe, sistema operacional, driver da GPU, API, ReBAR, HAGS, Game Mode, modo de apresentação, resolução e versão do CapFrameX. As colunas em que os arquivos discordam (por exemplo, drivers diferentes) ficam destacadas.
- Remoção de capturas, uma a uma (remove os arquivos dela) ou todas de uma vez, sem recarregar a página.
- Exportação da tabela de capturas em CSV (**Export CSV**).
- Aviso quando as runs de uma mesma captura diferem mais de 10% no FPS médio. A linha fica destacada, porque isso costuma indicar capturas de resoluções ou configurações diferentes misturadas.
- Aviso quando um low é calculado com poucos frames (veja [Lows pouco confiáveis](#lows-pouco-confiáveis)). O valor aparece em itálico na tabela, e a aba Analysis diz quais capturas são afetadas.
- Gráfico com as médias geométricas de cada hardware, considerando só os jogos testados em todos eles.
- Quatro índices de desempenho, que combinam as métricas com pesos diferentes (veja [Índice de desempenho](#índice-de-desempenho)). Dá para usar um deles ou todos juntos, para compará-los.
- Resumo no topo da aba Analysis: o hardware mais rápido no primeiro índice marcado e a diferença para os outros.
- Gráfico com o valor de cada índice por hardware, e gráfico de desempenho relativo com uma série por índice. A referência inicial é o hardware mais rápido; clicar numa barra, ou escolher no menu com o nome da referência, torna aquele hardware a referência de todas as séries.
- Tabela de desempenho relativo por jogo (*Relative performance by game*): para cada teste comum, o índice de cada hardware dividido pelo da referência no mesmo teste, em verde quando é mais rápido e em vermelho quando é mais lento. Mostra em quais jogos um hardware ganha ou perde, o que a média geral esconde. A última linha é o resultado geral, que é a média geométrica da coluna. A referência e o índice (um dos marcados em *Aggregation Formulas*) são escolhidos em seletores da própria tabela, e passar o mouse numa célula mostra o índice em FPS.
- Um gráfico por teste (jogo + configuração gráfica + resolução).
- Duas telas, escolhidas na barra do topo: **Files**, com os arquivos carregados, e **Analysis**, com filtros, gráficos e relatório.
- Tema claro ou escuro. Por padrão, o site segue o tema do sistema; o botão no canto direito da barra do topo permite fixar *Light* ou *Dark*, e a escolha fica salva no navegador.
- Filtros de seleção múltipla por jogo e por configuração gráfica, aplicados aos gráficos, à média geral e ao relatório.
- Botão **Copy report**, que copia para a área de transferência um relatório separado por `;`, pronto para colar numa planilha, e botão ao lado para baixar o mesmo relatório em CSV.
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

1. Abra o site e, na tela **Files**, arraste os `.json` para a página ou clique em **Choose files** (depois da primeira carga, **Load files**).
2. Você pode adicionar mais arquivos a qualquer momento, arrastando ou pelo botão; arquivos com o nome de um já carregado são ignorados. Runs repetidas também (cada run do CapFrameX tem um hash): um arquivo cujas runs já foram todas carregadas, mesmo com outro nome, é ignorado com um aviso, e as runs repetidas de um arquivo que traz também runs novas ficam fora da média.
3. Confira a tabela, que mostra tudo o que foi carregado, agrupado por teste. Linhas destacadas, com um ponto amarelo no *Runs spread*, têm runs inconsistentes; valores em itálico são lows com poucos frames. Expanda uma linha (seta à esquerda) para ver os dados do sistema dos arquivos dela. O ícone de lixeira remove a captura, e **Remove all** remove todas. **Export CSV** baixa a tabela.
4. Abra a tela **Analysis** (ela fica desabilitada até haver capturas) para ver o resumo e os gráficos. Avisos no topo, de uma linha (com o detalhe em *Details*), listam os testes que ficaram fora da média geral e as capturas com lows pouco confiáveis. Abaixo deles há duas seções: **Overall**, com os índices gerais, e **By game**, com as métricas e o desempenho teste a teste.
5. Se quiser, use os filtros **Games** e **Graphic settings** para comparar só alguns jogos ou configurações (por exemplo, todos os testes em `Ultra 1440p`). Os dois aceitam mais de um item; sem nada marcado, valem todos. A média geral e o relatório são recalculados com o que estiver filtrado.
6. Na seção **Overall**, marque em **Aggregation formulas** um ou mais índices (o padrão é só o *Avg and 1% Low Weighted Geomean*; pelo menos um fica sempre marcado). As fórmulas aparecem embaixo do título do gráfico *Aggregated frame rate*. Com mais de um, os gráficos de índice e de desempenho relativo mostram uma série por índice lado a lado, cada índice sempre com a mesma cor, e o relatório traz as colunas de todos; a ordem dos hardwares e a referência inicial seguem o primeiro marcado, na ordem da lista. Na seção **By game**, os gráficos *Frame rate geomean* e de cada teste mostram só as métricas que entram em alguma das fórmulas marcadas, com os hardwares em ordem de FPS agregado (o do próprio teste, nos gráficos de cada teste), e os botões à direita do título escolhem como elas aparecem: *Side by side* põe uma barra para cada métrica; *Overlapped* (padrão) põe as métricas numa barra só por hardware, com o Avg como a barra inteira e cada low por cima, do maior para o menor.
7. Clique em **Copy report** para copiar o relatório, ou no botão de download ao lado para baixá-lo em CSV.

Os filtros e a fórmula escolhida continuam valendo ao voltar para a tela Files e carregar ou remover arquivos.

Os rótulos dos gráficos e do relatório mostram só as peças que variam entre as capturas. Se apenas a GPU muda, aparece só a GPU; se CPU e memória mudam, aparecem as duas.

## Como as métricas são calculadas

| Nível | Cálculo | Código |
| --- | --- | --- |
| **Run** | Os frametimes são ordenados do pior para o melhor. **Avg** é `1000 / média de todos os frametimes`. **X% low** é `1000 / média dos piores X% frametimes`, para 10%, 1% e 0,1%. É a média dos piores frames, não um percentil. A quantidade de frames é arredondada com meio frame para cima (2500 frames → 3 frames no 0,1% low). | [FrameCaptureRun.cs](FrameRateAnalyzer/Domain/FrameCaptureRun.cs) |
| **Captura** (jogo + configuração + resolução + hardware) | Média aritmética de cada métrica entre as runs. A variação entre runs (*Runs Spread*) é `maior Avg / menor Avg − 1`. Acima de 10%, a captura é marcada como inconsistente. | [FrameRateCapture.cs](FrameRateAnalyzer/Domain/FrameRateCapture.cs) |
| **Hardware** (CPU + GPU + memória) | Média geométrica de cada métrica entre as capturas daquele hardware, usando só os testes feitos em todos os hardwares carregados. | [FrameRateCaptureGroup.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroup.cs), [FrameRateCaptureGroupFactory.cs](FrameRateAnalyzer/Domain/FrameRateCaptureGroupFactory.cs) |
| **Índice de desempenho** | Média geométrica ponderada das métricas do hardware, com os pesos do índice escolhido (abaixo). É usado para ordenar os resultados e para escolher a referência. | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) (`AggregatedFrameRate`), [AggregatedFrameRateWeights.cs](FrameRateAnalyzer/Domain/AggregatedFrameRateWeights.cs) |
| **Desempenho relativo** | Razão de cada métrica em relação à referência (1,000 = igual à referência). O índice relativo é a razão entre o índice do hardware e o da referência. | [FrameRateStats.cs](FrameRateAnalyzer/Domain/FrameRateStats.cs) |

A média geométrica faz cada jogo pesar o mesmo na média geral, mesmo que um rode a 300 FPS e outro a 60.

Uma run com menos de 500 frames não tem frames suficientes para o 0,1% low, que fica como `NaN`. Esse `NaN` se propaga para a média da captura e para a do hardware, então capture por tempo suficiente. Os índices *Avg and 1% Low Weighted Geomean* e *Avg, 10% and 1% Low Weighted Geomean* não usam o 0,1% low e por isso não são afetados. Nos gráficos, um valor `NaN` fica sem barra; no relatório, aparece como `NaN`; no CSV da tabela, fica vazio.

### Lows pouco confiáveis

Um low é a média de poucos frames quando a run é curta: o 0,1% low de uma run com 2000 frames (20 s a 100 FPS) é a média de só 2 frames, e um único engasgo muda bastante o valor. A ferramenta considera um low pouco confiável quando alguma run da captura tem menos de 10 frames nele (`FrameCaptureRun.MinReliableLowFrameCount`), ou seja:

| Low | Frames por run para ser confiável |
| --- | --- |
| 1% low | 950 ou mais |
| 0,1% low | 9500 ou mais (cerca de 95 s a 100 FPS) |

Esses valores aparecem em itálico na tabela, a coluna *0.1% frames* mostra quantos frames a run mais curta usa, e a aba Analysis avisa quais capturas dos gráficos são afetadas. O 0,1% low responde por 14% dos pesos no *All Stats Weighted Geomean* e por 19% no *Avg, 1% and 0.1% Low Weighted Geomean*; se ele não for confiável, prefira um índice que não o usa ou grave runs mais longas.

### Índice de desempenho

| Índice | Fórmula | Quando usar |
| --- | --- | --- |
Todos os índices usam os mesmos pesos para cada métrica e só diferem em quais métricas incluem. O peso é `√2^(log₁₀ do percentil)`, contando a média como 100%: Avg 2, 10% low √2 (≈ 1,41), 1% low 1 e 0,1% low √½ (≈ 0,71). Cada década a menos no percentil divide o peso por √2, então os lows mais extremos, que são também os mais ruidosos, pesam menos. Como os pesos não mudam de um índice para outro, a diferença entre dois índices mostra só o efeito de incluir ou tirar uma métrica.

| Índice | Fórmula | Quando usar |
| --- | --- | --- |
| **Avg and 1% Low Weighted Geomean** (padrão) | `(Avg² · 1%low)^(1/3)` | Índice mais simples, com a média pesando o dobro do 1% low. Não depende do 0,1% low, que é a métrica mais ruidosa. |
| **Avg, 10% and 1% Low Weighted Geomean** | `(Avg² · 10%low^√2 · 1%low)^(1/(3 + √2))` | Acrescenta o 10% low, sem o 0,1% low. |
| **Avg, 1% and 0.1% Low Weighted Geomean** | `(Avg² · 1%low · 0,1%low^√½)^(1/(3 + √½))` | Acrescenta o 0,1% low, para dar peso aos engasgos raros. |
| **All Stats Weighted Geomean** | `(Avg² · 10%low^√2 · 1%low · 0,1%low^√½)^(1/(3 + √2 + √½))` | Visão completa, com as quatro métricas (Avg 39%, 10% low 28%, 1% low 20%, 0,1% low 14% dos pesos). |

O cálculo é `FrameRateStats.AggregatedFrameRate(pesos)`, que usa a média geométrica ponderada de `Statistics`. Métricas com peso zero ficam fora do cálculo. Para criar outro índice, basta adicionar uma instância em `AggregatedFrameRateWeights` e incluí-la em `AggregatedFrameRateWeights.All`.

### Relatório (Copy report)

O relatório tem uma linha por hardware, ordenadas pelo índice marcado (com mais de um, pelo primeiro, na ordem da lista), e a referência é o hardware com o maior valor nesse índice. As colunas são:

1. `Model`: as peças que variam entre os hardwares.
2. `Relative Performance (<índice>)` e `Aggregated Frame Rate (<índice>)`, para cada índice escolhido: o índice relativo à referência (3 casas decimais) e o valor do índice em FPS.
3. `Relative Avg`, `Relative 10% Low Avg`, `Relative 1% Low Avg`, `Relative 0.1% Low Avg`: razões com 3 casas decimais.
4. `Avg Geomean`, `10% low Avg Geomean`, `1% Low Avg Geomean`, `0.1% Low Avg Geomean`: médias geométricas em FPS.
5. Para cada teste, quatro colunas com os FPS daquele teste. Ficam vazias se o hardware não tiver esse teste.

Os números são formatados na cultura atual, e o separador é `;`, o que o Excel em português abre direto em colunas. Campos com `;`, aspas ou quebra de linha vão entre aspas, como manda o formato CSV. Os arquivos baixados são UTF-8 com BOM, para o Excel mostrar os acentos certos. O CSV da tabela de capturas segue as mesmas regras.

## Estrutura da solução

| Projeto | Pasta | Descrição |
| --- | --- | --- |
| `FrameRateAnalyzer` | [FrameRateAnalyzer/](FrameRateAnalyzer/) | Biblioteca (.NET 11) com o domínio e a leitura dos arquivos. Não depende de interface. |
| `FrameRateAnalyzer.Website` | [FrameRateAnalyzer.Website/](FrameRateAnalyzer.Website/) | Site em Blazor WebAssembly (.NET 11), com [MudBlazor](https://mudblazor.com/) e gráficos do [Apache ECharts](https://echarts.apache.org/). |
| `FrameRateAnalyzer.Tests` | [FrameRateAnalyzer.Tests/](FrameRateAnalyzer.Tests/) | Testes xUnit da biblioteca: cálculos, agrupamento por hardware, leitura do JSON e relatório. |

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
    ├── CaptureFileSet.cs               # arquivos carregados: repetidos, remoção, arquivos de cada captura
    ├── AggregatePerformanceReporter.cs # gera o relatório
    ├── CaptureCsvExporter.cs           # tabela de capturas para CSV
    └── CsvWriter.cs                    # monta o CSV, com aspas onde precisa

FrameRateAnalyzer.Website/
├── Pages/Home.razor                    # página única: só as abas Files e Analysis
├── Services/
│   ├── CaptureSession.cs               # estado compartilhado pelas abas (arquivos, filtros, agregação, resultados)
│   ├── SampleCaptures.cs               # busca e lê as capturas de exemplo (wwwroot/samples)
│   └── ThemeState.cs                   # tema claro/escuro (System, Light ou Dark)
├── Components/
│   ├── FilesTab.razor                  # upload, tabela, remoção, exportação
│   ├── CaptureSystemInfo.razor         # dados do sistema dos arquivos de uma captura (linha expandida)
│   ├── AnalysisTab.razor               # filtros, avisos, gráficos, tabela por jogo e relatório
│   ├── EChart.razor (+ .razor.js)      # componente genérico do ECharts
│   ├── EChartOptions.cs                # barras horizontais, cores e formatos dos gráficos
│   ├── ChartCard.razor                 # moldura com título dos gráficos
│   ├── RelativePerformanceEChart.razor # desempenho relativo por índice (clique muda a referência)
│   ├── AggregatedFrameRateEChart.razor # valor de cada índice por hardware
│   ├── FrameRateEChart.razor           # barras Avg/10%/1%/0,1% low
│   ├── GamePerformanceTable.razor      # desempenho relativo por jogo, com seletores de índice e referência
│   ├── WarningHighlight.cs             # destaques de aviso que funcionam nos dois temas
│   └── Download.cs                     # baixa CSV pelo navegador
└── Layout/MainLayout.razor             # paletas clara e escura do MudBlazor

FrameRateAnalyzer.Tests/                # um arquivo de testes por classe da biblioteca; TestData.cs monta runs e capturas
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

Rodar os testes:

```powershell
dotnet test FrameRateAnalyzer.Tests
```

Publicar o site. O resultado é um conjunto de arquivos estáticos que pode ser hospedado em qualquer servidor de arquivos estáticos:

```powershell
dotnet publish FrameRateAnalyzer.Website -c Release
```

## Estado atual

- **Testes automatizados:** `FrameRateAnalyzer.Tests` cobre a biblioteca (domínio, leitura do JSON, conjunto de arquivos, CSV e relatório). O site não tem testes automatizados.
- **Sessão:** os arquivos ficam só na memória da página; recarregar o site perde tudo.
