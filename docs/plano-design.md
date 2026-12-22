# Plano: revisão do design do site

Criado em 22/12/2026. **Situação: todas as fases (0 a 6) feitas em 22/12/2026, sem commit e sem publicar.** As Fases 3 a 6 foram feitas de uma vez, sem o dono acompanhar: o que foi decidido sem ele está marcado com **Para revisar** em cada fase e nas decisões, no fim.

**Direção escolhida pelo dono em 22/12/2026: a opção A**, ferramenta clara: barra do topo branca e fina, fundo quase branco, cartões brancos com sombra leve e cantos de 10 px, destaque em `#1F5FBF` (`#7AA7EE` no escuro), números na fonte do texto com largura fixa. A opção B (painel técnico) não foi escolhida: não voltar a ela.

O site funciona bem: os gráficos são cuidadosos (cores por tema, rótulos que cabem, espessura fixa das barras) e as regras do CLAUDE.md sobre eles continuam valendo. O que falta é a casca: ele tem a cara do modelo do MudBlazor, com restos do modelo do Blazor, e não diz o que é nem para que serve.

## Pedidos e onde estão

| Pedido | Fase |
|---|---|
| Aspecto mais profissional | 1, 2, 3 e 4 |
| Sem cara de "feito com IA" | 0, 1 e 2 |
| Mesmo cuidado dado ao PC Build Wizard (`PCBuildWizard/docs/plano-identidade-visual.md`) | todas |

## O que dá cara de genérico hoje

Visto no site local em 22/12/2026, a 1600 e a 375 px, no claro e no escuro, com 12 capturas sintéticas (4 jogos × 3 processadores).

1. **O Material padrão do MudBlazor, sem mudança:** Roboto, botões em maiúsculas (LOAD CAPTURE FILES, EXPORT CSV, REMOVE ALL, REPORT PERFORMANCE), os azuis prontos do Material (`Colors.Blue.Darken3`, `Accent1`), cantos e sombras padrão e um ícone em cada botão. É a mesma combinação de milhares de painéis gerados.
2. **Nenhuma identidade:** o nome do site não aparece na página; a aba do navegador diz "Home"; o favicon é o logo roxo do Blazor. A primeira tela é uma tabela vazia com um botão azul, sem uma frase sobre o que carregar ou o que o site calcula.
3. **Caixa dentro de caixa:** o `MudTabs` contornado envolve as seções cinza (`background-gray`), que envolvem os cartões contornados dos gráficos. São três molduras, todas com o mesmo peso, e nada se destaca.
4. **Avisos em parágrafo:** o aviso do 0,1% low tem cinco linhas em laranja, na largura toda, com os nomes das fórmulas em inglês no meio do texto em português. No celular, ocupa a primeira tela inteira.
5. **Cor sem papel definido:** o mesmo azul marca a aba ativa, o botão principal, a barra do Avg e as barras do Relative Performance. O botão "Report Performance" usa a secundária (`Blue.Accent1`, `#82B1FF`) com texto branco: **contraste de cerca de 2:1 no tema claro**, abaixo do mínimo de 4,5:1. Na tabela por jogo, 86% já pinta a célula de vermelho forte, como se fosse um problema.
6. **Três fontes declaradas, nenhuma escolhida:** o tema pede "Open Sans", que o site não carrega; o `index.html` baixa a Roboto do Google Fonts; o `app.css` declara Helvetica. Os números das tabelas não têm largura fixa e não se alinham entre linhas.
7. **Restos do modelo do Blazor:** o `app.css` tem regras do Bootstrap (`.btn-primary`, `.form-floating`, validação) que nada usa; o `MainLayout.razor.css` tem `.sidebar` com degradê e `.top-row`, de um layout que não existe mais; a tela de carregamento é o círculo do modelo; o erro é a faixa amarela "An unhandled error has occurred.". O pacote `MudBlazor.ThemeManager` está no `.csproj`, sem uso.
8. **Celular:** as duas abas não cabem lado a lado, e a Analysis fica escondida atrás de uma seta. Os filtros e os seletores ficam um embaixo do outro, cada um com a largura toda.

## Direção visual

