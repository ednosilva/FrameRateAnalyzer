# CLAUDE.md

Guia para trabalhar neste repositório. A visão geral do produto e das métricas está no [README.md](README.md).

## Comandos

```powershell
dotnet build FrameRateAnalyzer.sln                    # compila tudo (SDK .NET 11 ou mais recente)
dotnet run --project FrameRateAnalyzer.Website        # site em http://localhost:5102
dotnet publish FrameRateAnalyzer.Website -c Release   # site estático
```

Não há projeto de testes. O build atual passa sem erros, só com avisos de nulabilidade (CS86xx).

## Arquitetura

O fluxo de dados está todo na biblioteca `FrameRateAnalyzer`; o site só chama a biblioteca e exibe o resultado. Existiu um app WinForms (`FrameRateAnalyzer.Desktop`), removido por ser incompleto; o site é a única interface.

1. `FrameRateCaptureReader.ReadFile` desserializa o JSON do CapFrameX para `CapFrameXData`.
2. `FrameRateCaptureReader.GetFrameRateCaptures` agrupa os arquivos por (GameName, ResolutionInfo, Comment, Processor, GPU, SystemRam), junta as runs de cada grupo num `FrameRateCapture` e tira "AMD"/"Intel" do nome da CPU e "NVIDIA"/"GeForce"/"AMD"/"Radeon" do nome da GPU.
3. `FrameCaptureRun` calcula Avg e 10%/1%/0,1% low de uma run (média dos piores X% frametimes, convertida para FPS).
4. `FrameRateCapture` tira a média aritmética das runs e calcula `RunsAverageSpread` e `HasInconsistentRuns` (limite em `MaxRunsAverageSpread` = 10%).
5. `FrameRateCaptureGroupFactory.Create` mantém só os `GameContext` testados em todos os hardwares e agrupa por `Cpu|Gpu|Memory`. Se não houver nenhum teste em comum, lança `InvalidOperationException`.
6. `FrameRateCaptureGroup` calcula a média geométrica das capturas.
7. `FrameRateStats.AggregatedFrameRate(AggregatedFrameRateWeights)` é o FPS agregado (o "índice de desempenho" da interface): a média geométrica ponderada das métricas, calculada por `Statistics.WeightedGeometricMean`, que ignora valores de peso zero. `Statistics.GeometricMean` é o caso de pesos iguais. `AggregatedFrameRateWeights` só guarda nome, fórmula e pesos; há dois prontos, `AllStats` (Avg 4, 10% low 3, 1% low 2, 0,1% low 1) e `AverageAndOnePercentLow` (Avg 1, 1% low 1), listados em `AggregatedFrameRateWeights.All`. No site, o seletor (`AggregationOption` em `Home.razor`) escolhe um conjunto de pesos ou os dois; a lista escolhida é passada a `AggregatedFrameRateChart`, `RelativePerformanceChart` (uma série por conjunto de pesos) e ao relatório, e o primeiro da lista define a ordem e a referência inicial. `FrameRateStats.RelativePerformance` divide cada métrica pela da referência, e o agregado das razões é igual à razão dos agregados.
8. `FrameRateCaptureGroupFactory.BenchmarkedPartsSelector` escolhe quais peças (CPU/GPU/memória) entram nos rótulos: só as que variam.
9. `AggregatePerformanceReporter.ReportPerformance` gera o relatório, com as colunas de cada conjunto de pesos recebido e ordenado pelo primeiro, com delimitador configurável (o site usa `;`).

`GameContext` (`"{GameName} {CaptureDetails}"`, mais `" ({Resolution})"` se houver resolução) identifica um teste independentemente do hardware. É a chave usada para comparar hardwares.

No site, toda a lógica de tela fica em [Home.razor](FrameRateAnalyzer.Website/Pages/Home.razor), dividida em duas abas (`MudTabs`): **Files** (upload e tabela de `AllCaptures`) e **Analysis** (filtros, gráficos e relatório). `AllCaptures` guarda tudo o que foi carregado; `Captures` é o resultado dos filtros de jogo e configuração (seleção múltipla em `selectedGames`/`selectedGameSettings`, vazio = todos), e `ApplyFilters` recalcula a partir dele os grupos, os testes excluídos (`excludedGameContexts`, mostrados num alerta), os gráficos e o relatório. O `MudTabs` só renderiza a aba visível, então os gráficos são recriados ao voltar para Analysis; isso evita que o ApexCharts seja desenhado com largura zero numa aba escondida. `FrameRateCaptureReader.ReadFile` recusa arquivos sem `Info` ou sem runs válidas com `InvalidOperationException`, e a página mostra o erro e segue com os outros arquivos. Os gráficos são componentes ApexCharts que recebem `IList<FrameRateBenchmarkResult>` (rótulo + `FrameRateStats`).

