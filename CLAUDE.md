# CLAUDE.md

Guia para trabalhar neste repositório. A visão geral do produto e das métricas está no [README.md](README.md).

## Comandos

```powershell
dotnet build FrameRateAnalyzer.sln                    # compila tudo (SDK .NET 11 ou mais recente)
dotnet run --project FrameRateAnalyzer.Website        # site em http://localhost:5102
dotnet publish FrameRateAnalyzer.Website -c Release   # site estático
dotnet test FrameRateAnalyzer.Tests                   # testes xUnit da biblioteca
```

O build passa sem erros e sem avisos; mantenha assim. Os testes (`FrameRateAnalyzer.Tests`, xUnit) cobrem só a biblioteca: um arquivo por classe, com valores calculados à mão (`TestData` monta runs de frametimes constantes). O site não tem testes automatizados; confira mudanças de tela no navegador.

## Arquitetura

O fluxo de dados está todo na biblioteca `FrameRateAnalyzer`; o site só chama a biblioteca e exibe o resultado. Existiu um app WinForms (`FrameRateAnalyzer.Desktop`), removido por ser incompleto; o site é a única interface.

1. `FrameRateCaptureReader.ReadFile` desserializa o JSON do CapFrameX para `CapFrameXData` e recusa, com `InvalidOperationException`, arquivos sem `Info` ou sem runs válidas (hash e frametimes).
2. `CaptureFileSet` guarda os arquivos carregados. `Add` ignora, com aviso (`CaptureFileMessage`), nomes já carregados e arquivos cujas runs já foram todas carregadas (o mesmo arquivo com outro nome), avisa das runs repetidas num arquivo com runs novas e das capturas que ficaram inconsistentes, e só aceita os arquivos se a montagem das capturas der certo. `Remove` tira os arquivos de uma captura; `GetFiles` devolve os arquivos de onde ela veio (usado nos dados do sistema).
3. `FrameRateCaptureReader.GetFrameRateCaptures` agrupa os arquivos por (GameName, ResolutionInfo, Comment, Processor, GPU, SystemRam), junta as runs de cada grupo num `FrameRateCapture` e tira "AMD"/"Intel" do nome da CPU e "NVIDIA"/"GeForce"/"AMD"/"Radeon" do nome da GPU. Cada `Hash` de run conta uma vez só, no primeiro arquivo da lista que o tem, mesmo entre grupos diferentes; `CaptureFileSet` usa a mesma regra para saber o "dono" de cada run.
4. `FrameCaptureRun` calcula Avg e 10%/1%/0,1% low de uma run (média dos piores X% frametimes, convertida para FPS) e quantos frames entram em cada low (`LowFrameCount`).
5. `FrameRateCapture` tira a média aritmética das runs e calcula `RunsAverageSpread` e `HasInconsistentRuns` (limite em `MaxRunsAverageSpread` = 10%), além de `HasUnreliableOnePercentLow`/`HasUnreliableZeroPointOnePercentLow` (run mais curta com menos de `FrameCaptureRun.MinReliableLowFrameCount` = 10 frames no low).
6. `FrameRateCaptureGroupFactory.Create` mantém só os `GameContext` testados em todos os hardwares e agrupa por `Cpu|Gpu|Memory`. Se não houver nenhum teste em comum, lança `InvalidOperationException`.
7. `FrameRateCaptureGroup` calcula a média geométrica das capturas. `RelativeAggregatedFrameRateByGame` dá o FPS agregado de cada teste relativo à referência no mesmo teste; sem NaN, a média geométrica desses valores é igual à razão dos FPS agregados dos grupos (há teste disso).
8. `FrameRateStats.AggregatedFrameRate(AggregatedFrameRateWeights)` é o FPS agregado (o "índice de desempenho" da interface): a média geométrica ponderada das métricas, calculada por `Statistics.WeightedGeometricMean`, que ignora valores de peso zero. `Statistics.GeometricMean` é o caso de pesos iguais. `AggregatedFrameRateWeights` só guarda nome, fórmula e pesos; há dois prontos, `AllStats` (Avg 4, 10% low 3, 1% low 2, 0,1% low 1) e `AverageAndOnePercentLow` (Avg 1, 1% low 1), listados em `AggregatedFrameRateWeights.All`. `FrameRateStats.RelativePerformance` divide cada métrica pela da referência, e o agregado das razões é igual à razão dos agregados.
9. `FrameRateCaptureGroupFactory.BenchmarkedPartsSelector` escolhe quais peças (CPU/GPU/memória) entram nos rótulos: só as que variam.
10. `AggregatePerformanceReporter.CreateRows` monta o relatório em linhas, com as colunas de cada conjunto de pesos recebido e ordenado pelo primeiro; `ReportPerformance` o transforma em CSV. `CaptureCsvExporter` faz o mesmo para a tabela de capturas. Os dois passam por `CsvWriter`, que põe aspas nos campos com delimitador, aspas ou quebra de linha.