O site é uma ferramenta de análise. A referência é a de um bom instrumento ou de um site de reviews de hardware: sóbrio, denso na medida, com os números em primeiro plano. O que tira a cara genérica é o mesmo princípio do PC Build Wizard: **o conteúdo real em destaque**, com textos concretos e menos enfeite.

- **Nome e marca:** "Frame Rate Analyzer" no topo, com uma linha sobre o que o site faz ("Compare CapFrameX captures across hardware"). Um símbolo simples em SVG (por exemplo, uma linha de frametimes ou três barras), usado também no favicon e na tela de carregamento.
- **Uma camada de superfície:** fundo da página e cartões. As seções Overall e By Game se separam por título e espaço, sem a caixa cinza; o `MudTabs` deixa de ser uma caixa em volta de tudo.
- **Cada cor com um papel:** neutros (cinzas sem o tom azulado do slate) para fundo, texto e bordas; a cor de destaque só no botão principal, na navegação ativa e no foco; as cores de `MetricColors`/`WeightsColors` só nos gráficos; verde e vermelho só para ganho e perda; amarelo só nos avisos.
- **Tipografia:** uma fonte só, servida pelo próprio site (`wwwroot/fonts`, com a licença), em todo o site e nos gráficos (o `textStyle.fontFamily` do ECharts). Números com `font-variant-numeric: tabular-nums` nas tabelas, nos rótulos e nos resumos. Botões sem maiúsculas.
- **Ícone só quando ajuda:** download, remover a linha, tema, expandir. Sai dos botões com texto.
- **Textos concretos:** um resumo em frase no topo da análise ("Ryzen 7 7800X3D: 7,3% à frente do Core i5-13600K e 15,7% à frente do Ryzen 5 7600, em 4 testes"), no lugar de mais um título.

O que não muda: os dois temas (com a escolha salva), contraste mínimo de 4,5:1, foco visível, as regras de luminância das cores dos gráficos, o `fitLabels`, as constantes de espessura das barras e o `@key` que recria os gráficos.

## Fase 0: maquete

**Feita em 22/12/2026:** `docs/maquete-design.html`. Abra no navegador (as fontes vêm do Google Fonts só na maquete). Vale como direção, não como código. A barra do topo da maquete alterna direção, tema, fonte, largura (computador ou celular), tela (Files vazia, Files, Analysis) e um aviso de exemplo; os botões de navegação, de tema, *Overlapped/Side by side*, a linha expandida e o clique na barra do Relative Performance também funcionam.

**Dados reais:** 12 arquivos do CapFrameX (Rocket League a 720p High e Shadow of the Tomb Raider a 720p Max, uma run por arquivo), com Ryzen 9 9900X, RTX 3060 e 32 GB a 6400 e a 5200 MT/s. Os números foram calculados pela própria biblioteca: a 6400 MT/s fica 4,8% à frente no *Avg and 1% Low*. Nenhum aviso aparece com esses dados; o aviso da maquete é um exemplo.

- **A, ferramenta clara:** barra do topo branca e fina, com o nome, a navegação (Files, Analysis) e o tema; fundo quase branco, cartões brancos com sombra leve e cantos de 10 px; destaque num azul mais escuro e menos saturado que o atual (`#1F5FBF`).
- **B, painel técnico:** pensada a partir do escuro; grafite, um verde-água como única cor de destaque (`#2BC4A6` no escuro, `#0B7A67` no claro), bordas no lugar de sombras, cantos de 4 px e números em IBM Plex Mono. No claro, a barra do topo continua escura.

Nas duas, o mesmo layout: a escolha é de tom, não de estrutura. O que a maquete acrescentou ao plano:

- **Rótulos longos:** com memória, o rótulo é a configuração inteira ("32GB (2x16GB) 6400MT/s"). No computador, a coluna dos rótulos tem 180 px; no celular, o rótulo quebra em duas linhas em vez de ser cortado. No ECharts, isso é o `axisLabel.width` com `overflow: "break"`.
- **Files agrupada por teste:** uma linha de título por teste (jogo e configuração) e, embaixo, uma linha por hardware, com a coluna da peça que varia em destaque e as outras em cinza.
- **Tabela por jogo:** a intensidade máxima cai de 45% para 30%, com o mesmo `FullColorRatio` (1,3). Com 25% e 1,5, as diferenças de 5% a 8% quase não apareciam.

## Fase 1: base

