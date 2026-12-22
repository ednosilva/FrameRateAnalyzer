namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Telas do site, escolhidas na barra do topo (<c>MainLayout</c>).
/// </summary>
public enum AppView
{
    Files,
    Analysis
}

/// <summary>
/// Tela visível. A barra do topo fica no <c>MainLayout</c> e o conteúdo no <c>Home</c>, então a escolha fica num serviço
/// que os dois leem. O <c>Home</c> só renderiza a tela visível: a outra é destruída, o que evita que um gráfico seja
/// desenhado com largura zero numa tela escondida (e por isso o estado fica em <see cref="CaptureSession"/>).
/// </summary>
public sealed class ViewState
{
    public AppView Current { get; private set; } = AppView.Files;

    public event Action? Changed;

    public void Show(AppView view)
    {
        if (Current == view)
            return;

        Current = view;
        Changed?.Invoke();
    }
}