`GameContext` (`"{GameName} {CaptureDetails}"`, mais `" ({Resolution})"` se houver resolução) identifica um teste independentemente do hardware. É a chave usada para comparar hardwares.

### Site

- [Pages/Home.razor](FrameRateAnalyzer.Website/Pages/Home.razor) só tem as duas abas (`MudTabs`): `FilesTab` e `AnalysisTab`, em [Components/](FrameRateAnalyzer.Website/Components/). O `MudTabs` só renderiza a aba visível, então os gráficos são recriados ao voltar para Analysis; isso evita que o ApexCharts seja desenhado com largura zero numa aba escondida.
- Como a aba escondida é destruída, o estado não pode ficar nela: fica em [Services/CaptureSession.cs](FrameRateAnalyzer.Website/Services/CaptureSession.cs), registrado como scoped em `Program.cs`. Ele tem o `CaptureFileSet`, os filtros (`SelectedGames`/`SelectedGameSettings`, vazio = todos), a agregação escolhida (`AggregationOption`, um conjunto de pesos ou os dois; o primeiro define a ordem, a referência inicial e a tabela por jogo) e os resultados derivados (`Captures`, `CaptureGroups`, `ExcludedGameContexts`, `GroupingError` etc.). Toda mudança passa por um método do serviço, que recalcula tudo, incrementa `Version` e dispara `Changed` (o `Home` ouve para habilitar ou desabilitar a aba Analysis).
- `FilesTab`: upload, tabela (`MudDataGrid` com `HierarchyColumn`; a linha expandida mostra `CaptureSystemInfo`, os dados do sistema dos arquivos da captura, destacando colunas que diferem), remoção por captura ou de todas (com confirmação), exportação CSV.
- `AnalysisTab`: filtros, seletor de agregação, avisos (sem teste em comum, testes excluídos, lows pouco confiáveis), gráficos, `GamePerformanceTable` e o relatório (copiar ou baixar).
- Os gráficos são componentes ApexCharts que recebem `IList<FrameRateBenchmarkResult>` (rótulo + `FrameRateStats`).
- Downloads usam `Download.SaveCsvAsync`, que chama `window.downloadFile` (definido no `index.html`) com UTF-8 com BOM.
- **Tema:** [Services/ThemeState.cs](FrameRateAnalyzer.Website/Services/ThemeState.cs) guarda a escolha (`ThemePreference`: System, Light ou Dark, salva no `localStorage`) e o tema do sistema. O `MainLayout` lê o tema do sistema depois da primeira renderização, acompanha as mudanças (`WatchSystemDarkModeAsync`) e passa `IsDarkMode` ao `MudThemeProvider`, que tem `PaletteLight` e `PaletteDark`. O seletor fica no `Header` do `MudTabs`, em `Home.razor`.

## Nomes

O padrão é **`FrameRateAnalyzer`**, com "FrameRate" em CamelCase e "Analyzer" com "y", em pastas, arquivos, projetos, namespaces e classes:

- Projetos e pastas: `FrameRateAnalyzer`, `FrameRateAnalyzer.Website` e `FrameRateAnalyzer.Tests`. Cada `.csproj` tem o mesmo nome da pasta.
- Namespaces: `FrameRateAnalyzer.Domain`, `FrameRateAnalyzer.Infrastructure`, `FrameRateAnalyzer.Website` (com `.Components`, `.Services`, `.Pages` e `.Layout`) e `FrameRateAnalyzer.Tests`.
- Classes: `FrameRateCapture`, `FrameRateStats` etc. (nunca `Framerate…`).
- O nome do arquivo `.csproj` precisa bater exatamente, inclusive em maiúsculas, com o que a solução e os `ProjectReference` usam. O MSBuild tira dele o namespace raiz e o nome do CSS isolado (`FrameRateAnalyzer.Website.styles.css`, referenciado no `index.html`).
- Só o repositório no GitHub e a pasta local do workspace continuam com o nome antigo (`FramerateAnalizer`).
- Ao renomear arquivos, use `git mv`: o repositório tem `core.ignorecase = true`, e uma renomeação feita só no disco que mude apenas maiúsculas não chega ao git (quebraria builds em Linux).