**Feita em 22/12/2026**, junto com a Fase 2:
- `Services/AppTheme.cs` com as paletas inteiras da direção A, a tipografia (IBM Plex Sans, texto de 15 px, botões sem caixa alta), cantos de 6 px e sombras suaves. A secundária passou a um cinza neutro: o "Report Performance" tinha 2:1 de contraste no claro e agora tem 6,7:1 ou mais. O aviso (`Warning`) no claro é `#B45309`, que mantém o destaque laranja do `WarningHighlight`.
- IBM Plex Sans variável em `wwwroot/fonts` (latin, 46 KB, e latin-ext, 31 KB, do Google Fonts) com a licença OFL do repositório da IBM; saiu o link do Google Fonts.
- `app.css` refeito (fonte, foco visível, `prefers-reduced-motion`, telas de carregamento e de erro); o `MainLayout.razor.css` antigo (`.sidebar`, `.top-row`) foi trocado pelo da barra do topo; saíram o `MudBlazor.ThemeManager` e o `favicon.png` do Blazor.
- `index.html`: `lang="en"`, título, descrição, `favicon.svg` com o símbolo, tela de carregamento com o símbolo e uma barra de progresso, que segue o tema escolhido (script no `<head>`) ou o do sistema, e faixa de erro própria.
- Os gráficos passaram a declarar a IBM Plex Sans (`EChartOptions`, `textStyle`; antes pediam a Roboto, que o site não carrega mais). O resto deles (eixos, tooltip, o tema `dark` do ECharts) é da Fase 5.

- **Tema completo** em `MainLayout.razor` (ou num `AppTheme.cs` em `Services/`): `PaletteLight` e `PaletteDark` inteiros (fundo, superfície, linhas, texto secundário, hover de tabela, ações), `Typography` com a fonte nova e botões sem `TextTransform`, `LayoutProperties` (raio padrão de 8 px) e sombras mais suaves. A secundária deixa de ser `Accent1`; cada par de cor passa pelo contraste de 4,5:1.
- **Fonte local** em `wwwroot/fonts`; sai o link do Google Fonts do `index.html`.
- **Limpeza:** o `app.css` fica só com o que o site usa (carregamento, erro, utilitários); saem `.sidebar`, `.top-row` e o resto do `MainLayout.razor.css`; sai o `MudBlazor.ThemeManager` do `.csproj`.
- **Tela de carregamento e de erro** com o símbolo, as cores do tema (claro e escuro, pelo `prefers-color-scheme`, como hoje) e textos próprios.
- **Favicon, `<title>` ("Frame Rate Analyzer") e `lang`** no `index.html`; `<PageTitle>` com o nome do site.
- **Cores dos gráficos:** conferir `MetricColors` e `WeightsColors` contra os fundos novos; a regra de luminância (acima de 0,55 no escuro, abaixo de 0,45 no claro) continua.

## Fase 2: estrutura

**Feita em 22/12/2026:**
- Barra do topo no `MainLayout`: símbolo, nome, a frase (só acima de 900 px), Files (com a contagem de capturas) e Analysis (desabilitada sem capturas), o GitHub e o tema. No celular, a navegação vai para uma segunda linha, cada tela com metade da largura.
- O `MudTabs` saiu. A tela escolhida fica no `ViewState` (serviço novo), e o `Home` renderiza só ela, então a tela escondida continua fora da página (os gráficos não nascem com largura zero). Sem capturas, o `Home` volta para Files.
- Página com largura máxima de 1440 px e margens de 24 px (16 no celular).
- Verificado: build sem erros (os 4 avisos xUnit2000 de `AggregatedFrameRateWeightsTests.cs` já existiam); site local a 1203 e 375 px, no claro e no escuro, com as 6 capturas reais de Shadow of the Tomb Raider (98,3% para a memória a 5200 MT/s, o mesmo número da biblioteca); a fonte vem do próprio site; o único 404 é o `hot-reload-settings.json` esperado. Não conferido: a tela de carregamento (ela passa rápido demais para a captura de tela) e o site publicado.

