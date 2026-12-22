using System.Windows;
using System.Windows.Media;

namespace WMS.Desktop.Services;

/// <summary>
/// Gere os temas visuais da aplicação WMS com troca instantânea em tempo de execução.
/// </summary>
public static class ThemeManager
{
    public static IReadOnlyList<string> AvailableThemes { get; } =
    [
        "Claro",
        "Escuro",
        "Meia-Noite",
        "Oceano"
    ];

    public static void ApplyTheme(string? themeName)
    {
        var resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        var palette = themeName switch
        {
            "Escuro" or "Dark" => DarkPalette(),
            "Meia-Noite" or "Midnight" => MidnightPalette(),
            "Oceano" or "Ocean" => OceanPalette(),
            _ => LightPalette()
        };

        foreach (var (key, hex) in palette)
        {
            resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
    }

    private static Dictionary<string, string> LightPalette() => new()
    {
        ["AppBackgroundBrush"] = "#F1F5F9",
        ["SidebarBrush"] = "#0F172A",
        ["SidebarHoverBrush"] = "#1E293B",
        ["SidebarCardBrush"] = "#1E293B",
        ["CardBrush"] = "#FFFFFF",
        ["CardSubtleBrush"] = "#F8FAFC",
        ["BorderBrushLight"] = "#E2E8F0",
        ["InputBackgroundBrush"] = "#FFFFFF",
        ["InputBorderBrush"] = "#CBD5E1",
        ["PrimaryBrush"] = "#2563EB",
        ["PrimaryHoverBrush"] = "#1D4ED8",
        ["SecondaryButtonBrush"] = "#FFFFFF",
        ["SecondaryButtonHoverBrush"] = "#F8FAFC",
        ["DangerBrush"] = "#DC2626",
        ["DangerBackgroundBrush"] = "#FEF2F2",
        ["DangerHoverBrush"] = "#FEE2E2",
        ["DangerBorderBrush"] = "#FECACA",
        ["TextPrimaryBrush"] = "#0F172A",
        ["TextMutedBrush"] = "#64748B",
        ["WarningBgBrush"] = "#FFFBEB",
        ["WarningBorderBrush"] = "#FDE68A",
        ["WarningTitleBrush"] = "#92400E",
        ["WarningTextBrush"] = "#B45309"
    };

    private static Dictionary<string, string> DarkPalette() => new()
    {
        ["AppBackgroundBrush"] = "#0B1120",
        ["SidebarBrush"] = "#020617",
        ["SidebarHoverBrush"] = "#1E293B",
        ["SidebarCardBrush"] = "#0F172A",
        ["CardBrush"] = "#1E293B",
        ["CardSubtleBrush"] = "#0F172A",
        ["BorderBrushLight"] = "#334155",
        ["InputBackgroundBrush"] = "#0F172A",
        ["InputBorderBrush"] = "#475569",
        ["PrimaryBrush"] = "#3B82F6",
        ["PrimaryHoverBrush"] = "#2563EB",
        ["SecondaryButtonBrush"] = "#334155",
        ["SecondaryButtonHoverBrush"] = "#475569",
        ["DangerBrush"] = "#F87171",
        ["DangerBackgroundBrush"] = "#450A0A",
        ["DangerHoverBrush"] = "#7F1D1D",
        ["DangerBorderBrush"] = "#991B1B",
        ["TextPrimaryBrush"] = "#F8FAFC",
        ["TextMutedBrush"] = "#94A3B8",
        ["WarningBgBrush"] = "#422006",
        ["WarningBorderBrush"] = "#854D0E",
        ["WarningTitleBrush"] = "#FEF08A",
        ["WarningTextBrush"] = "#FDE047"
    };

    private static Dictionary<string, string> MidnightPalette() => new()
    {
        ["AppBackgroundBrush"] = "#09090B",
        ["SidebarBrush"] = "#000000",
        ["SidebarHoverBrush"] = "#18181B",
        ["SidebarCardBrush"] = "#18181B",
        ["CardBrush"] = "#18181B",
        ["CardSubtleBrush"] = "#09090B",
        ["BorderBrushLight"] = "#27272A",
        ["InputBackgroundBrush"] = "#09090B",
        ["InputBorderBrush"] = "#3F3F46",
        ["PrimaryBrush"] = "#6366F1",
        ["PrimaryHoverBrush"] = "#4F46E5",
        ["SecondaryButtonBrush"] = "#27272A",
        ["SecondaryButtonHoverBrush"] = "#3F3F46",
        ["DangerBrush"] = "#FB7185",
        ["DangerBackgroundBrush"] = "#4C0519",
        ["DangerHoverBrush"] = "#881337",
        ["DangerBorderBrush"] = "#9F1239",
        ["TextPrimaryBrush"] = "#FAFAFA",
        ["TextMutedBrush"] = "#A1A1AA",
        ["WarningBgBrush"] = "#422006",
        ["WarningBorderBrush"] = "#713F12",
        ["WarningTitleBrush"] = "#FEF08A",
        ["WarningTextBrush"] = "#FDE047"
    };

    private static Dictionary<string, string> OceanPalette() => new()
    {
        ["AppBackgroundBrush"] = "#0C1929",
        ["SidebarBrush"] = "#07101C",
        ["SidebarHoverBrush"] = "#132942",
        ["SidebarCardBrush"] = "#132942",
        ["CardBrush"] = "#132942",
        ["CardSubtleBrush"] = "#0C1929",
        ["BorderBrushLight"] = "#1E3A5F",
        ["InputBackgroundBrush"] = "#0C1929",
        ["InputBorderBrush"] = "#2B4F7E",
        ["PrimaryBrush"] = "#0EA5E9",
        ["PrimaryHoverBrush"] = "#0284C7",
        ["SecondaryButtonBrush"] = "#1E3A5F",
        ["SecondaryButtonHoverBrush"] = "#2B4F7E",
        ["DangerBrush"] = "#F87171",
        ["DangerBackgroundBrush"] = "#450A0A",
        ["DangerHoverBrush"] = "#7F1D1D",
        ["DangerBorderBrush"] = "#991B1B",
        ["TextPrimaryBrush"] = "#F0F9FF",
        ["TextMutedBrush"] = "#7DD3FC",
        ["WarningBgBrush"] = "#422006",
        ["WarningBorderBrush"] = "#854D0E",
        ["WarningTitleBrush"] = "#FEF08A",
        ["WarningTextBrush"] = "#FDE047"
    };
}
