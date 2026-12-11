using FrameRateAnalyzer.Domain;
using FrameRateAnalyzer.Infrastructure;

namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Opção do seletor de agregação: um conjunto de pesos ou os dois, para compará-los. Com mais de um, o primeiro
/// define a ordem dos hardwares, a referência inicial e a tabela por jogo.
/// </summary>
public sealed record AggregationOption(string Name, IReadOnlyList<AggregatedFrameRateWeights> Weights)
{
    public static IReadOnlyList<AggregationOption> All { get; } =
    [
        new(AggregatedFrameRateWeights.AverageAndOnePercentLow.Name, [AggregatedFrameRateWeights.AverageAndOnePercentLow]),
        new(AggregatedFrameRateWeights.AllStats.Name, [AggregatedFrameRateWeights.AllStats]),
        new("All", AggregatedFrameRateWeights.All)
    ];
}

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
    /// Por que não há grupos (nenhum teste em comum entre os hardwares), ou null.
    /// </summary>
    public string? GroupingError { get; private set; }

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

    public AggregationOption Aggregation { get; private set; } = AggregationOption.All[0];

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

    public void SetAggregation(AggregationOption option)
    {
        Aggregation = option;
        Update();
    }

    /// <summary>
    /// Relatório dos grupos em CSV, com o hardware de maior FPS agregado (primeiros pesos) como referência.
    /// </summary>
    public string CreateReport(string delimiter)
    {
        FrameRateCaptureGroup reference = CaptureGroups
            .OrderByDescending(g => g.Stats.AggregatedFrameRate(Aggregation.Weights[0]))
            .First();

        return new AggregatePerformanceReporter()
            .ReportPerformance(CaptureGroups, reference, BenchmarkedPartsSelector, Aggregation.Weights, delimiter);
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
        GroupingError = null;

        if (!Captures.Any())
            return;

        BenchmarkedPartsSelector = FrameRateCaptureGroupFactory.BenchmarkedPartsSelector(Captures.ToList());

        try
        {
            CaptureGroups = FrameRateCaptureGroupFactory.Create(Captures.ToList());
        }
        catch (InvalidOperationException ex)
        {
            GroupingError = ex.Message;
            return;
        }

        OverallBenchmarkResults = CaptureGroups
            .Select(g => new FrameRateBenchmarkResult(BenchmarkedPartsSelector(g), g.Stats))
            .ToList();

        ExcludedGameContexts = FrameRateCaptureGroupFactory.ExcludedGameContexts(Captures.ToList());
    }
}