- **Barra do topo** no `MainLayout`: símbolo e nome à esquerda, navegação Files / Analysis, e à direita o tema (e um link para o repositório no GitHub, se o dono quiser). A Analysis continua desabilitada sem capturas, com uma dica do porquê.
- **Navegação:** o `MudTabs` sai da caixa e vira navegação na barra (ou logo abaixo dela), com a contagem de capturas em Files. **Cuidado:** hoje o `MudTabs` só renderiza a aba visível, e é isso que impede o gráfico de nascer com largura zero (CLAUDE.md). A navegação nova precisa manter a aba escondida fora do DOM: um `@if` por aba, ou o próprio `MudTabs` só restilizado.
- **Container** com margens de 16 px no celular e 24 px no computador, e largura máxima para telas grandes.
- **Celular:** a navegação cabe em 375 px sem setas; os filtros vão para uma linha que quebra ou para um botão "Filters".

## Fase 3: aba Files

- **Estado vazio:** uma área para soltar os arquivos (arrastar e soltar, além do botão), com uma frase sobre o que carregar (os JSON do CapFrameX), como as capturas são agrupadas (jogo, configuração, resolução e hardware) e um link para o README. Hoje o `MudFileUpload` já aceita vários arquivos; o arrastar é o que muda.
- **Barra de ações** compacta: "Load files" como botão principal; "Export CSV" e "Remove all" como botões de texto, o último em vermelho só no hover e com a confirmação de hoje.
- **Tabela:** números à direita e tabulares; o Runs Spread acima do limite com um ponto amarelo e o texto, além do fundo; a legenda do itálico vira um ícone de informação no cabeçalho das colunas de low.
- **Linha expandida** (`CaptureSystemInfo`): fundo levemente diferente, sem a borda dupla; a coluna que difere com o mesmo destaque amarelo de hoje (`WarningHighlight`).

**Feita em 22/12/2026:**

- Estado vazio com a área de soltar e o "What it computes", com link para a seção das métricas no README (em português, e o link diz isso). Arrastar e soltar em qualquer ponto da aba: o `MudFileUpload` não percebe o arrasto sozinho, então o `@ondragenter` do invólucro liga o `dragging`, que mostra o `input` escondido por cima da tela toda; o drop ou o dragleave nele desliga.
- Cabeçalho "Captures" com o resumo ("12 captures · 36 runs · 3 CPUs · 4 tests"), ações como no plano, tabela agrupada por teste, peças que variam em destaque e as que se repetem em cinza, ponto amarelo e fundo no Runs spread inconsistente, ícone de informação (`LowHeader`) nos lows, e o `CaptureSystemInfo` como tabela simples sobre o fundo cinza.
- Decisão 3 (idioma), resolvida assim: a biblioteca lança `CaptureFileException` com um código (`CaptureFileError`), e o site escreve a mensagem em inglês; os avisos do `CaptureFileSet` passaram ao inglês na própria biblioteca (são texto de interface). As notificações ficam embaixo, à direita, para não cobrirem os botões do topo.
- **Para revisar:** as opções de coluna do `MudDataGrid` (o menu de três pontos) saíram; a ordenação pelo clique no título continua, por uma coluna só (`SortMode.Single`). No celular, a tabela rola para o lado (`Breakpoint.None`) em vez de virar cartões.

## Fase 4: aba Analysis

- **Resumo no topo:** o hardware de referência, a diferença para os outros no FPS agregado da primeira fórmula escolhida, e quantos testes e capturas entram. É a primeira coisa que a pessoa lê.
- **Filtros** numa barra só, compactos, com "Games" e "Graphic Settings" lado a lado e a contagem do que está escolhido.
- **Avisos:** uma linha cada, com o essencial ("0,1% low pouco confiável em 12 de 12 capturas"), e o detalhe ao expandir. Os avisos ficam juntos, com a mesma aparência.
- **Seções sem caixa cinza:** o título da seção com os controles à direita (*Aggregation Formulas*, *Report*, *Metric Bars*), e os cartões dos gráficos direto no fundo da página.
- **`ChartCard`:** sem contorno, sombra leve, título e legenda na tipografia nova; a legenda do ECharts alinhada à esquerda, sob o título.
- **Relatório:** "Copy report" e o download lado a lado, com o mesmo estilo; o botão deixa de usar a secundária.
- **Tabela por jogo** (`GamePerformanceTable`): escala de cor mais suave (o máximo de hoje, 45%, cai para 30%, como na maquete); a coluna da referência marcada; números tabulares; o rodapé "Overall" separado por uma linha mais forte.

