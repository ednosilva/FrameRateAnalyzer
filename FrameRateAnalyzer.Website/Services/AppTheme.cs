using System.Globalization;
using MudBlazor;

namespace FrameRateAnalyzer.Website.Services;

/// <summary>
/// Tema do MudBlazor (direção A de <c>docs/plano-design.md</c>): neutros cinza, um azul só para ações, navegação e
/// foco, a IBM Plex Sans (servida de <c>wwwroot/fonts</c>) e sombras curtas. Todas as cores de texto passam no
/// contraste de 4,5:1 sobre o fundo, a superfície e o fundo cinza do próprio tema.
/// </summary>
public static class AppTheme
{
    public const string FontFamily = "IBM Plex Sans";

    private static readonly string[] fontFamilies =
        [FontFamily, "system-ui", "-apple-system", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

    private const string White = "#FFFFFF";

    public static MudTheme Create() => new()
    {
        PaletteLight = CreateLightPalette(),
        PaletteDark = CreateDarkPalette(),
        Typography = CreateTypography(),
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "6px",
            AppbarHeight = "56px"
        },
        Shadows = CreateShadows()
    };

    private static PaletteLight CreateLightPalette() => new()
    {
        Primary = "#1F5FBF",
        PrimaryContrastText = White,
        // Neutro: a cor de destaque fica só com a primária.
        Secondary = "#3D4451",
        SecondaryContrastText = White,
        Tertiary = "#5B6270",
        TertiaryContrastText = White,
        Info = "#2563A8",
        InfoContrastText = White,
        Success = "#18794E",
        SuccessContrastText = White,
        Warning = "#B45309",
        WarningContrastText = White,
        Error = "#C2412D",
        ErrorContrastText = White,
        Dark = "#3D4451",
        DarkContrastText = White,
        AppbarBackground = White,
        AppbarText = "#16181D",
        Background = "#F5F6F8",
        BackgroundGray = "#EEF0F3",
        Surface = White,
        DrawerBackground = White,
        DrawerText = "#16181D",
        DrawerIcon = "#5B6270",
        TextPrimary = "#16181D",
        TextSecondary = "#5B6270",
        TextDisabled = "#9AA0AA",
        ActionDefault = "#5B6270",
        ActionDisabled = "#A9AEB7",
        ActionDisabledBackground = "rgba(16,24,40,0.08)",
        LinesDefault = "#E1E4E9",
        LinesInputs = "#C9CED6",
        TableLines = "#E6E8EC",
        TableStriped = "rgba(16,24,40,0.02)",
        TableHover = "rgba(16,24,40,0.035)",
        Divider = "#E1E4E9",
        DividerLight = "#EEF0F3",
        Skeleton = "rgba(16,24,40,0.08)",
        OverlayDark = "rgba(16,24,40,0.5)"
    };

    private static PaletteDark CreateDarkPalette() => new()
    {
        Primary = "#7AA7EE",
        PrimaryContrastText = "#0B1220",
        Secondary = "#C5CAD3",
        SecondaryContrastText = "#111317",
        Tertiary = "#9BA2AE",
        TertiaryContrastText = "#111317",
        Info = "#6FB1F2",
        InfoContrastText = "#111317",
        Success = "#4CC38A",
        SuccessContrastText = "#111317",
        Warning = "#E7B44C",
        WarningContrastText = "#111317",
        Error = "#F07A63",
        ErrorContrastText = "#111317",
        Dark = "#2B3038",
        DarkContrastText = "#E7E9EC",
        AppbarBackground = "#15181D",
        AppbarText = "#E7E9EC",
        Background = "#111317",
        BackgroundGray = "#16191E",
        Surface = "#1A1D23",
        DrawerBackground = "#1A1D23",
        DrawerText = "#E7E9EC",
        DrawerIcon = "#9BA2AE",
        TextPrimary = "#E7E9EC",
        TextSecondary = "#9BA2AE",
        TextDisabled = "#626975",
        ActionDefault = "#9BA2AE",
        ActionDisabled = "#5A606B",
        ActionDisabledBackground = "rgba(255,255,255,0.08)",
        LinesDefault = "#2B3038",
        LinesInputs = "#3A404A",
        TableLines = "#262A31",
        TableStriped = "rgba(255,255,255,0.02)",
        TableHover = "rgba(255,255,255,0.035)",
        Divider = "#2B3038",
        DividerLight = "#22262D",
        Skeleton = "rgba(255,255,255,0.08)",
        OverlayDark = "rgba(0,0,0,0.6)"
    };

