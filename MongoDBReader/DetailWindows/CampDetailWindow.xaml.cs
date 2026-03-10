using MongoDB.Bson;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MongoDBReader
{
    public partial class CampDetailWindow : Window
    {
        private BsonDocument _document;
        private BsonDocument _originalDocument;
        private MongoService _mongoService;

        public CampDetailWindow(BsonDocument userDoc, MongoService mongoService)
        {
            InitializeComponent();

            _document = userDoc;
            _originalDocument = _document.DeepClone().AsBsonDocument;
            _mongoService = mongoService;

            WoodBox.TextChanged  += (s, e) => HighlightResource(WoodBox , "wood" );
            StoneBox.TextChanged += (s, e) => HighlightResource(StoneBox, "stone");
            ScrapBox.TextChanged += (s, e) => HighlightResource(ScrapBox, "scrap");

            this.DataContext = _document;

            this.StateChanged += (s, e) =>
            {
                MaxButton.Content =
                    this.WindowState == WindowState.Maximized
                    ? "❐"
                    : "☐";
            };

            LoadAll();
        }

        private string GetSafeString(BsonDocument doc, string field)
        {
            return doc.Contains(field) && doc[field].IsString
                ? doc[field].AsString
                : string.Empty;
        }
        private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, "^[0-9]+$");
        }

        #region Tittle Bar
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ToggleMaximize()
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
                MaxButton.Content = "☐";
            }
            else
            {
                this.WindowState = WindowState.Maximized;
                MaxButton.Content = "❐";
            }
        }
        private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }
        #endregion

        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            RestoreOriginalDocument();
            LoadAll();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            // === UPDATE RESOURCES ===
            var resources = _document["resources"].AsBsonDocument;
            resources["wood"] = int.Parse(WoodBox.Text);
            resources["stone"] = int.Parse(StoneBox.Text);
            resources["scrap"] = int.Parse(ScrapBox.Text);

            // === UPDATE COLLECTIONS ===
            UpdateCollection("storage"   , StoragePanel  );
            UpdateCollection("upgrades"  , UpgradePanel  );
            UpdateCollection("blueprints", BlueprintPanel);

            await _mongoService.UpdateUserAsync("camps", _document);

            _originalDocument = _document.DeepClone().AsBsonDocument;
            LoadAll();
        }

        #region +/- Clicks
        private void ChangeValue(TextBox box, int delta)
        {
            if (!int.TryParse(box.Text, out int value))
                return;

            int newValue = value + delta;
            if (newValue < 0)
                newValue = 0;

            box.Text = newValue.ToString();
        }
        private void WoodMinus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(WoodBox, -1);

        private void WoodPlus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(WoodBox, +1);

        private void StoneMinus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(StoneBox, -1);

        private void StonePlus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(StoneBox, +1);

        private void ScrapMinus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ScrapBox, -1);

        private void ScrapPlus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ScrapBox, +1);
        #endregion

        #region CollectionsHandler
        private void LoadCollection(string fieldName, Panel panel)
        {
            panel.Children.Clear();

            if (!_document.Contains(fieldName) || !_document[fieldName].IsBsonDocument)
                return;

            var collection = _document[fieldName].AsBsonDocument;

            foreach (var element in collection.Elements)
            {
                var itemDoc = element.Value.AsBsonDocument;

                var border = CreateItemCard(element.Name, itemDoc, collection, panel);
                panel.Children.Add(border);
            }
        }
        private Border CreateItemCard(string key,BsonDocument itemDoc,BsonDocument parentCollection,Panel parentPanel)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(50, 50, 58)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12),
                Tag = key
            };

            var stack = new StackPanel();

            // HEADER
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition());
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameBox = new TextBox
            {
                Text = key,
                Foreground = Brushes.LightGreen,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            };

            nameBox.TextChanged += (s, e) =>
            {
                if (border.Tag is string originalKey)
                {
                    nameBox.Foreground =
                        nameBox.Text != originalKey
                        ? Brushes.Orange
                        : Brushes.LightGreen;
                }
            };

            Grid.SetColumn(nameBox, 0);

            var deleteBtn = new Button
            {
                Content = "🗑",
                Width = 28,
                Height = 28,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.IndianRed,
                Cursor = Cursors.Hand
            };

            Grid.SetColumn(deleteBtn, 1);

            deleteBtn.Click += (s, e) =>
            {
                var dialog = new ConfirmDialog("Opravdu chceš smazat tento item?");
                dialog.Owner = this;

                dialog.ShowDialog();

                if (dialog.Result)
                {
                    if (border.Tag is string currentKey)
                    {
                        parentCollection.Remove(currentKey);
                        parentPanel.Children.Remove(border);
                    }
                }
            };

            header.Children.Add(nameBox);
            header.Children.Add(deleteBtn);

            stack.Children.Add(header);

            // COUNT
            if (itemDoc.Contains("count"))
            {
                var countRow = CreateCountRow(itemDoc);
                stack.Children.Add(countRow);
            }

            // DESCRIPTION
            if (itemDoc.Contains("desc"))
            {
                stack.Children.Add(CreateDescriptionBox(itemDoc));
            }

            border.Child = stack;
            return border;
        }
        private StackPanel CreateCountRow(BsonDocument itemDoc)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 6, 0, 0)
            };

            int originalCount = itemDoc.GetValue("count", 0).ToInt32();

            var minusBtn = new Button
            {
                Content = "−",
                Width = 24,
                Height = 24,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Style = (Style)FindResource("StatStepperButtonStyle")
            };

            var countBox = new TextBox
            {
                Text = originalCount.ToString(),
                Width = 20,
                Height = 24,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Background = Brushes.Transparent,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                FontWeight = FontWeights.SemiBold
            };

            var plusBtn = new Button
            {
                Content = "+",
                Width = 24,
                Height = 24,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Style = (Style)FindResource("StatStepperButtonStyle")
            };

            minusBtn.Click += (s, e) =>
            {
                if (int.TryParse(countBox.Text, out int val) && val > 0)
                    countBox.Text = (val - 1).ToString();
            };

            plusBtn.Click += (s, e) =>
            {
                if (int.TryParse(countBox.Text, out int val))
                    countBox.Text = (val + 1).ToString();
            };

            countBox.TextChanged += (s, e) =>
            {
                if (int.TryParse(countBox.Text, out int val))
                {
                    countBox.Foreground =
                        val != originalCount
                        ? Brushes.Orange
                        : Brushes.White;
                }
            };

            row.Children.Add(minusBtn);
            row.Children.Add(countBox);
            row.Children.Add(plusBtn);

            countBox.Tag = "count";

            return row;
        }
        private UIElement CreateDescriptionBox(BsonDocument itemDoc)
        {
            string originalDesc = GetSafeString(itemDoc, "desc");

            var descBox = new TextBox
            {
                Text = originalDesc,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.LightGray,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true
            };

            descBox.TextChanged += (s, e) =>
            {
                descBox.Foreground =
                    descBox.Text != originalDesc
                    ? Brushes.Orange
                    : Brushes.LightGray;
            };

            return descBox;
        }

        private void LoadResources()
        {
            if (!_document.Contains("resources"))
                return;

            var resources = _document["resources"].AsBsonDocument;

            WoodBox.Text = resources.GetValue("wood", 0).ToInt32().ToString();
            StoneBox.Text = resources.GetValue("stone", 0).ToInt32().ToString();
            ScrapBox.Text = resources.GetValue("scrap", 0).ToInt32().ToString();
        }

        private void LoadAll()
        {
            LoadResources();
            LoadCollection("storage", StoragePanel);
            LoadCollection("upgrades", UpgradePanel);
            LoadCollection("blueprints", BlueprintPanel);
        }
        #endregion

        #region AddClicks
        private void AddItem(string fieldName, string defaultName, Panel panel)
        {
            if (!_document.Contains(fieldName))
                _document[fieldName] = new BsonDocument();

            var collection = _document[fieldName].AsBsonDocument;

            string newName = defaultName;
            int counter = 1;

            while (collection.Contains(newName))
                newName = $"{defaultName} {counter++}";

            collection[newName] = new BsonDocument
            {
                { "count", 1 },
                { "desc", "" }
            };

            LoadCollection(fieldName, panel);
        }
        private void AddStorageItem_Click(object sender, RoutedEventArgs e)
            => AddItem("storage", "Nový Item", StoragePanel);

        private void AddUpgrade_Click(object sender, RoutedEventArgs e)
            => AddItem("upgrades", "Nový Upgrade", UpgradePanel);

        private void AddBlueprint_Click(object sender, RoutedEventArgs e)
            => AddItem("blueprints", "Nový Blueprint", BlueprintPanel);
        #endregion

        private void HighlightResource(TextBox box, string field)
        {
            if (!int.TryParse(box.Text, out int current))
                return;

            if (!_originalDocument.Contains("resources"))
                return;

            var originalResources = _originalDocument["resources"].AsBsonDocument;
            int original = originalResources.GetValue(field, 0).ToInt32();

            box.Foreground = current != original
                ? Brushes.Orange
                : Brushes.White;
        }

        private void UpdateCollection(string fieldName, Panel panel)
        {
            if (!_document.Contains(fieldName) || !_document[fieldName].IsBsonDocument)
                return;

            var collection = _document[fieldName].AsBsonDocument;

            foreach (var child in panel.Children)
            {
                if (child is not Border border ||
                    border.Tag is not string originalKey ||
                    border.Child is not StackPanel stack)
                    continue;

                if (!collection.Contains(originalKey))
                    continue;

                var itemDoc = collection[originalKey].AsBsonDocument;

                // ===== NAME =====
                var header = stack.Children[0] as Grid;
                var nameBox = header?.Children
                    .OfType<TextBox>()
                    .FirstOrDefault();

                if (nameBox == null)
                    continue;

                string newName = nameBox.Text.Trim();

                if (!string.IsNullOrWhiteSpace(newName) && originalKey != newName)
                {
                    if (collection.Contains(newName))
                    {
                        MessageBox.Show("Item s tímto názvem už existuje.");
                        return;
                    }

                    collection.Remove(originalKey);
                    collection[newName] = itemDoc;
                    border.Tag = newName;
                }

                // ===== COUNT =====
                var countBox = stack.Children
                    .OfType<StackPanel>()
                    .SelectMany(sp => sp.Children.OfType<TextBox>())
                    .FirstOrDefault(tb => (string?)tb.Tag == "count");

                if (countBox != null && int.TryParse(countBox.Text, out int count))
                    itemDoc["count"] = count;

                // ===== DESCRIPTION =====
                var descBox = stack.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.AcceptsReturn);

                if (descBox != null)
                    itemDoc["desc"] = descBox.Text;
            }
        }

        private void RestoreOriginalDocument()
        {
            _document.Clear();

            foreach (var element in _originalDocument.Elements)
            {
                _document[element.Name] = element.Value.DeepClone();
            }
        }
    }
}