**Feita em 22/12/2026:**

- `PerformanceSummary` no topo: o mais rápido na primeira fórmula escolhida, a frase com a diferença para os outros e a lista com FPS e diferença. Com um hardware só, diz o FPS e sugere carregar outra configuração.
- Filtros com o texto "All", o nome ou "2 of 4 games", e a contagem ao lado ("4 tests · 3 configurations · 12 captures").
- `Notice` (componente novo): uma linha com ícone, título em negrito e resumo, e o detalhe num `<details>`. Sem teste em comum é erro (`CaptureSession.NoCommonTests`, no lugar do texto da exceção em `GroupingError`), testes excluídos é informação, lows pouco confiáveis são aviso.
- Seções Overall e By game sem caixa, títulos em caixa de frase ("Relative performance", "Frame rate geomean"), "Copy report" com contorno e o download num botão de ícone ao lado, *Metric Bars* virou um `MudToggleGroup` (Overlapped / Side by side).
- **Para revisar:** os nomes das séries do gráfico por métrica ficaram "Avg FPS", "1% low FPS" etc. (antes, "1% Low Avg FPS"); os nomes das fórmulas (`AggregatedFrameRateWeights.Name`, como "Avg and 1% Low Weighted Geomean") não mudaram, porque vêm da biblioteca e saem no relatório.

## Fase 5: gráficos

Ajustes no `EChartOptions` e no `EChart.razor.js`, sem mudar o que o CLAUDE.md descreve:

- Fonte do site em todos os textos do gráfico.
- Eixo e grade mais leves (linhas da grade tracejadas e com pouco contraste); rótulos das categorias no peso normal, com o nome do hardware em destaque e o resto mais claro, se couber.
- Tooltip com a aparência dos cartões (fundo, borda, raio, sombra) nos dois temas.
- O tema `dark` do ECharts troca por um tema próprio, registrado com as cores do site, para o fundo e os textos do gráfico baterem com os cartões.
- A linha de 100% do Relative Performance com rótulo ("Reference").

**Feita em 22/12/2026,** com uma mudança de rota: em vez de registrar um tema do ECharts, o `EChart.razor.js` lê as cores do tema do site (as variáveis `--mud-palette-*`) ao criar o gráfico e as aplica às opções (`applySiteStyle`): textos, eixo, grade tracejada, tooltip com o fundo, a borda e a sombra dos cartões, e a linha de referência. É mais simples que manter um tema paralelo e segue qualquer mudança em `AppTheme.cs`. O gráfico continua sendo recriado ao trocar de tema (`ChartKey`). Também:

- Legenda à esquerda, sob o título do cartão; a linha de 100% com o rótulo "Reference" em cima.
- Nomes de hardware longos quebram em linhas, até 180 px ou 40% da largura do gráfico (`fitCategoryLabels`, no celular); os números do eixo que se encostariam somem (`hideOverlap`).
- O valor de uma barra lado a lado curta demais, que vai para fora, usa a cor do texto do site (antes, a escolhida pela luminância da barra, que no fundo do cartão podia sumir).
- As regras de luminância, o `fitLabels` e as espessuras de barra não mudaram.

## Fase 6: acabamento

- Contraste de cada par de cores, nos dois temas.
- Teclado: navegação, seletores, expandir linha, clique para mudar a referência (hoje só pelo mouse no gráfico; a tabela por jogo já tem o seletor).
- 375, 768, 1280, 1600 e 1920 px; claro e escuro.
- Capturas de antes e depois das mesmas telas, lado a lado.
- CLAUDE.md atualizado (tema, fonte, navegação, cores) e a seção "Site" revista.

**Feita em 22/12/2026:**

