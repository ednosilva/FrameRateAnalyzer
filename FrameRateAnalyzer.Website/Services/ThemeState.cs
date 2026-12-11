using Microsoft.JSInterop;

namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Tema escolhido pelo usuário. <see cref="System"/> segue o tema do sistema operacional.
/// </summary>
public enum ThemePreference
{
    System,
    Light,
    Dark
}

/// <summary>
/// Tema claro ou escuro da página. O <c>MainLayout</c> informa o tema do sistema e aplica <see cref="IsDarkMode"/>
/// no <c>MudThemeProvider</c>; os gráficos leem <see cref="IsDarkMode"/> ao serem criados.
/// </summary>
public sealed class ThemeState(IJSRuntime js)
{
    private const string StorageKey = "theme";

    public ThemePreference Preference { get; private set; } = ThemePreference.System;

    public bool IsSystemDarkMode { get; private set; }

    public bool IsDarkMode => Preference switch
    {
        ThemePreference.Dark => true,
        ThemePreference.Light => false,
        _ => IsSystemDarkMode
    };

    /// <summary>
    /// Disparado quando <see cref="IsDarkMode"/> ou <see cref="Preference"/> mudam.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Lê a escolha salva no navegador. Sem escolha salva, ou sem acesso ao armazenamento, segue o sistema.
    /// </summary>
    public async Task LoadAsync(bool isSystemDarkMode)
    {
        IsSystemDarkMode = isSystemDarkMode;

        try
        {
            string? saved = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);

            if (Enum.TryParse(saved, out ThemePreference preference))
                Preference = preference;
        }
        catch (JSException)
        {
            // Armazenamento bloqueado (por exemplo, numa janela privada): segue o sistema.
        }

        Changed?.Invoke();
    }

    public void SetSystemDarkMode(bool isSystemDarkMode)
    {
        if (IsSystemDarkMode == isSystemDarkMode)
            return;

        IsSystemDarkMode = isSystemDarkMode;

        if (Preference == ThemePreference.System)
            Changed?.Invoke();
    }

    public async Task SetPreferenceAsync(ThemePreference preference)
    {
        if (Preference == preference)
            return;

        Preference = preference;
        Changed?.Invoke();

        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, preference.ToString());
        }
        catch (JSException)
        {
            // Sem armazenamento, a escolha vale só até recarregar a página.
        }
    }
}
