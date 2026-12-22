using System.Windows;
using System.Windows.Media;

namespace WMS.Desktop.Services;

/// <summary>
/// Gere os temas visuais do WMS (incluindo o tema Obsidian inspirado em clientes modernos de hardware).
/// </summary>
public static class ThemeManager
{
    public static IReadOnlyList<string> AvailableThemes { get; } =
    [
        "Obsidian",
        "Claro",
        "Escuro",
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
            "Claro" or "Light" => LightPalette(),
            "Escuro" or "Dark" => DarkPalette(),
            "Oceano" or "Ocean" => OceanPalette(),
            _ => ObsidianPalette()
        };

        foreach (var (key, hex) in palette)
        {
            resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
    }

    private static Dictionary<string, string> ObsidianPalette() => new()
    {
        ["TopBarBrush"] = "#0A0C0F",
        ["AppBackgroundBrush"] = "#0B0E12",
        ["SidebarBrush"] = "#0E1116",
        ["SidebarHoverBrush"] = "#1B2029",
        ["SidebarCardBrush"] = "#151921",
        ["CardBrush"] = "#141820",
        ["CardSubtleBrush"] = "#1A1F2A",
        ["BorderBrushLight"] = "#242A36",
        ["InputBackgroundBrush"] = "#0D1016",
        ["InputBorderBrush"] = "#2E3545",
        ["PrimaryBrush"] = "#FF6B2C",
        ["PrimaryHoverBrush"] = "#E85A1E",
        ["SecondaryButtonBrush"] = "#1C212B",
        ["SecondaryButtonHoverBrush"] = "#282F3D",
        ["DangerBrush"] = "#FB7185",
        ["DangerBackgroundBrush"] = "#31121A",
        ["DangerHoverBrush"] = "#4C1926",
        ["DangerBorderBrush"] = "#6E2335",
        ["TextPrimaryBrush"] = "#F3F4F6",
        ["TextMutedBrush"] = "#9CA3AF",
        ["WarningBgBrush"] = "#291D0B",
        ["WarningBorderBrush"] = "#5C3D12",
        ["WarningTitleBrush"] = "#FCD34D",
        ["WarningTextBrush"] = "#FDE68A"
    };

    private static Dictionary<string, string> LightPalette() => new()
    {
        ["TopBarBrush"] = "#0F172A",
        ["AppBackgroundBrush"] = "#F1F5F9",
        ["SidebarBrush"] = "#0F172A",
        ["SidebarHoverBrush"] = "#1E293B",
        ["SidebarCardBrush"] = "#1E293B",
        ["CardBrush"] = "#FFFFFF",
        ["CardSubtleBrush"] = "#F8FAFC",
        ["BorderBrushLight"] = "#CBD5E1",
        ["InputBackgroundBrush"] = "#FFFFFF",
        ["InputBorderBrush"] = "#94A3B8",
        ["PrimaryBrush"] = "#2563EB",
        ["PrimaryHoverBrush"] = "#1D4ED8",
        ["SecondaryButtonBrush"] = "#FFFFFF",
        ["SecondaryButtonHoverBrush"] = "#E2E8F0",
        ["DangerBrush"] = "#DC2626",
        ["DangerBackgroundBrush"] = "#FEF2F2",
        ["DangerHoverBrush"] = "#FEE2E2",
        ["DangerBorderBrush"] = "#FCA5A5",
        ["TextPrimaryBrush"] = "#0F172A",
        ["TextMutedBrush"] = "#475569",
        ["WarningBgBrush"] = "#FFFBEB",
        ["WarningBorderBrush"] = "#FDE68A",
        ["WarningTitleBrush"] = "#92400E",
        ["WarningTextBrush"] = "#B45309"
    };

    private static Dictionary<string, string> DarkPalette() => new()
    {
        ["TopBarBrush"] = "#020617",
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

    private static Dictionary<string, string> OceanPalette() => new()
    {
        ["TopBarBrush"] = "#07101C",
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
