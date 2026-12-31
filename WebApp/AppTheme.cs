using MudBlazor;

namespace WebApp
{
    /// <summary>
    /// The colours and type of the MudBlazor components. The app's own styles are in wwwroot/css/app.css and use the same colours.
    /// </summary>
    public static class AppTheme
    {
        // The fonts that the device already has: nothing to download, and text looks like the rest of the device.
        private static readonly string[] s_fonts = ["system-ui", "-apple-system", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

        public static MudTheme Theme { get; } = new()
        {
            PaletteLight = new PaletteLight
            {
                Primary = "#0a8f6a",
                PrimaryContrastText = "#ffffff",
                Secondary = "#b7791f",
                Background = "#f3f5f8",
                Surface = "#ffffff",
                AppbarBackground = "#ffffff",
                AppbarText = "#17202a",
                TextPrimary = "#17202a",
                TextSecondary = "#55626f",
                ActionDefault = "#55626f",
                LinesDefault = "#dfe5ec",
                Divider = "#dfe5ec",
            },
            PaletteDark = new PaletteDark
            {
                Primary = "#34d399",
                PrimaryContrastText = "#06291d",
                Secondary = "#f2c35b",
                Background = "#0e1116",
                Surface = "#161b22",
                AppbarBackground = "#161b22",
                AppbarText = "#e8edf3",
                TextPrimary = "#e8edf3",
                TextSecondary = "#a3afbd",
                ActionDefault = "#a3afbd",
                LinesDefault = "#2a323d",
                Divider = "#2a323d",
            },
            Typography = new Typography
            {
                Default = new DefaultTypography { FontFamily = s_fonts },
                Button = new ButtonTypography { FontFamily = s_fonts, TextTransform = "none", FontWeight = "600" },
            },
            LayoutProperties = new LayoutProperties { DefaultBorderRadius = "10px" },
        };
    }
}