- Contraste: um script mediu cada texto visível contra o fundo efetivo (compondo os fundos semitransparentes), nas duas telas e nos dois temas: nenhum abaixo de 4,5:1 (3:1 nos textos grandes). O único que falhou, o número da ordem de classificação no título da coluna, saiu com o `SortMode.Single`. Os textos dentro dos gráficos (SVG) seguem as regras de luminância do CLAUDE.md.
- Teclado: expandir e recolher grupo e linha na tabela de Files (Enter/espaço, com anel de foco); a referência do Relative performance agora também muda por um menu na legenda (Enter abre, setas e Enter escolhem), além do clique na barra.
- Larguras: 375, 768, 1280, 1600 e 1920 px sem rolagem lateral da página (a tabela de Files e a por jogo rolam dentro do cartão no celular); duas colunas de cartões a partir de 1280 px; a página para em 1392 px de conteúdo. Claro e escuro conferidos em 375 px e na largura do painel.
- **Não feito:** as capturas de antes e depois lado a lado (precisaria subir a versão antiga, e o git não está no PATH desta máquina); a tela de carregamento e o site publicado continuam sem conferência.

## Fases

| Fase | Entrega | Risco |
|---|---|---|
| 0. Maquete | Duas direções num HTML, para escolher | Nenhum: não mexe no site |
| 1. Base | Tema, fonte, limpeza, favicon, carregamento | Baixo: muda a aparência de tudo de uma vez |
| 2. Estrutura | Barra do topo, navegação, celular | Médio: não pode quebrar a recriação dos gráficos ao trocar de aba |
| 3. Files | Estado vazio, arrastar e soltar, tabela | Baixo |
| 4. Analysis | Resumo, filtros, avisos, seções, tabela por jogo | Médio: muitos controles ligados ao `CaptureSession` |
| 5. Gráficos | Tema próprio do ECharts, fonte, eixos, tooltip | Médio: as regras de rótulo e luminância precisam continuar valendo |
| 6. Acabamento | Contraste, teclado, larguras, CLAUDE.md | Baixo |

As Fases 1 e 2 vão juntas: só a base, com a estrutura antiga, ficaria no meio do caminho. Depois, uma fase por vez, cada uma com `dotnet build` sem avisos e conferência no navegador.

## Verificação

- `dotnet build FrameRateAnalyzer.sln` sem erros e sem avisos, e `dotnet test`, a cada fase.
- Capturas para testar a tela: hoje não há nenhuma no repositório. O diagnóstico usou capturas sintéticas (4 jogos × 3 processadores, 3 runs de 4000 frames); a maquete, as capturas reais de memória a 720p do dono. Os arquivos de Rocket League têm uns 15 MB, acima do limite de 10 MB do envio de arquivo do navegador do Claude: para conferir o site com eles, o upload é feito à mão. Ver a decisão 5.
- Os casos que mudam a tela: sem capturas; uma captura só; sem teste em comum (erro); testes excluídos; lows pouco confiáveis; runs inconsistentes; 4 fórmulas escolhidas; métricas sobrepostas e lado a lado; muitos hardwares (8 ou mais).
- Os dois temas, trocando com a página aberta.

## Decisões

Fechadas pelo dono em 22/12/2026:

1. **Direção:** a opção A da maquete, ferramenta clara.
2. **Fonte:** IBM Plex Sans, servida pelo próprio site.
3. **Idioma:** a interface toda em inglês, notificações e alertas incluídos (Fases 3 e 4); comentários e mensagens de exceção continuam em português. Os erros de leitura viram `CaptureFileException` com código, e o site escreve o texto em inglês; os avisos do `CaptureFileSet` passaram ao inglês na biblioteca (veja a Fase 3).
4. **Marca:** o nome e o símbolo (a linha de frametimes com um pico), também no favicon e na tela de carregamento.
6. **Arrastar e soltar** os arquivos na aba Files: feito na Fase 3.

Em aberto (**para revisar**):

5. **Capturas de exemplo no repositório:** uma pasta `samples/` com capturas sintéticas pequenas, e talvez um botão "Load sample data" no estado vazio, para quem chega ao site sem arquivos ver o que ele faz. Sem o dono, ficou a opção mais conservadora: nada foi acrescentado (nem pasta, nem botão). O estado vazio explica o que carregar e aponta para o README.

## Fora do design

- **Diferença de sistema entre os hardwares comparados:** nas capturas reais de Rocket League, as runs a 5200 MT/s estão em "Windowed or Borderless" e as de 6400 MT/s em "Fullscreen Optimized or Borderless". O `CaptureSystemInfo` só compara os arquivos de uma mesma captura, então o site não avisa de diferenças entre as configurações comparadas, que podem pesar no resultado tanto quanto a peça testada. Vale um aviso próprio, à parte deste plano.
