using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace PlutoPrice_Updater
{
    // The app's two looks. Light: the website's blue-to-purple gradient behind the whole window, with panels as
    // see-through dark tints. Dark: plain dark greys, with the gradient only on the tab strip (like the website's
    // dark mode). The windows' colours are DynamicResources, so switching updates them straight away.
    internal static class AppTheme
    {
        private static IBrush Gradient(string from, string to) => new ImmutableLinearGradientBrush(
            new[] { new ImmutableGradientStop(0, Color.Parse(from)), new ImmutableGradientStop(1, Color.Parse(to)) },
            startPoint: new RelativePoint(0, 0, RelativeUnit.Relative),
            endPoint: new RelativePoint(1, 1, RelativeUnit.Relative));

        //                     key                 dark          light (gradient)
        private static readonly (string Key, string Dark, string Light)[] Colours =
        {
            ("PanelBg",         "#282828", "#4D000000"),
            ("InputBg",         "#2D2D2D", "#40000000"),
            ("TileHoverBg",     "#303030", "#66000000"),
            ("InputHoverBg",    "#333333", "#55000000"),
            ("RecentHoverBg",   "#353535", "#66000000"),
            ("EditorBg",        "#252525", "#73000000"),
            ("ImageWellBg",     "#202020", "#33000000"),
            ("EditorImageBg",   "#1E1E1E", "#33000000"),
            ("ButtonBg",        "#3C3C3C", "#33FFFFFF"),
            ("ButtonHoverBg",   "#555555", "#55FFFFFF"),
            ("CurrencyHoverBg", "#4B4B4B", "#44FFFFFF"),
            ("AccentBg",        "#5A5A5A", "#66FFFFFF"),
            ("ChipCheckedBg",   "#4A4A4A", "#66000000"),
            ("MutedText",       "#9A9A9A", "#D9FFFFFF"),
            ("ChipText",        "#8A8A8A", "#BFFFFFFF"),
        };

        public static void Apply(bool dark)
        {
            var res = Application.Current!.Resources;
            foreach (var (key, d, l) in Colours)
                res[key] = new ImmutableSolidColorBrush(Color.Parse(dark ? d : l));

            res["WindowBg"] = dark ? new ImmutableSolidColorBrush(Color.Parse("#1E1E1E")) : Gradient("#1EC8FF", "#8C00FF");
            res["TabBarBg"] = dark ? Gradient("#0AC8FF", "#6E00FF") : Brushes.Transparent;
        }
    }
}