## Convenções

- Comentários XML, mensagens de exceção, notificações (Snackbar) e alertas em português. Os textos fixos da interface (botões, colunas, títulos de gráficos e diálogos) estão em inglês.
- O código mistura namespace com escopo de arquivo (`namespace X;`) e com chaves; siga o estilo do arquivo que estiver editando.
- A UI do site usa componentes MudBlazor; as paletas ficam em [MainLayout.razor](FrameRateAnalyzer.Website/Layout/MainLayout.razor). Os usings comuns dos componentes estão em `_Imports.razor`.
- Cores precisam funcionar nos dois temas. Use as variáveis do MudBlazor (`var(--mud-palette-…)`), nunca cores fixas; para destaques, misture com `color-mix` (veja `WarningHighlight`), porque `warning-lighten` e `warning-darken` só ficam legíveis num dos temas. Nos gráficos, as cores vêm de `ChartTheme`, e cada gráfico chama `ChartTheme.Apply`.
- Os valores numéricos da tabela do site usam `CultureInfo.InvariantCulture`; o relatório e os CSVs usam a cultura atual, com `;` como delimitador (o Excel em português abre direto em colunas).
- `CapFrameXData` é o modelo do JSON e tem tudo anulável, porque qualquer campo pode faltar no arquivo. Depois de `ReadFile`, `Info` e pelo menos uma run válida existem.

## Problemas conhecidos e cuidados

- **Versões do .NET:** os projetos usam `net11.0`, e os pacotes `Microsoft.AspNetCore.Components.WebAssembly` e `.DevServer` ficam numa versão exata da mesma linha (11.0.x), atualizada junto com o framework. Não use versão flutuante como `Version="11"`: o NuGet resolve a mais baixa (11.0.0), não a mais recente. Foi assim que, no .NET 9, o projeto ficou preso à 9.0.0, que tentava carregar `_framework/blazor-hotreload.js`, arquivo que o SDK novo não gera mais, e o site quebrava ao subir pelo Visual Studio. As bibliotecas de interface estão em MudBlazor 9, MudBlazor.ThemeManager 4 e Blazor-ApexCharts 8.
- **MudBlazor 9:** o botão de upload usa `CustomContent` (o antigo `ActivatorContent` foi removido) e chama `OpenFilePickerAsync` do próprio `MudFileUpload`; o `SelectedTemplate` vazio impede a lista de chips com os arquivos escolhidos, que é o padrão do v9. No `MudTabs`, o padding dos painéis é `TabPanelsClass` (o `PanelClass` do v8 foi removido). O analisador do MudBlazor (avisos `MUD0002`) aponta parâmetros removidos, que de outro modo são ignorados em silêncio.
- **Hot reload:** o `index.html` não deve referenciar `aspnetcore-browser-refresh.js`; o Visual Studio e o `dotnet watch` injetam esse script sozinhos, e no site publicado ele não existe. Ao rodar com `dotnet run`, sem hot reload, o 404 de `hot-reload-settings.json` no console é esperado.
- **Gráficos:** os componentes montam `options` só em `OnInitialized`. Por isso `AnalysisTab` põe `@key` (`ChartKey`, com `Session.Version` e o tema) nos gráficos e na tabela por jogo, para recriá-los quando os dados, os filtros, a agregação ou o tema mudam. Mantenha isso ao mexer nos gráficos.
- **Arredondamento:** a quantidade de frames de cada low (`FrameCaptureRun.LowFrameCount`) usa `MidpointRounding.AwayFromZero` (meio frame para cima), não o padrão do .NET (`ToEven`), que fazia 2500 frames terem 2 frames no 0,1% low e 1500 também 2.
- **NaN é um valor válido:** o 0,1% low de uma run com menos de 500 frames é `NaN`, e isso chega às médias e ao FPS agregado *All Stats*. Por isso `FrameRateStats` valida com `value < 0`, e não com `ArgumentOutOfRangeException.ThrowIfNegative`, que recusa `NaN` (olha o bit de sinal). Nos gráficos, converta com `ChartValues.ToDecimal` (`NaN` vira `null`, barra vazia), nunca com `(decimal)`, que lança `OverflowException`; limites de eixo usam `ChartValues.FiniteMax`, porque o System.Text.Json não serializa `NaN`.
- **`.github/workflows/`** existe, mas está vazia.
