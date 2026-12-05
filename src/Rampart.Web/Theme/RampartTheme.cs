using MudBlazor;

namespace Rampart.Web.Theme;

// Rampart's colors: teal and slate gray. They differ from the Vis Logica colors
// because Rampart is the (fictional) business app of a company, not the author's website.
public static class RampartTheme
{
    public static MudTheme Default { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#0F766E",
            Secondary = "#334155",
            Tertiary = "#2DD4BF",
            Success = "#15803D",
            Error = "#B42318",
            Warning = "#B54708",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#1E293B",
            DrawerBackground = "#1E293B",
            DrawerText = "#CBD5E1",
            DrawerIcon = "#94A3B8",
            Background = "#F8FAFC",
            Surface = "#FFFFFF",
            TextPrimary = "#1E293B",
            LinesDefault = "#E2E8F0",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "6px",
            DrawerWidthLeft = "220px",
        },
    };
}
