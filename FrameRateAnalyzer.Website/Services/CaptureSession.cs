using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Estado da página, compartilhado pelas abas: arquivos carregados, filtros, agregação escolhida e os resultados
/// derivados deles. Toda mudança recalcula os resultados, incrementa <see cref="Version"/> (usada no @key dos
/// gráficos, que só montam as opções ao inicializar) e dispara <see cref="Changed"/>.
/// </summary>
public class CaptureSession
{
    private readonly CaptureFileSet fileSet = new();

    public event Action? Changed;

    public int Version { get; private set; }

    /// <summary>
    /// Todas as capturas carregadas.
    /// </summary>
    public IReadOnlyList<FrameRateCapture> AllCaptures => fileSet.Captures;

    /// <summary>
    /// Capturas que passam pelos filtros de jogo e configuração gráfica.
    /// </summary>
    public IReadOnlyList<FrameRateCapture> Captures { get; private set; } = [];

    public IList<FrameRateCaptureGroup> CaptureGroups { get; private set; } = [];

    public Func<IFrameRateBenchmarkResult, IList<string>> BenchmarkedPartsSelector { get; private set; } = _ => [];

    public IList<FrameRateBenchmarkResult> OverallBenchmarkResults { get; private set; } = [];

    /// <summary>
    /// Testes que ficam fora dos grupos por não terem sido feitos em todos os hardwares.
    /// </summary>
    public IList<string> ExcludedGameContexts { get; private set; } = [];

    /// <summary>
    /// Nenhum teste foi feito em todos os hardwares (filtrados), então não há grupos para comparar. A tela mostra o
    /// próprio texto, em inglês; a mensagem da exceção, em português, fica para quem depura.
    /// </summary>
    public bool NoCommonTests { get; private set; }

    public IReadOnlyList<string> Games { get; private set; } = [];

    /// <summary>
    /// Configurações gráficas dos jogos selecionados.
    /// </summary>
    public IReadOnlyList<string> GameSettings { get; private set; } = [];

    /// <summary>
    /// Jogos e configurações gráficas selecionados nos filtros. Vazio significa "todos".
    /// </summary>
    public IReadOnlySet<string> SelectedGames { get; private set; } = new HashSet<string>();

    public IReadOnlySet<string> SelectedGameSettings { get; private set; } = new HashSet<string>();

    /// <summary>
    /// Conjuntos de pesos escolhidos no seletor de agregação, na ordem de <see cref="AggregatedFrameRateWeights.All"/>
    /// e nunca vazio. O primeiro define a ordem dos hardwares, a referência inicial, a tabela por jogo e o relatório.
    /// </summary>
    public IReadOnlyList<AggregatedFrameRateWeights> SelectedWeights { get; private set; } =
        [AggregatedFrameRateWeights.All[0]];

    /// <summary>
    /// Conjunto de pesos da tabela por jogo, um dos <see cref="SelectedWeights"/> (o primeiro, se o escolhido
    /// deixar de estar entre eles).
    /// </summary>
    public AggregatedFrameRateWeights TableWeights { get; private set; } = AggregatedFrameRateWeights.All[0];

    /// <summary>
    /// Nos gráficos de métricas (Frame Rate Geomean e por teste), desenha as métricas sobrepostas numa barra só por
    /// hardware (true, o padrão) ou em barras separadas, lado a lado (false).
    /// </summary>
    public bool OverlapMetricBars { get; private set; } = true;

    /// <summary>
    /// Capturas usadas nos grupos com o 0,1% low baseado em poucos frames.
    /// </summary>
    public IList<FrameRateCapture> UnreliableZeroPointOnePercentLowCaptures =>
        CaptureGroups.SelectMany(g => g.Captures).Where(c => c.HasUnreliableZeroPointOnePercentLow).ToList();

    /// <summary>
    /// Capturas usadas nos grupos com o 1% low baseado em poucos frames.
    /// </summary>
    public IList<FrameRateCapture> UnreliableOnePercentLowCaptures =>
        CaptureGroups.SelectMany(g => g.Captures).Where(c => c.HasUnreliableOnePercentLow).ToList();

    public IList<CapFrameXData> GetFiles(FrameRateCapture capture) => fileSet.GetFiles(capture);

    public IList<CaptureFileMessage> AddFiles(IEnumerable<CapFrameXData> files)
    {
        IList<CaptureFileMessage> messages = fileSet.Add(files);
        Update();
        return messages;
    }

