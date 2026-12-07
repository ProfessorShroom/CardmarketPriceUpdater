using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PlutoPrice_Updater.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater
{
    public partial class MainWindow : Window
    {
        private sealed record PriceTypeItem(PriceType Value, string Text)
        {
            public override string ToString() => Text;
        }

        private sealed record PriceSourceItem(PriceSource Value, string Text)
        {
            public override string ToString() => Text;
        }

        private sealed record GameItem(GameType Value, string Text)
        {
            public override string ToString() => Text;
        }

        private AppConfig _config = AppConfig.Load();
        private string? _updateDownloadUrl;
        private bool _suppressCurrencyEvents;

        public MainWindow()
        {
            AppTheme.Apply(_config.DarkMode);
            InitializeComponent();

            DarkModeToggle.IsChecked = _config.DarkMode;
            DarkModeToggle.Content = _config.DarkMode ? "☀ Light" : "☾ Dark";
            DarkModeToggle.IsCheckedChanged += (_, __) =>
            {
                bool dark = DarkModeToggle.IsChecked == true;
                AppTheme.Apply(dark);
                DarkModeToggle.Content = dark ? "☀ Light" : "☾ Dark";
                var cfg = AppConfig.Load();
                cfg.DarkMode = dark;
                cfg.Save();
                _config.DarkMode = dark;
            };

            // ---------------- PRICE SOURCE DROPDOWN ----------------
            var sources = new List<PriceSourceItem>
            {
                new(PriceSource.TCGplayer, "TCGplayer (Cardmarket backup)"),
                new(PriceSource.Cardmarket, "Cardmarket only"),
            };
            PriceSourceCombo.ItemsSource = sources;
            PriceSourceCombo.SelectedItem = sources.FirstOrDefault(i => i.Value == _config.PriceSource) ?? sources[0];

            // ---------------- PRICE TYPE DROPDOWN ----------------
            var items = new List<PriceTypeItem>
            {
                new(PriceType.trend, "Trend"),
                new(PriceType.avg7, "7-Day Average"),
                new(PriceType.avg30, "30-Day Average"),
            };
            PriceTypeCombo.ItemsSource = items;
            PriceTypeCombo.SelectedItem = items.FirstOrDefault(i => i.Value == _config.PriceType) ?? items[2];

            // ---------------- DEFAULT GAME DROPDOWN ----------------
            var games = new List<GameItem>
            {
                new(GameType.YuGiOh, GameType.YuGiOh.DisplayName()),
                new(GameType.MTG, GameType.MTG.DisplayName()),
                new(GameType.Pokemon, GameType.Pokemon.DisplayName()),
            };
            GameCombo.ItemsSource = games;
            GameCombo.SelectedItem = games.FirstOrDefault(g => g.Value == _config.DefaultGame) ?? games[0];

            ImagesCheck.IsChecked = _config.EmbedImages;

            SetCurrencyChecked(_config.CurrencyMode);
            CurrencyGbp.IsCheckedChanged += (_, __) => OnCurrencyToggled(CurrencyGbp, CurrencyMode.GBP);
            CurrencyEur.IsCheckedChanged += (_, __) => OnCurrencyToggled(CurrencyEur, CurrencyMode.EUR);
            CurrencyUsd.IsCheckedChanged += (_, __) => OnCurrencyToggled(CurrencyUsd, CurrencyMode.USD);

            // ---------------- VERSION LABEL ----------------
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(4) ?? "0.0.0.0";
            VersionLink.Content = $"Version {version}";
            VersionLink.Click += (_, __) => OpenUrl(_updateDownloadUrl ?? "https://professorshroom.com/projects/PlutoPrice_Updater/#changelog");

            StartButton.Click += StartButton_Click;
            UpdateCurrentButton.Click += async (_, __) =>
            {
                if (Collection.CurrentPath is { } current)
                    await RunUpdatesAsync(new[] { current });
            };
            Collection.RecentFilesChanged += ShowUpdateRecent;
            ShowUpdateRecent(Collection.RecentFiles);

            // ---------------- CLOSE BUTTON ----------------
            CloseButton.Click += (_, __) => Close();

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                _ = CheckForUpdateAsync();
            }

            if (_config.OpenLastFileOnStartup && _config.LastFile is { } lastFile)
                _ = Collection.LoadAsync(lastFile);
        }

        private async Task CheckForUpdateAsync()
        {
            var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0);
            var update = await UpdateChecker.CheckAsync(
                "https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/refs/heads/main/update.xml",
                current);

            if (update is null) return;

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                _updateDownloadUrl = update.DownloadUrl;
                AppendLog($"Update available: v{update.Version} - {update.DownloadUrl}");
                VersionLink.Content = $"Version {current.ToString(4)}  (v{update.Version} available - click to download)";
            });
        }

        private void SetCurrencyChecked(CurrencyMode mode)
        {
            _suppressCurrencyEvents = true;
            CurrencyGbp.IsChecked = mode == CurrencyMode.GBP || mode == CurrencyMode.AUTO;
            CurrencyEur.IsChecked = mode == CurrencyMode.EUR;
            CurrencyUsd.IsChecked = mode == CurrencyMode.USD;
            _suppressCurrencyEvents = false;
        }

        private CurrencyMode SelectedCurrency =>
            CurrencyEur.IsChecked == true ? CurrencyMode.EUR :
            CurrencyUsd.IsChecked == true ? CurrencyMode.USD :
            CurrencyMode.GBP;

        private void OnCurrencyToggled(ToggleButton source, CurrencyMode mode)
        {
            if (_suppressCurrencyEvents) return;
            if (source.IsChecked != true)
            {
                return;
            }

            _suppressCurrencyEvents = true;
            CurrencyGbp.IsChecked = mode == CurrencyMode.GBP;
            CurrencyEur.IsChecked = mode == CurrencyMode.EUR;
            CurrencyUsd.IsChecked = mode == CurrencyMode.USD;
            _suppressCurrencyEvents = false;
        }

        // ---------------- LOGGING ----------------
        private void AppendLog(string msg)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                OutputBox.Text += line + Environment.NewLine;
                OutputBox.CaretIndex = OutputBox.Text.Length;
            });
        }

        // ---------------- START BUTTON ----------------
        private async void StartButton_Click(object? sender, RoutedEventArgs e)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select spreadsheet(s) to update",
                AllowMultiple = true,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Spreadsheets (*.xlsx, *.ods)") { Patterns = new[] { "*.xlsx", "*.ods" } },
                    new FilePickerFileType("Excel (*.xlsx)") { Patterns = new[] { "*.xlsx" } },
                    new FilePickerFileType("LibreOffice / OpenOffice (*.ods)") { Patterns = new[] { "*.ods" } }
                }
            });

            if (files.Count == 0)
                return;

            await RunUpdatesAsync(files.Select(f => f.Path.LocalPath).ToList());
        }

        private void ShowUpdateRecent(IReadOnlyList<string> files)
        {
            var menu = new MenuFlyout();
            foreach (string file in files)
            {
                var item = new MenuItem { Header = System.IO.Path.GetFileName(file) };
                ToolTip.SetTip(item, file);
                item.Click += async (_, __) => await RunUpdatesAsync(new[] { file });
                menu.Items.Add(item);
            }

            UpdateRecentButton.Flyout = files.Count > 0 ? menu : null;
            UpdateRecentButton.IsEnabled = files.Count > 0 && StartButton.IsEnabled;

            // The Collection tab adds a file to the recent list whenever it opens one, so this also follows it.
            ShowUpdateCurrent();
        }

        // "Update <file>" for the spreadsheet open on the Collection tab.
        private void ShowUpdateCurrent()
        {
            string? path = Collection.CurrentPath;
            UpdateCurrentButton.Content = path == null
                ? "Update Loaded File"
                : $"Update {System.IO.Path.GetFileNameWithoutExtension(path)}";
            ToolTip.SetTip(UpdateCurrentButton, path == null
                ? "Open a spreadsheet on the Collection tab first"
                : $"Update the prices in the spreadsheet open on the Collection tab ({path})");
            UpdateCurrentButton.IsEnabled = path != null && StartButton.IsEnabled;
        }

        private async Task RunUpdatesAsync(IReadOnlyList<string> paths)
        {
            if (!StartButton.IsEnabled)
                return;

            StartButton.IsEnabled = UpdateRecentButton.IsEnabled = UpdateCurrentButton.IsEnabled = false;
            try
            {
                OutputBox.Text = string.Empty;
                var selectedPriceType = ((PriceTypeItem)PriceTypeCombo.SelectedItem!).Value;
                var selectedCurrency = SelectedCurrency;
                var selectedGame = ((GameItem)GameCombo.SelectedItem!).Value;
                var selectedSource = ((PriceSourceItem)PriceSourceCombo.SelectedItem!).Value;

                _config = AppConfig.Load();
                _config.CurrencyMode = selectedCurrency;
                _config.PriceType = selectedPriceType;
                _config.DefaultGame = selectedGame;
                _config.PriceSource = selectedSource;
                _config.EmbedImages = ImagesCheck.IsChecked == true;
                _config.Save();

                foreach (string path in paths)
                {
                    AppendLog($"Starting Update: {path}");

                    await Task.Run(() =>
                    {
                        new PriceUpdater(AppendLog, _config, selectedCurrency, selectedPriceType, selectedGame, priceSourceOverride: selectedSource).Run(path);
                    });

                    Collection.AddRecent(path);
                }

                AppendLog("All files complete.");

                string last = paths[^1];
                if (Collection.CurrentPath == null || PathsEqual(Collection.CurrentPath, last))
                    _ = Collection.LoadAsync(last);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR: " + ex);
            }
            finally
            {
                StartButton.IsEnabled = true;
                UpdateRecentButton.IsEnabled = Collection.RecentFiles.Count > 0;
                ShowUpdateCurrent();
            }
        }

        private static bool PathsEqual(string a, string b) =>
            string.Equals(System.IO.Path.GetFullPath(a), System.IO.Path.GetFullPath(b),
                RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch
            {
                try
                {
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                        Process.Start("xdg-open", url);
                    else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                        Process.Start("open", url);
                }
                catch
                {
                }
            }
        }
    }
}