    // Texto de 15 px, como numa ferramenta: um pouco mais denso que o padrão do Material, sem caixa alta nos botões.
    private static Typography CreateTypography() => new()
    {
        Default = new DefaultTypography { FontFamily = fontFamilies },
        H1 = new H1Typography { FontFamily = fontFamilies, FontSize = "2.25rem", FontWeight = "600", LineHeight = "1.2", LetterSpacing = "-0.02em" },
        H2 = new H2Typography { FontFamily = fontFamilies, FontSize = "1.875rem", FontWeight = "600", LineHeight = "1.25", LetterSpacing = "-0.02em" },
        H3 = new H3Typography { FontFamily = fontFamilies, FontSize = "1.5rem", FontWeight = "600", LineHeight = "1.3", LetterSpacing = "-0.015em" },
        H4 = new H4Typography { FontFamily = fontFamilies, FontSize = "1.375rem", FontWeight = "600", LineHeight = "1.3", LetterSpacing = "-0.01em" },
        H5 = new H5Typography { FontFamily = fontFamilies, FontSize = "1.25rem", FontWeight = "600", LineHeight = "1.35", LetterSpacing = "-0.01em" },
        H6 = new H6Typography { FontFamily = fontFamilies, FontSize = "1.125rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "-0.01em" },
        Subtitle1 = new Subtitle1Typography { FontFamily = fontFamilies, FontSize = "0.9375rem", FontWeight = "500", LineHeight = "1.45", LetterSpacing = "0" },
        Subtitle2 = new Subtitle2Typography { FontFamily = fontFamilies, FontSize = "0.875rem", FontWeight = "600", LineHeight = "1.45", LetterSpacing = "0" },
        Body1 = new Body1Typography { FontFamily = fontFamilies, FontSize = "0.9375rem", FontWeight = "400", LineHeight = "1.5", LetterSpacing = "0" },
        Body2 = new Body2Typography { FontFamily = fontFamilies, FontSize = "0.875rem", FontWeight = "400", LineHeight = "1.45", LetterSpacing = "0" },
        Button = new ButtonTypography { FontFamily = fontFamilies, FontSize = "0.875rem", FontWeight = "500", LineHeight = "1.75", LetterSpacing = "0", TextTransform = "none" },
        Caption = new CaptionTypography { FontFamily = fontFamilies, FontSize = "0.8125rem", FontWeight = "400", LineHeight = "1.45", LetterSpacing = "0" },
        Overline = new OverlineTypography { FontFamily = fontFamilies, FontSize = "0.75rem", FontWeight = "500", LineHeight = "1.5", LetterSpacing = "0", TextTransform = "none" }
    };

    // Mais suaves que as do Material: uma sombra curta, que cresce com a elevação.
    private static Shadow CreateShadows()
    {
        var shadow = new Shadow();
        string[] elevation = new string[shadow.Elevation.Length];
        elevation[0] = "none";

        for (int level = 1; level < elevation.Length; level++)
        {
            double offset = Math.Round(level * 0.75, 1);
            double blur = Math.Round(level * 2.0 + 1, 1);
            double opacity = Math.Min(0.06 + level * 0.006, 0.18);

            elevation[level] = string.Format(CultureInfo.InvariantCulture,
                "0 1px 2px rgba(16,24,40,0.05), 0 {0}px {1}px rgba(16,24,40,{2:0.###})", offset, blur, opacity);
        }

        shadow.Elevation = elevation;

        return shadow;
    }
}