    public IList<CapFrameXData> Remove(FrameRateCapture capture)
    {
        IList<CapFrameXData> removed = fileSet.Remove(capture);
        Update();
        return removed;
    }

    public void Clear()
    {
        fileSet.Clear();
        Update();
    }

    public void SetSelectedGames(IEnumerable<string> games)
    {
        SelectedGames = games.ToHashSet();
        Update();
    }

    public void SetSelectedGameSettings(IEnumerable<string> settings)
    {
        SelectedGameSettings = settings.ToHashSet();
        Update();
    }

    /// <summary>
    /// Troca os conjuntos de pesos escolhidos. Uma seleção vazia é ignorada: sempre fica pelo menos um.
    /// </summary>
    public void SetSelectedWeights(IEnumerable<AggregatedFrameRateWeights> weights)
    {
        HashSet<AggregatedFrameRateWeights> selected = weights.ToHashSet();
        List<AggregatedFrameRateWeights> ordered = AggregatedFrameRateWeights.All.Where(selected.Contains).ToList();

        if (ordered.Count == 0)
            return;

        SelectedWeights = ordered;
        if (!SelectedWeights.Contains(TableWeights))
            TableWeights = SelectedWeights[0];

        Update();
    }

    /// <summary>
    /// Troca o conjunto de pesos da tabela por jogo. Só a tabela usa esse valor e o recalcula sozinha; por isso
    /// não chama <see cref="Update"/>, que recriaria todos os gráficos (e perderia a referência escolhida neles).
    /// </summary>
    public void SetTableWeights(AggregatedFrameRateWeights weights)
    {
        if (SelectedWeights.Contains(weights))
            TableWeights = weights;
    }

    public void SetOverlapMetricBars(bool overlap)
    {
        OverlapMetricBars = overlap;
        Update();
    }

    /// <summary>
    /// Relatório dos grupos em CSV, com o hardware de maior FPS agregado (primeiros pesos) como referência.
    /// </summary>
    public string CreateReport(string delimiter)
    {
        FrameRateCaptureGroup reference = CaptureGroups
            .OrderByDescending(g => g.Stats.AggregatedFrameRate(SelectedWeights[0]))
            .First();

        return new AggregatePerformanceReporter()
            .ReportPerformance(CaptureGroups, reference, BenchmarkedPartsSelector, SelectedWeights, delimiter);
    }

    private void Update()
    {
        UpdateFilterOptions();
        ApplyFilters();
        Version++;
        Changed?.Invoke();
    }

    /// <summary>
    /// Monta as opções dos filtros. As configurações gráficas se limitam às dos jogos selecionados, e as
    /// seleções que deixaram de existir são descartadas.
    /// </summary>
    private void UpdateFilterOptions()
    {
        Games = AllCaptures.Select(c => c.GameName).Distinct().Order().ToList();
        SelectedGames = SelectedGames.Intersect(Games).ToHashSet();

        GameSettings = AllCaptures
            .Where(c => IsSelected(SelectedGames, c.GameName))
            .Select(c => c.CaptureDetails)
            .Distinct()
            .Order()
            .ToList();

        SelectedGameSettings = SelectedGameSettings.Intersect(GameSettings).ToHashSet();
    }

    private static bool IsSelected(IReadOnlySet<string> selection, string value) =>
        selection.Count == 0 || selection.Contains(value);

    private void ApplyFilters()
    {
        Captures = AllCaptures
            .Where(c => IsSelected(SelectedGames, c.GameName))
            .Where(c => IsSelected(SelectedGameSettings, c.CaptureDetails))
            .ToList();

        CaptureGroups = [];
        OverallBenchmarkResults = [];
        BenchmarkedPartsSelector = _ => [];
        ExcludedGameContexts = [];
        NoCommonTests = false;

        if (!Captures.Any())
            return;

        BenchmarkedPartsSelector = FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(Captures.ToList());

        try
        {
            CaptureGroups = FrameRateCaptureGroupFactory.Create(Captures.ToList());
        }
        catch (InvalidOperationException)
        {
            NoCommonTests = true;
            return;
        }

        OverallBenchmarkResults = CaptureGroups
            .Select(g => new FrameRateBenchmarkResult(BenchmarkedPartsSelector(g), g.Stats))
            .ToList();

        ExcludedGameContexts = FrameRateCaptureGroupFactory.ExcludedGameContexts(Captures.ToList());
    }
}
