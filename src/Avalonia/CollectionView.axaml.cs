using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform.Storage;
using PlutoPrice_Updater.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater
{
    public sealed class CardTile : INotifyPropertyChanged
    {
        private bool _isSelected;

        public event PropertyChangedEventHandler? PropertyChanged;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        private static readonly IBrush OwnedBrush = new ImmutableSolidColorBrush(Color.Parse("#00B050"));
        private static readonly IBrush UpgradeBrush = new ImmutableSolidColorBrush(Color.Parse("#0070C0"));
        private static readonly IBrush NotOwnedBrush = new ImmutableSolidColorBrush(Color.Parse("#C00000"));
        private static readonly IBrush GradedBrush = new ImmutableSolidColorBrush(Color.Parse("#7030A0"));
        private static readonly IBrush WhiteBrush = new ImmutableSolidColorBrush(Colors.White);
        private static readonly IBrush GoldBrush = new ImmutableSolidColorBrush(Color.Parse("#FFD966"));
        private static readonly IBrush NoBrush = new ImmutableSolidColorBrush(Colors.Transparent);

        public CardTile(CardEntry card, string currency)
        {
            Card = card;

            Title = FirstNonEmpty(card.Name, card.SetCode, card.SetName, $"Row {card.Row}");
            Subtitle = card.Name.Length > 0
                ? Join(" · ", card.SetCode, card.SetName)
                : (card.SetCode.Length > 0 ? card.SetName : string.Empty);
            Meta = Join(" · ", card.Rarity, card.Game, card.ReleaseDate);

            PriceText = card.Price is { } p ? Money(p, currency) : "No price";
            BoughtText = card.Pulled ? "Pulled"
                : card.BoughtFor is { } b ? $"Bought for {Money(b, currency)}"
                : string.Empty;

            EditionText = card.Status switch
            {
                CardStatus.NotOwned => "Not owned",
                _ when card.Edition.Length > 0 => card.Edition,
                CardStatus.NeedsUpgrade => "Upgrade",
                _ => "Owned"
            };

            VersionText = Join(" · ", ShortEdition(card.EditionWanted),
                card.Rarity.Contains("Reverse", StringComparison.OrdinalIgnoreCase) ? "Reverse Holo" : "");

            string grade = card.Edition.Replace(" ", "").ToUpperInvariant();
            bool psa10 = card.Status == CardStatus.Owned && grade == "PSA 10";
            bool psa9 = card.Status == CardStatus.Owned && grade == "PSA 9";

            StatusBrush = card.Status switch
            {
                CardStatus.NotOwned => NotOwnedBrush,
                CardStatus.NeedsUpgrade => UpgradeBrush,
                _ when psa10 || psa9 => GradedBrush,
                _ => OwnedBrush
            };
            BadgeForeground = psa10 ? GoldBrush : WhiteBrush;
            BadgeBorder = psa10 ? GoldBrush : NoBrush;

            string statusText = card.Status switch
            {
                CardStatus.Owned => "Owned",
                CardStatus.NeedsUpgrade => "Owned - needs upgrade",
                _ => "Not owned"
            };

            Tooltip = string.Join(Environment.NewLine, new[]
            {
                Join(" · ", card.Name, card.SetCode),
                card.SetName,
                Join(" · ", card.Rarity, card.Game),
                card.EditionWanted.Length > 0 ? $"Edition wanted: {card.EditionWanted}" : "",
                card.ReleaseDate.Length > 0 ? $"Released {card.ReleaseDate}" : "",
                $"{statusText}{(card.Edition.Length > 0 && card.Status != CardStatus.NotOwned ? $" ({card.Edition})" : "")}",
                card.PriceUpdated.Length > 0 ? $"Price updated {card.PriceUpdated}" : "",
                card.CardmarketId is { } id ? $"Cardmarket ID {id}" : "",
                $"Spreadsheet row {card.Row}"
            }.Where(s => s.Length > 0));

            if (card.Image != null)
            {
                try
                {
                    using var ms = new MemoryStream(card.Image);
                    Image = Bitmap.DecodeToWidth(ms, 360);
                }
                catch
                {
                    Image = null;
                }
            }

            SearchText = string.Join(' ', card.Name, card.SetName, card.SetCode, card.Rarity, card.Pulled ? "pulled" : "",
                card.Game, card.Edition, card.EditionWanted, card.CardmarketId?.ToString() ?? "").ToLowerInvariant();
        }

        public CardEntry Card { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public string Meta { get; }
        public string PriceText { get; }
        public string BoughtText { get; }
        public bool HasBought => BoughtText.Length > 0;
        public string EditionText { get; }
        public string VersionText { get; }
        public bool HasVersion => VersionText.Length > 0;
        public IBrush StatusBrush { get; }
        public IBrush BadgeForeground { get; }
        public IBrush BadgeBorder { get; }
        public string Tooltip { get; }
        public Bitmap? Image { get; }
        public bool HasImage => Image != null;
        internal string SearchText { get; }

        internal static string Money(decimal value, string currency)
        {
            string n = value.ToString("#,0.00", CultureInfo.InvariantCulture);
            if (currency.Length == 0) return n;
            return currency.Length == 1 ? currency + n : $"{n} {currency}";
        }

        private static string ShortEdition(string edition)
        {
            string e = edition.Trim();
            if (e.Length == 0 || e == "✔" || CollectionReader.IsCross(e)) return string.Empty;
            if (e.StartsWith("1st", StringComparison.OrdinalIgnoreCase)) return "1st Edition";
            if (e.Equals("Unlimited", StringComparison.OrdinalIgnoreCase)) return "Unlimited";
            if (e.StartsWith("Limited", StringComparison.OrdinalIgnoreCase)) return "LIMITED EDITION";
            return e;
        }

        private static string FirstNonEmpty(params string[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty;

        private static string Join(string sep, params string[] parts) =>
            string.Join(sep, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    public sealed class AddResult : INotifyPropertyChanged
    {
        private Bitmap? _thumb;

        public AddResult(CardPrinting card) => Card = card;

        public CardPrinting Card { get; private set; }

        internal void MarkInSheet(int row)
        {
            Card = Card with { InSheetRow = row };
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Card)));
        }

        public Bitmap? Thumb
        {
            get => _thumb;
            set
            {
                _thumb = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumb)));
                ThumbLoaded?.Invoke(this);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        internal event Action<AddResult>? ThumbLoaded;
    }

    public partial class CollectionView : UserControl
    {
        private const string AllGames = "All games";

        private sealed record SortItem(string Text, Func<IEnumerable<CardTile>, IEnumerable<CardTile>> Apply)
        {
            public override string ToString() => Text;
        }

        private readonly List<SortItem> _sorts = new()
        {
            new("Spreadsheet order", t => t.OrderBy(x => x.Card.Row)),
            new("Price: high to low", t => t.OrderByDescending(x => x.Card.Price ?? -1m)),
            new("Price: low to high", t => t.OrderBy(x => x.Card.Price ?? decimal.MaxValue)),
            new("Release date", t => t.OrderBy(x => ParseDate(x.Card.ReleaseDate) ?? DateTime.MaxValue)),
            new("Set name", t => t.OrderBy(x => x.Card.SetName, StringComparer.CurrentCultureIgnoreCase)
                                  .ThenBy(x => x.Card.SetCode, StringComparer.CurrentCultureIgnoreCase)),
            new("Status", t => t.OrderBy(x => x.Card.Status switch
            {
                CardStatus.NotOwned => 0,
                CardStatus.NeedsUpgrade => 1,
                _ => 2
            }).ThenByDescending(x => x.Card.Price ?? -1m)),
        };

        private CollectionData? _data;
        private List<CardTile> _tiles = new();
        private string? _path;

        public string? CurrentPath => _path;
        private bool _suppressRefresh;
        private CardTile? _selected;
        private bool _saving;

        public CollectionView()
        {
            InitializeComponent();

            SortCombo.ItemsSource = _sorts;
            SortCombo.SelectedIndex = 0;
            GameFilter.ItemsSource = new[] { AllGames };
            GameFilter.SelectedIndex = 0;

            OpenButton.Click += async (_, __) => await PickAndOpenAsync();
            NewButton.Click += async (_, __) => await NewCollectionAsync();
            RemoveButton.Click += (_, __) => ShowRemoveConfirm(true);
            RemoveNoButton.Click += (_, __) => ShowRemoveConfirm(false);
            RemoveYesButton.Click += async (_, __) => await RemoveAsync();
            ShowRecent(AppConfig.Load().RecentFiles);
            ReloadButton.Click += async (_, __) => { if (_path != null) await LoadAsync(_path); };
            SetUpAddCard();

            SearchBox.TextChanged += (_, __) => Refresh();
            GameFilter.SelectionChanged += (_, __) => Refresh();
            SortCombo.SelectionChanged += (_, __) => Refresh();
            ShowOwned.IsCheckedChanged += (_, __) => Refresh();
            ShowUpgrade.IsCheckedChanged += (_, __) => Refresh();
            ShowNotOwned.IsCheckedChanged += (_, __) => Refresh();

            ShowPricesToggle.IsChecked = AppConfig.Load().ShowPrices;
            CardList.Classes.Set("hidePrices", ShowPricesToggle.IsChecked != true);
            ShowPricesToggle.IsCheckedChanged += (_, __) =>
            {
                bool show = ShowPricesToggle.IsChecked == true;
                CardList.Classes.Set("hidePrices", !show);
                var cfg = AppConfig.Load();
                cfg.ShowPrices = show;
                cfg.Save();
            };

            OnlyUpgradeButton.Click += (_, __) => SetStatusFilter(false, true, false);
            OnlyNotOwnedButton.Click += (_, __) => SetStatusFilter(false, false, true);
            ShowAllButton.Click += (_, __) => SetStatusFilter(true, true, true);

            CardList.AddHandler(TappedEvent, (_, e) =>
            {
                if (e.Source is Control { DataContext: CardTile tile })
                    Select(tile);
            });

            EditorCloseButton.Click += (_, __) => Select(null);
            RevertButton.Click += (_, __) => FillEditor();
            SaveButton.Click += async (_, __) => await SaveAsync();
            ImageButton.Click += async (_, __) => await AddImageAsync();
            PulledCheck.IsCheckedChanged += (_, __) =>
            {
                bool pulled = PulledCheck.IsChecked == true;
                BoughtBox.IsEnabled = !pulled;
                if (pulled) BoughtBox.Text = string.Empty;
            };

            QuickTick.Click += (_, __) => SetEdition("✔");
            QuickFirst.Click += (_, __) => SetEdition("1st Edition");
            QuickLimited.Click += (_, __) => SetEdition("LIMITED EDITION");
            QuickUnlimited.Click += (_, __) => SetEdition("Unlimited");
            QuickCross.Click += (_, __) => SetEdition("✖");

            BoughtBox.KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; await SaveAsync(); }
            };
            KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Escape && AddOverlay.IsVisible) { e.Handled = true; await CloseAddCardAsync(); }
                else if (e.Key == Key.Escape && _selected != null) { e.Handled = true; Select(null); }
            };
        }

        private void Select(CardTile? tile)
        {
            if (_selected != null) _selected.IsSelected = false;
            _selected = tile;
            if (tile != null) tile.IsSelected = true;

            EditorPanel.IsVisible = tile != null;
            EditorMessage.Text = string.Empty;
            FillEditor();
        }

        private void FillEditor()
        {
            var tile = _selected;
            if (tile == null || _data == null) return;
            var card = tile.Card;

            EditorImage.Source = tile.Image;
            EditorImage.IsVisible = tile.HasImage;
            EditorNoImage.IsVisible = !tile.HasImage;
            ImageButton.Content = tile.HasImage ? "Replace image..." : "Add image...";
            EditorTitle.Text = tile.Title;
            EditorSubtitle.Text = tile.Subtitle;
            EditorMeta.Text = tile.Meta;
            EditorPrice.Text = tile.PriceText;

            var exist = EditionsThatExist(card);
            bool Offered(string e) => exist == null
                || !CardSearch.PrintingEditions.Contains(e, StringComparer.OrdinalIgnoreCase)
                || exist.Contains(e, StringComparer.OrdinalIgnoreCase)
                || e.Equals(card.Edition, StringComparison.OrdinalIgnoreCase);
            var editions = CollectionReader.StandardEditions.Where(Offered).ToList();
            foreach (var e in _tiles.Select(t => t.Card.Edition).Where(e => e.Length > 0 && Offered(e)))
                if (!editions.Contains(e))
                    editions.Add(e);
            if (card.Edition.Length > 0 && !editions.Contains(card.Edition))
                editions.Add(card.Edition);
            EditionCombo.ItemsSource = editions;
            QuickFirst.IsVisible = Offered("1st Edition");
            QuickLimited.IsVisible = Offered("LIMITED EDITION");
            QuickUnlimited.IsVisible = Offered("Unlimited");
            EditionCombo.SetValue(ToolTip.TipProperty, exist == null ? null
                : exist.Count == 0 ? "The card database says this card has no 1st Edition, Limited or Unlimited versions"
                : $"The card database says this card was printed as: {string.Join(", ", exist)}");
            EditionCombo.SelectedItem = card.Edition.Length > 0 ? card.Edition : null;

            string cur = _data.CurrencySymbol;
            BoughtLabel.Text = cur.Length > 0 ? $"Bought for ({cur})" : "Bought for";
            BoughtBox.Text = card.BoughtFor?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
            PulledCheck.IsChecked = card.Pulled;
            BoughtBox.IsEnabled = !card.Pulled;
            EditorMessage.Text = string.Empty;
            ShowRemoveConfirm(false);
        }

        private void ShowRemoveConfirm(bool show)
        {
            RemoveButton.IsVisible = !show;
            RemoveConfirm.IsVisible = show;
            if (show && _selected != null)
            {
                RemoveText.Text = $"Remove {_selected.Title} from the spreadsheet? Its row is deleted and the cards below move up. A backup is made first.";
                Avalonia.Threading.Dispatcher.UIThread.Post(() => RemoveConfirm.BringIntoView(), Avalonia.Threading.DispatcherPriority.Loaded);
            }
        }

        private async Task RemoveAsync()
        {
            var tile = _selected;
            if (tile == null || _data == null || _path == null || _saving) return;

            _saving = true;
            RemoveYesButton.IsEnabled = SaveButton.IsEnabled = false;
            ShowEditorMessage("Removing...", error: false);
            try
            {
                string path = _path;
                var card = tile.Card;
                int retention = AppConfig.Load().BackupRetentionCount;
                await Task.Run(() => CollectionWriter.RemoveCard(path, card, retention));

                Select(null);
                await LoadAsync(path);
            }
            catch (Exception ex)
            {
                ShowRemoveConfirm(false);
                ShowEditorMessage(ex.Message, error: true);
            }
            finally
            {
                _saving = false;
                RemoveYesButton.IsEnabled = SaveButton.IsEnabled = true;
            }
        }

        public async Task NewCollectionAsync()
        {
            var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storage == null) return;

            var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save the new collection as",
                SuggestedFileName = "My Collection.ods",
                DefaultExtension = "ods",
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("LibreOffice / OpenOffice (*.ods)") { Patterns = new[] { "*.ods" } }
                }
            });
            if (file == null) return;

            string path = file.Path.LocalPath;
            if (!path.EndsWith(".ods", StringComparison.OrdinalIgnoreCase))
                path += ".ods";

            try
            {
                await Task.Run(() => CollectionWriter.CreateCollection(path));
            }
            catch (Exception ex)
            {
                Select(null);
                _data = null;
                _tiles = new();
                UpdateStaleIndicator();
                CardList.ItemsSource = null;
                EmptyText.Text = $"Could not make {Path.GetFileName(path)}:{Environment.NewLine}{ex.Message}";
                EmptyPanel.IsVisible = true;
                return;
            }

            Select(null);
            await LoadAsync(path);
        }

        private IReadOnlyList<string>? EditionsThatExist(CardEntry card)
        {
            try
            {
                lock (_cardDbLock)
                {
                    _cardDb ??= CardDatabase.TryOpen();
                    if (_cardDb == null)
                        return null;
                    var game = GameTypeExtensions.ParseGame(card.Game) ?? SheetGame;
                    return _cardDb.EditionsFor(game, card.CardmarketId, card.TcgplayerId, card.SetCode, card.Rarity, card.EditionWanted);
                }
            }
            catch
            {
                return null;
            }
        }

        private GameType SheetGame =>
            _tiles.Select(t => GameTypeExtensions.ParseGame(t.Card.Game))
                .Where(g => g != null).GroupBy(g => g!.Value)
                .OrderByDescending(g => g.Count()).Select(g => (GameType?)g.Key).FirstOrDefault()
                ?? AppConfig.Load().DefaultGame;

        private void SetEdition(string edition)
        {
            var items = EditionCombo.ItemsSource as List<string>;
            if (items != null && !items.Contains(edition))
            {
                items.Add(edition);
                EditionCombo.ItemsSource = items.ToList();
            }
            EditionCombo.SelectedItem = edition;
        }

        private async Task SaveAsync()
        {
            var tile = _selected;
            if (tile == null || _data == null || _path == null || _saving) return;

            string edition = EditionCombo.SelectedItem as string ?? string.Empty;
            string boughtText = (BoughtBox.Text ?? string.Empty).Trim();
            bool pulled = PulledCheck.IsChecked == true || CollectionReader.IsPulled(boughtText);
            decimal? bought = null;
            if (!pulled && boughtText.Length > 0)
            {
                bought = CollectionReader.ParseMoney(boughtText);
                if (bought == null)
                {
                    ShowEditorMessage("Bought for needs to be a number, like 50 or 49.99, or tick Pulled it myself.", error: true);
                    return;
                }
            }

            _saving = true;
            SaveButton.IsEnabled = false;
            ShowEditorMessage("Saving...", error: false);
            try
            {
                string path = _path;
                var card = tile.Card;
                int retention = AppConfig.Load().BackupRetentionCount;
                string cur = _data.CurrencySymbol;

                var newTile = await Task.Run(() =>
                {
                    var updated = CollectionWriter.Update(path, card, edition, bought, pulled, retention);
                    return new CardTile(updated, cur);
                });

                if (ReplaceTile(tile, newTile, path))
                    ShowEditorMessage("Saved to the spreadsheet.", error: false);
            }
            catch (Exception ex)
            {
                ShowEditorMessage(ex.Message, error: true);
            }
            finally
            {
                _saving = false;
                SaveButton.IsEnabled = true;
            }
        }

        private bool ReplaceTile(CardTile oldTile, CardTile newTile, string path)
        {
            int idx = _tiles.IndexOf(oldTile);
            if (idx < 0 || _path != path) return false;

            _tiles[idx] = newTile;
            oldTile.IsSelected = false;
            newTile.IsSelected = true;
            _selected = newTile;

            UpdateSummary();
            Refresh(resetScroll: false);
            FillEditor();
            return true;
        }

        private async Task AddImageAsync()
        {
            var tile = _selected;
            if (tile == null || _data == null || _path == null || _saving) return;

            var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storage == null) return;

            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = $"Choose an image for {tile.Title}",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Images (*.jpg, *.png, *.webp, *.bmp, *.gif)")
                    {
                        Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.webp", "*.bmp", "*.gif" }
                    }
                }
            });
            if (files.Count == 0) return;

            _saving = true;
            SaveButton.IsEnabled = ImageButton.IsEnabled = false;
            ShowEditorMessage("Adding image...", error: false);
            try
            {
                string path = _path;
                string imagePath = files[0].Path.LocalPath;
                var card = tile.Card;
                int retention = AppConfig.Load().BackupRetentionCount;
                string cur = _data.CurrencySymbol;

                var newTile = await Task.Run(() =>
                {
                    byte[] image = PrepareImage(File.ReadAllBytes(imagePath));
                    var updated = CollectionWriter.SetImage(path, card, image, retention);
                    return new CardTile(updated, cur);
                });

                if (ReplaceTile(tile, newTile, path))
                    ShowEditorMessage("Image added to the spreadsheet.", error: false);
            }
            catch (Exception ex)
            {
                ShowEditorMessage(ex.Message, error: true);
            }
            finally
            {
                _saving = false;
                SaveButton.IsEnabled = ImageButton.IsEnabled = true;
            }
        }

        private static byte[] PrepareImage(byte[] data)
        {
            const int maxWidth = 600;
            const int maxBytes = 1_000_000;

            bool usable = ImageInfo.IsImage(data);
            bool tooBig = data.Length > maxBytes
                || (ImageInfo.TryGetSize(data, out int w, out _) && w > maxWidth);
            if (usable && !tooBig)
                return data;

            Bitmap bitmap;
            try
            {
                using (var probe = new MemoryStream(data))
                    bitmap = new Bitmap(probe);

                if (bitmap.PixelSize.Width > maxWidth)
                {
                    bitmap.Dispose();
                    using var ms = new MemoryStream(data);
                    bitmap = Bitmap.DecodeToWidth(ms, maxWidth, BitmapInterpolationMode.HighQuality);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("That file couldn't be read as an image.", ex);
            }

            using (bitmap)
            using (var output = new MemoryStream())
            {
                bitmap.Save(output, PngBitmapEncoderOptions.Default);
                return output.ToArray();
            }
        }

        private void ShowEditorMessage(string text, bool error)
        {
            EditorMessage.Text = text;
            EditorMessage.Foreground = new SolidColorBrush(Color.Parse(error ? "#F08080" : "#8FD18F"));
        }

        public async Task PickAndOpenAsync()
        {
            var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storage == null) return;

            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select a spreadsheet to view",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Spreadsheets (*.xlsx, *.ods)") { Patterns = new[] { "*.xlsx", "*.ods" } },
                    new FilePickerFileType("Excel (*.xlsx)") { Patterns = new[] { "*.xlsx" } },
                    new FilePickerFileType("LibreOffice / OpenOffice (*.ods)") { Patterns = new[] { "*.ods" } }
                }
            });

            if (files.Count > 0)
                await LoadAsync(files[0].Path.LocalPath);
        }

        private static readonly string[] SheetDateFormats = { "yyyy-MM-dd", "dd/MM/yyyy", "dd.MM.yyyy", "d/M/yyyy", "d.M.yyyy" };

        private static DateTime? ParseSheetDate(string text)
        {
            string t = text.Trim();
            if (t.Length == 0)
                return null;
            if (DateTime.TryParseExact(t, SheetDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
                return exact.Date;
            if (DateTime.TryParse(t, CultureInfo.CurrentCulture, DateTimeStyles.None, out var loose))
                return loose.Date;
            return null;
        }

        private void UpdateStaleIndicator()
        {
            if (_data == null)
            {
                StaleIndicator.IsVisible = false;
                return;
            }

            DateTime? latest = _data.Cards
                .Select(c => ParseSheetDate(c.PriceUpdated))
                .Where(d => d != null)
                .DefaultIfEmpty(null)
                .Max();

            bool stale = latest == null || latest.Value < DateTime.Now.Date;
            StaleIndicator.IsVisible = stale;
            if (!stale)
                return;

            StaleText.Text = "Prices not updated today";
            ToolTip.SetTip(StaleIndicator, latest == null
                ? "No price update date found in this sheet"
                : $"Last price update: {latest.Value:yyyy-MM-dd}");
        }

        public async Task LoadAsync(string path)
        {
            OpenButton.IsEnabled = ReloadButton.IsEnabled = false;
            EmptyText.Text = "Loading...";
            EmptyPanel.IsVisible = true;
            RecentSection.IsVisible = false;
            CardList.ItemsSource = null;

            try
            {
                var (data, tiles) = await Task.Run(() =>
                {
                    var d = CollectionReader.Read(path);
                    return (d, d.Cards.Select(c => new CardTile(c, d.CurrencySymbol)).ToList());
                });

                _data = data;
                _tiles = tiles;
                _path = path;
                AddRecent(path);

                FileText.Text = Path.GetFileName(path) +
                        (data.SheetName.Length > 0 ? $" - {data.SheetName}" : "");
                ToolTip.SetTip(FileText, path);
                UpdateStaleIndicator();

                int? selectedRow = _selected?.Card.Row;
                _selected = null;

                PopulateGames();
                UpdateSummary();
                Refresh();

                Select(selectedRow is { } row ? _tiles.FirstOrDefault(t => t.Card.Row == row) : null);
            }
            catch (Exception ex)
            {
                _data = null;
                _tiles = new();
                UpdateStaleIndicator();
                Select(null);
                EmptyText.Text = $"Could not open {Path.GetFileName(path)}:{Environment.NewLine}{ex.Message}";
                EmptyPanel.IsVisible = true;
            }
            finally
            {
                OpenButton.IsEnabled = true;
                ReloadButton.IsEnabled = _path != null;
                AddCardButton.IsEnabled = _data != null;
                RecentSection.IsVisible = _data == null && _recent.Count > 0;
            }
        }

        public event Action<IReadOnlyList<string>>? RecentFilesChanged;

        public IReadOnlyList<string> RecentFiles => _recent;

        public void AddRecent(string path) => ShowRecent(AppConfig.AddRecentFile(path));

        private List<string> _recent = new();

        private void ShowRecent(IEnumerable<string> files)
        {
            _recent = files.Where(f => !string.IsNullOrWhiteSpace(f) && File.Exists(f)).ToList();

            RecentList.Children.Clear();
            var menu = new MenuFlyout();

            foreach (string file in _recent)
            {
                string name = Path.GetFileName(file);
                string folder = Path.GetDirectoryName(file) ?? string.Empty;

                var row = new Button
                {
                    Classes = { "recent" },
                    Content = new StackPanel
                    {
                        Spacing = 2,
                        Children =
                        {
                            new TextBlock { Text = name, Foreground = Brushes.White, FontWeight = FontWeight.SemiBold,
                                            TextTrimming = TextTrimming.CharacterEllipsis },
                            new TextBlock { Text = folder, Classes = { "muted" },
                                            TextTrimming = TextTrimming.CharacterEllipsis }
                        }
                    }
                };
                ToolTip.SetTip(row, file);
                row.Click += async (_, __) => await LoadAsync(file);
                RecentList.Children.Add(row);

                var item = new MenuItem { Header = name };
                ToolTip.SetTip(item, file);
                item.Click += async (_, __) => await LoadAsync(file);
                menu.Items.Add(item);
            }

            if (_recent.Count > 0)
            {
                menu.Items.Add(new Separator());
                var clear = new MenuItem { Header = "Clear recent spreadsheets" };
                clear.Click += (_, __) =>
                {
                    AppConfig.ClearRecentFiles();
                    ShowRecent(Array.Empty<string>());
                };
                menu.Items.Add(clear);
            }

            RecentButton.Flyout = _recent.Count > 0 ? menu : null;
            RecentButton.IsEnabled = _recent.Count > 0;
            RecentSection.IsVisible = _data == null && _recent.Count > 0;
            RecentFilesChanged?.Invoke(_recent);
        }

        private void PopulateGames()
        {
            var current = GameFilter.SelectedItem as string;
            var games = _tiles.Select(t => t.Card.Game)
                .Where(g => g.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            var items = new List<string> { AllGames };
            items.AddRange(games);

            _suppressRefresh = true;
            GameFilter.ItemsSource = items;
            GameFilter.SelectedItem = current != null && items.Contains(current) ? current : AllGames;
            GameFilter.IsVisible = games.Count > 1;
            _suppressRefresh = false;
        }

        private void SetStatusFilter(bool owned, bool upgrade, bool notOwned)
        {
            _suppressRefresh = true;
            ShowOwned.IsChecked = owned;
            ShowUpgrade.IsChecked = upgrade;
            ShowNotOwned.IsChecked = notOwned;
            _suppressRefresh = false;
            Refresh();
        }

        private void Refresh() => Refresh(resetScroll: true);

        private void Refresh(bool resetScroll)
        {
            if (_suppressRefresh || _data == null)
                return;

            string search = (SearchBox.Text ?? string.Empty).Trim().ToLowerInvariant();
            string? game = GameFilter.SelectedItem as string;
            bool owned = ShowOwned.IsChecked == true;
            bool upgrade = ShowUpgrade.IsChecked == true;
            bool notOwned = ShowNotOwned.IsChecked == true;

            IEnumerable<CardTile> q = _tiles.Where(t => t.Card.Status switch
            {
                CardStatus.Owned => owned,
                CardStatus.NeedsUpgrade => upgrade,
                _ => notOwned
            });

            if (game != null && game != AllGames)
                q = q.Where(t => string.Equals(t.Card.Game, game, StringComparison.OrdinalIgnoreCase));

            if (search.Length > 0)
            {
                var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                q = q.Where(t => words.All(w => t.SearchText.Contains(w)));
            }

            var sort = SortCombo.SelectedItem as SortItem ?? _sorts[0];
            var shown = sort.Apply(q).ToList();

            var offset = CardScroller.Offset;
            CardList.ItemsSource = shown;
            if (resetScroll)
                CardScroller.Offset = default;
            else
                Avalonia.Threading.Dispatcher.UIThread.Post(() => CardScroller.Offset = offset,
                    Avalonia.Threading.DispatcherPriority.Loaded);

            string cur = _data.CurrencySymbol;
            ShowingText.Text = $"{shown.Count} of {_tiles.Count} cards";
            ShownValueText.Text = CardTile.Money(shown.Sum(t => t.Card.Price ?? 0m), cur);

            EmptyPanel.IsVisible = shown.Count == 0;
            RecentSection.IsVisible = false;
            EmptyText.Text = _tiles.Count == 0
                ? "No cards in this spreadsheet yet. Press + Add card to search for cards and add them."
                : "No cards match these filters.";
        }

        private void UpdateSummary()
        {
            if (_data == null) return;
            string cur = _data.CurrencySymbol;

            int ownedCount = _tiles.Count(t => t.Card.Status == CardStatus.Owned);
            int upgradeCount = _tiles.Count(t => t.Card.Status == CardStatus.NeedsUpgrade);
            int notOwnedCount = _tiles.Count(t => t.Card.Status == CardStatus.NotOwned);

            OwnedChipText.Text = $"Owned ({ownedCount})";
            UpgradeChipText.Text = $"Needs upgrade ({upgradeCount})";
            NotOwnedChipText.Text = $"Not owned ({notOwnedCount})";

            Avalonia.Threading.Dispatcher.UIThread.Post(FilterBar.InvalidateArrange,
                Avalonia.Threading.DispatcherPriority.Background);

            OwnedValueText.Text = CardTile.Money(
                _tiles.Where(t => t.Card.Status != CardStatus.NotOwned).Sum(t => t.Card.Price ?? 0m), cur);
            SpentText.Text = CardTile.Money(_tiles.Sum(t => t.Card.BoughtFor ?? 0m), cur);

            var pulled = _tiles.Where(t => t.Card.Pulled).ToList();
            PulledStat.IsVisible = pulled.Count > 0;
            PulledText.Text = $"{pulled.Count} worth {CardTile.Money(pulled.Sum(t => t.Card.Price ?? 0m), cur)}";
            ToCompleteText.Text = CardTile.Money(
                _tiles.Where(t => t.Card.Status == CardStatus.NotOwned).Sum(t => t.Card.Price ?? 0m), cur);
            PercentText.Text = _tiles.Count == 0
                ? "-"
                : $"{(double)(ownedCount + upgradeCount) / _tiles.Count:P0} ({ownedCount + upgradeCount}/{_tiles.Count})";
        }

        private static readonly GameType[] AddGames = { GameType.YuGiOh, GameType.Pokemon, GameType.MTG };
        private static readonly HttpClient Http = CreateHttp();
        private CardDatabase? _cardDb;
        private bool _cardDbChecked;
        private readonly List<(CardPrinting Card, int Row)> _addedThisSession = new();
        private CardPictures? _pictures;
        private readonly object _cardDbLock = new();
        private readonly Avalonia.Threading.DispatcherTimer _addSearchTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
        private int _addSearchVersion;
        private int _lastAddedRow;
        private bool _adding;

        private static HttpClient CreateHttp()
        {
            var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PlutoPriceUpdater/1.0 (+https://github.com/ProfessorShroom/PlutoPriceUpdater)");
            return http;
        }

        private void SetUpAddCard()
        {
            AddGameCombo.ItemsSource = AddGames.Select(g => g.DisplayName()).ToList();
            AddGameCombo.SelectedIndex = 0;

            AddCardButton.Click += async (_, __) => await OpenAddCardAsync();
            AddCloseButton.Click += async (_, __) => await CloseAddCardAsync();
            AddButton.Click += async (_, __) => await AddSelectedCardAsync();
            AddOverlay.PointerPressed += async (_, e) =>
            {
                if (e.Source == AddOverlay) await CloseAddCardAsync();
            };

            AddSearchBox.TextChanged += (_, __) => { _addSearchTimer.Stop(); _addSearchTimer.Start(); };
            AddGameCombo.SelectionChanged += (_, __) => { _addSearchTimer.Stop(); _addSearchTimer.Start(); };
            _addSearchTimer.Tick += async (_, __) => { _addSearchTimer.Stop(); await RunAddSearchAsync(); };

            AddResults.SelectionChanged += (_, __) =>
            {
                AddButton.IsEnabled = AddResults.SelectedItem is AddResult && !_adding;
                ShowAddPreview();
                if (AddResults.SelectedItem is AddResult { Thumb: null } picked)
                    _ = LoadThumbAsync(picked);
            };
            AddResults.DoubleTapped += async (_, __) => await AddSelectedCardAsync();
            AddResults.KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; await AddSelectedCardAsync(); }
            };
            AddSearchBox.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Down && AddResults.ItemCount > 0)
                {
                    e.Handled = true;
                    AddResults.SelectedIndex = 0;
                    (AddResults.ContainerFromIndex(0) as Control)?.Focus();
                }
            };
        }

        private GameType SelectedAddGame =>
            AddGames[Math.Clamp(AddGameCombo.SelectedIndex, 0, AddGames.Length - 1)];

        private async Task OpenAddCardAsync()
        {
            if (_data == null || _path == null) return;

            Select(null);
            _lastAddedRow = 0;
            _addedThisSession.Clear();
            AddTarget.Text = $"Adds to {Path.GetFileName(_path)}, after the last card, as not owned.";
            AddMessage.Text = string.Empty;

            var sheetGame = SheetGame;
            AddGameCombo.SelectedIndex = Array.IndexOf(AddGames, sheetGame);

            AddOverlay.IsVisible = true;
            AddSearchBox.Focus();
            AddSearchBox.SelectAll();

            if (_cardDb == null || !_cardDbChecked)
            {
                AddSearchBox.IsEnabled = false;
                SetAddStatus("Checking the card database...");
                lock (_cardDbLock)
                {
                    _cardDb?.Dispose();
                    _cardDb = null;
                }
                var opened = await Task.Run(async () =>
                {
                    await CardDatabase.UpdateAsync(Http, msg => Avalonia.Threading.Dispatcher.UIThread.Post(() => SetAddStatus(msg)));
                    return CardDatabase.TryOpen();
                });
                lock (_cardDbLock)
                    _cardDb = opened;
                _cardDbChecked = opened != null;
                AddSearchBox.IsEnabled = true;
                AddSearchBox.Focus();

                if (_cardDb == null)
                {
                    SetAddStatus("The card database couldn't be downloaded, so cards can't be searched. Check your connection and try again.");
                    return;
                }
                SetAddStatus($"Card database from {_cardDb.BuiltAt:d MMM yyyy}. Type at least 2 letters to search.");
            }

            await RunAddSearchAsync();
        }

        public async Task ShowAddCardSearchAsync(GameType game, string query, string? selectSetCode = null)
        {
            await OpenAddCardAsync();
            if (!AddOverlay.IsVisible || _cardDb == null) return;

            AddGameCombo.SelectedIndex = Array.IndexOf(AddGames, game);
            AddSearchBox.Text = query;
            _addSearchTimer.Stop();
            await RunAddSearchAsync();
            _addSearchTimer.Stop();

            if (AddResults.ItemsSource is not IEnumerable<AddResult> shown) return;
            var list = shown.ToList();
            var pick = list.FirstOrDefault(r => selectSetCode != null && r.Card.SetCode.Equals(selectSetCode, StringComparison.OrdinalIgnoreCase))
                       ?? list.FirstOrDefault();
            if (pick == null) return;
            AddResults.SelectedItem = pick;
            if (pick.Thumb == null)
                await LoadThumbAsync(pick);
            ShowAddPreview();
        }

        private async Task CloseAddCardAsync()
        {
            if (!AddOverlay.IsVisible || _adding) return;
            AddOverlay.IsVisible = false;

            if (_lastAddedRow > 0 && _path != null)
            {
                int row = _lastAddedRow;
                _lastAddedRow = 0;
                await LoadAsync(_path);
                var tile = _tiles.FirstOrDefault(t => t.Card.Row == row);
                if (tile != null)
                {
                    Select(tile);
                    CardScroller.ScrollToEnd();
                }
            }
        }

        private void SetAddStatus(string text) => AddStatus.Text = text;

        private async Task RunAddSearchAsync()
        {
            var db = _cardDb;
            if (db == null || !AddOverlay.IsVisible) return;

            string query = (AddSearchBox.Text ?? string.Empty).Trim();
            int version = ++_addSearchVersion;
            if (query.Length < 2)
            {
                AddResults.ItemsSource = null;
                SetAddStatus($"Card database from {db.BuiltAt:d MMM yyyy}. Type at least 2 letters to search.");
                return;
            }

            var game = SelectedAddGame;
            const int limit = 200;
            IReadOnlyList<CardPrinting> results;
            try
            {
                results = await Task.Run(() => { lock (_cardDbLock) return db.SearchPrintings(game, query, limit); });
            }
            catch (Exception ex)
            {
                SetAddStatus($"Search failed: {ex.Message}");
                return;
            }
            if (version != _addSearchVersion) return;

            var rows = _tiles.Select(t => t.Card).Where(c => c.CardmarketId != null || c.TcgplayerId != null)
                .Select(c => (c.Row, c.CardmarketId, c.TcgplayerId, c.EditionWanted, c.Rarity))
                .Concat(_addedThisSession.Select(a => (a.Row, a.Card.CardmarketId > 0 ? (int?)a.Card.CardmarketId : null, a.Card.TcgplayerId, a.Card.EditionWanted, a.Card.Rarity)))
                .ToList();
            results = results.Select(p =>
            {
                var hit = rows.FirstOrDefault(c => CollectionWriter.IsSamePrinting(p, c.Item2, c.TcgplayerId, c.EditionWanted, c.Rarity));
                return hit.Row == 0 ? p : p with { InSheetRow = hit.Row };
            }).ToList();

            var items = results.Select(p => new AddResult(p)).ToList();
            foreach (var item in items)
                item.ThumbLoaded += loaded => { if (AddResults.SelectedItem == loaded) ShowAddPreview(); };
            AddResults.ItemsSource = items;
            _ = LoadThumbsAsync(items, version);
            SetAddStatus(results.Count == 0
                ? $"No {game.DisplayName()} cards match \"{query}\"."
                : $"{results.Count}{(results.Count >= limit ? "+" : "")} result{(results.Count == 1 ? "" : "s")}, oldest first. Add more words (set name, set code) to narrow it down.");
        }

        private async Task AddSelectedCardAsync()
        {
            if (AddResults.SelectedItem is not AddResult { Card: var card } || _path == null || _adding) return;

            _adding = true;
            AddButton.IsEnabled = false;
            ShowAddMessage("Adding...", error: false);
            try
            {
                string path = _path;
                int retention = AppConfig.Load().BackupRetentionCount;
                int row = await Task.Run(() => CollectionWriter.AddCard(path, card, retention));
                _lastAddedRow = row;
                _addedThisSession.Add((card, row));
                if (AddResults.ItemsSource is IEnumerable<AddResult> shown)
                    foreach (var item in shown.Where(i => !i.Card.IsInSheet && CollectionWriter.IsSamePrinting(i.Card,
                                 card.CardmarketId > 0 ? card.CardmarketId : null, card.TcgplayerId, card.EditionWanted, card.Rarity)))
                        item.MarkInSheet(row);
                string added = $"Added {card.Name} ({card.SetCode}{(card.EditionWanted.Length > 0 ? ", " + card.EditionWanted : "")}) as row {row}";
                ShowAddMessage(added + ". Getting its price and picture...", error: false);
                var log = new List<string>();
                try
                {
                    await Task.Run(() => new PriceUpdater(line => { lock (log) log.Add(line); }, AppConfig.Load()).Run(path, row));
                    bool priced = log.Any(l => l.StartsWith("DONE. Updated 1 ", StringComparison.Ordinal));
                    bool picture = log.Any(l => l.StartsWith("Images: 1 added", StringComparison.Ordinal));
                    ShowAddMessage(added + (priced, picture) switch
                    {
                        (true, true) => ", with its price and picture.",
                        (true, false) => ", with its price. No picture was found.",
                        (false, true) => ", with its picture. No price was found.",
                        _ => ". No price or picture was found; Update Prices will try again.",
                    }, error: false);
                }
                catch (Exception ex)
                {
                    ShowAddMessage(added + $", but its price couldn't be fetched: {ex.Message}", error: true);
                }
            }
            catch (Exception ex)
            {
                ShowAddMessage(ex.Message, error: true);
            }
            finally
            {
                _adding = false;
                AddButton.IsEnabled = AddResults.SelectedItem is AddResult;
            }
        }

        private void ShowAddPreview()
        {
            var item = AddResults.SelectedItem as AddResult;
            AddPreview.Source = item?.Thumb;
            AddPreviewText.IsVisible = item?.Thumb == null;
            AddPreviewText.Text = item == null ? "Select a card to see it larger" : "Loading picture...";
        }

        private async Task LoadThumbsAsync(List<AddResult> items, int version)
        {
            _pictures ??= new CardPictures(Http);
            foreach (var item in items.Take(60).OrderBy(i => i == AddResults.SelectedItem ? 0 : 1))
            {
                if (version != _addSearchVersion || !AddOverlay.IsVisible) return;
                if (item.Thumb != null) continue;
                await LoadThumbAsync(item);
            }
        }

        private async Task LoadThumbAsync(AddResult item)
        {
            _pictures ??= new CardPictures(Http);
            var bytes = await _pictures.GetAsync(item.Card);
            if (bytes == null || item.Thumb != null)
                return;
            try
            {
                item.Thumb = await Task.Run(() =>
                {
                    using var ms = new MemoryStream(bytes);
                    return Bitmap.DecodeToWidth(ms, 460);
                });
            }
            catch
            {
            }
        }

        private void ShowAddMessage(string text, bool error)
        {
            AddMessage.Text = text;
            AddMessage.Foreground = new SolidColorBrush(Color.Parse(error ? "#F08080" : "#8FD18F"));
        }

        private static DateTime? ParseDate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "dd.MM.yyyy", "yyyy" };
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var d)) return d;
            if (DateTime.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }
    }
}
