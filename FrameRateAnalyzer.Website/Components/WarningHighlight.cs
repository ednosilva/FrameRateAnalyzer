namespace FrameRateAnalyzer.Website.Components;

/// <summary>
/// Destaques de aviso que funcionam nos temas claro e escuro. As variantes fixas do MudBlazor não servem:
/// <c>warning-lighten</c> é um fundo claro que some com o texto claro do tema escuro, e <c>warning-darken</c>
/// é um texto escuro demais para o fundo escuro.
/// </summary>
internal static class WarningHighlight
{
    /// <summary>
    /// Fundo laranja translúcido, que se mistura com o fundo da tabela em qualquer tema.
    /// </summary>
    public const string Background = "background-color: color-mix(in srgb, var(--mud-palette-warning) 22%, transparent);";

    /// <summary>
    /// Laranja puxado para a cor do texto: mais escuro no tema claro e mais claro no escuro.
    /// </summary>
    public const string Text = "color: color-mix(in srgb, var(--mud-palette-warning) 65%, var(--mud-palette-text-primary));";
}