## Nomes

O padrão é **`FrameRateAnalyzer`**, com "FrameRate" em CamelCase e "Analyzer" com "y", em pastas, arquivos, projetos, namespaces e classes:

- Projetos e pastas: `FrameRateAnalyzer` e `FrameRateAnalyzer.Website`. Cada `.csproj` tem o mesmo nome da pasta.
- Namespaces: `FrameRateAnalyzer.Domain`, `FrameRateAnalyzer.Infrastructure` e `FrameRateAnalyzer.Website`.
- Classes: `FrameRateCapture`, `FrameRateStats` etc. (nunca `Framerate…`).
- O nome do arquivo `.csproj` precisa bater exatamente, inclusive em maiúsculas, com o que a solução e os `ProjectReference` usam. O MSBuild tira dele o namespace raiz e o nome do CSS isolado (`FrameRateAnalyzer.Website.styles.css`, referenciado no `index.html`).
- Só o repositório no GitHub e a pasta local do workspace continuam com o nome antigo (`FramerateAnalizer`).
- Ao renomear arquivos, use `git mv`: o repositório tem `core.ignorecase = true`, e uma renomeação feita só no disco que mude apenas maiúsculas não chega ao git (quebraria builds em Linux).

## Convenções

- Comentários XML, mensagens de exceção e notificações (Snackbar) em português. Os textos fixos da interface (botões, colunas e títulos de gráficos) estão em inglês.
- O código mistura namespace com escopo de arquivo (`namespace X;`) e com chaves; siga o estilo do arquivo que estiver editando.
- A UI do site usa componentes MudBlazor; o tema fica em [MainLayout.razor](FrameRateAnalyzer.Website/Layout/MainLayout.razor).
- Os valores numéricos da tabela do site usam `CultureInfo.InvariantCulture`; o relatório usa a cultura atual.

## Código morto e problemas conhecidos

- **Pendente:** mostrar no site os dados do sistema de cada captura (placa-mãe, SO, driver, API, ReBAR, HAGS, Game Mode, modo de apresentação, resolução), que já estão em `CapFrameXData.Info`. `FrameRateCapture` não guarda esses dados, e o `RowClicked` de `Home.razor` está vazio.
- **Versões do .NET:** os projetos usam `net11.0`, e os pacotes `Microsoft.AspNetCore.Components.WebAssembly` e `.DevServer` ficam numa versão exata da mesma linha (11.0.x), atualizada junto com o framework. Não use versão flutuante como `Version="11"`: o NuGet resolve a mais baixa (11.0.0), não a mais recente. Foi assim que, no .NET 9, o projeto ficou preso à 9.0.0, que tentava carregar `_framework/blazor-hotreload.js`, arquivo que o SDK novo não gera mais, e o site quebrava ao subir pelo Visual Studio. As bibliotecas de interface estão em MudBlazor 9, MudBlazor.ThemeManager 4 e Blazor-ApexCharts 8.
- **MudBlazor 9:** o botão de upload usa `CustomContent` (o antigo `ActivatorContent` foi removido) e chama `OpenFilePickerAsync` do próprio `MudFileUpload`; o `SelectedTemplate` vazio impede a lista de chips com os arquivos escolhidos, que é o padrão do v9. No `MudTabs`, o padding dos painéis é `TabPanelsClass` (o `PanelClass` do v8 foi removido). O analisador do MudBlazor (avisos `MUD0002`) aponta parâmetros removidos, que de outro modo são ignorados em silêncio.
- **Hot reload:** o `index.html` não deve referenciar `aspnetcore-browser-refresh.js`; o Visual Studio e o `dotnet watch` injetam esse script sozinhos, e no site publicado ele não existe. Ao rodar com `dotnet run`, sem hot reload, o 404 de `hot-reload-settings.json` no console é esperado.
- **Gráficos:** os componentes montam `options` só em `OnInitialized`. Por isso `Home.razor` põe `@key` com `dataVersion` nos gráficos, para recriá-los quando os dados ou os filtros mudam. Mantenha isso ao mexer nos gráficos.
- **Arquivos sem uso:** `NavMenu.razor` (sobra do template, com links para páginas que não existem), `AverageFrameRateModel.cs` (todo comentado) e o script `window.copyToClipboard` em `Home.razor` (a cópia usa `navigator.clipboard.writeText` direto).
- **`.github/workflows/`** existe, mas está vazia.
