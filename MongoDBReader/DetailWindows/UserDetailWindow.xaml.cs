using MongoDB.Bson;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MongoDBReader
{
    public partial class UserDetailWindow : Window
    {
        
        private BsonDocument _document;
        private MongoService _mongoService;
        private int _level;
        private int _xp;
        private int _originalLevel;
        private int _originalXp;
        private Dictionary<string, TextBox> _statBoxes = new();
        private BsonDocument _originalDocument;

        public UserDetailWindow(BsonDocument userDoc, MongoService mongoService)
        {
            
            InitializeComponent();

            _document = userDoc;
            _originalDocument = userDoc.DeepClone().AsBsonDocument;
            _mongoService = mongoService;

            string username = userDoc.GetValue("nickname", "").AsString + " (" + userDoc.GetValue("username", "").AsString + ")";
            int level = userDoc.GetValue("level", 0).ToInt32();
            int xp = userDoc.GetValue("xp", 0).ToInt32();

            UsernameText.Text = username;

            _level = level;
            _xp = xp;

            _originalLevel = level;
            _originalXp = xp;

            LevelBox.Text = _level.ToString();
            XpBox.Text = _xp.ToString();

            RestoreOriginalDocument();
            LoadAll();

            this.StateChanged += (s, e) =>
            {
                MaxButton.Content =
                    this.WindowState == WindowState.Maximized
                    ? "❐"
                    : "☐";
            };
        }



        #region Title Bar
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
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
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

        #region CreateStepper
        private TextBox CreateNumberBox(int value, int width = 40)
        {
            var box = new TextBox
            {
                Text = value.ToString(),
                Width = width,
                Background = Brushes.Transparent,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            box.PreviewTextInput += NumberOnly_PreviewTextInput;

            return box;
        }

        private Button CreateStepperButton(string symbol)
        {
            return new Button
            {
                Content = symbol,
                Style = (Style)FindResource("StatStepperButtonStyle")
            };
        }

        private void StepValue(TextBox box, int delta)
        {
            if (!int.TryParse(box.Text, out int value))
                return;

            value += delta;

            if (value < 0)
                value = 0;

            box.Text = value.ToString();
        }
        #endregion

        #region Clicks
        private void ChangeValue(ref int field, TextBox box, int delta)
        {
            field += delta;

            if (field < 0)
                field = 0;

            box.Text = field.ToString();
        }

        private void LevelPlus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ref _level, LevelBox, 1);
        private void LevelMinus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ref _level, LevelBox, -1);
        private void XpPlus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ref _xp, XpBox, 1);
        private void XpMinus_Click(object sender, RoutedEventArgs e)
            => ChangeValue(ref _xp, XpBox, -1);
        #endregion

        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            RestoreOriginalDocument();
            LoadAll();
        }
        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            _document["level"] = _level;
            _document["xp"] = _xp;

            UpdateStats();
            UpdateInventory();
            UpdatePerks();

            await _mongoService.UpdateUserAsync("users", _document);

            _originalLevel = _level;
            _originalXp = _xp;
            _originalDocument = _document.DeepClone().AsBsonDocument;

            LevelBox.Foreground = Brushes.White;
            XpBox.Foreground = Brushes.White;

            foreach (var pair in _statBoxes)
                pair.Value.Foreground = Brushes.White;

            LoadInventory();
            LoadPerks();
        }

        #region Stats
        private UIElement CreateStatCard(string statKey, int value)
        {
            string icon = GetStatIcon(statKey);
            string displayName = $"{icon} {statKey.ToUpper()}";

            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(50, 50, 58)),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(8),
                Padding = new Thickness(10)
            };

            var stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = displayName,
                Foreground = Brushes.LightGray,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });

            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var minusBtn = CreateStepperButton("−");
            var plusBtn = CreateStepperButton("+");

            var box = CreateNumberBox(value, 45);

            _statBoxes[statKey] = box;

            box.PreviewTextInput += NumberOnly_PreviewTextInput;

            box.TextChanged += (s, e) =>
            {
                if (int.TryParse(box.Text, out int newValue))
                {
                    int original = _document["stats"][statKey].ToInt32();
                    box.Foreground = newValue != original
                        ? Brushes.Orange
                        : Brushes.White;
                }
            };

            minusBtn.Click += (s, e) => StepValue(box, -1);
            plusBtn.Click += (s, e) => StepValue(box, 1);

            row.Children.Add(minusBtn);
            row.Children.Add(box);
            row.Children.Add(plusBtn);

            stack.Children.Add(row);
            border.Child = stack;

            return border;
        }
        private string GetStatIcon(string statName)
        {
            return statName.ToLower() switch
            {
                "str" => "💪",
                "dex" => "🏹",
                "int" => "🧠",
                "cha" => "✨",
                "stealth" => "🥷",
                "survival" => "🌲",
                "hp" => "❤️",
                "def" => "🛡",
                "mana" => "🔮",
                "furioku" => "🔥",
                "hunger" => "🍖",
                _ => "📌"
            };
        }
        private void LoadStats()
        {
            StatsGrid.Children.Clear();
            _statBoxes.Clear();

            if (!_document.Contains("stats"))
                return;

            var stats = _document["stats"].AsBsonDocument;

            foreach (var stat in stats.Elements)
            {
                if (stat.Name.ToLower() == "xp")
                    continue;

                var statBox = CreateStatCard(stat.Name, stat.Value.ToInt32());
                StatsGrid.Children.Add(statBox);
            }
        }
        #endregion

        #region Inventory
        private void LoadInventory()
        {
            InventoryPanel.Children.Clear();

            if (!_document.Contains("inventory") || !_document["inventory"].IsBsonDocument)
                return;

            var inventory = _document["inventory"].AsBsonDocument;

            foreach (var element in inventory.Elements)
            {
                var itemDoc = element.Value.AsBsonDocument;

                var border = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(50, 50, 58)),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 12),
                    Tag = element.Name,
                };

                var stack = new StackPanel();

                // ===== HEADER (name + delete) =====
                var header = new Grid();
                header.ColumnDefinitions.Add(new ColumnDefinition());
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var nameBox = new TextBox
                {
                    Text = element.Name,
                    Foreground = Brushes.LightGreen,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 14
                };

                nameBox.TextChanged += (s, e) =>
                {
                    if (border.Tag is string currentKey)
                    {
                        nameBox.Foreground =
                            nameBox.Text != currentKey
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
                        inventory.Remove(element.Name);
                        LoadInventory();
                    }
                };

                header.Children.Add(nameBox);
                header.Children.Add(deleteBtn);

                stack.Children.Add(header);

                // ===== COUNT =====
                if (itemDoc.Contains("count"))
                {
                    var countRow = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 6, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    var countBox = CreateNumberBox(itemDoc.GetValue("count", 0).ToInt32());

                    int originalCount = itemDoc.GetValue("count", 0).ToInt32();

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

                    var minusBtn = CreateStepperButton("−");
                    var plusBtn = CreateStepperButton("+");

                    minusBtn.Click += (s, e) => StepValue(countBox, -1);
                    plusBtn.Click += (s, e) => StepValue(countBox, 1);

                    countRow.Children.Add(minusBtn);
                    countRow.Children.Add(countBox);
                    countRow.Children.Add(plusBtn);

                    stack.Children.Add(countRow);
                }

                // ===== DESCRIPTION =====
                if (itemDoc.Contains("desc"))
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = "Description:",
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0, 6, 0, 0)
                    });

                    var descBox = new TextBox
                    {
                        Text = itemDoc.GetValue("desc", "").ToString(),
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Foreground = Brushes.LightGray,
                        TextWrapping = TextWrapping.Wrap,
                        AcceptsReturn = true
                    };

                    string originalDesc = GetSafeString(itemDoc, "desc");

                    descBox.TextChanged += (s, e) =>
                    {
                        descBox.Foreground =
                            descBox.Text != originalDesc
                            ? Brushes.Orange
                            : Brushes.LightGray;
                    };

                    stack.Children.Add(descBox);
                }

                border.Child = stack;
                InventoryPanel.Children.Add(border);
            }
        }
        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            if (!_document.Contains("inventory"))
                _document["inventory"] = new BsonDocument();

            var inventory = _document["inventory"].AsBsonDocument;

            string newName = "Nový Item";

            int counter = 1;
            while (inventory.Contains(newName))
            {
                newName = $"Nový Item {counter++}";
            }

            var newItem = new BsonDocument
            {
                { "count", 1 },
                { "desc", "popisek" }
            };

            inventory[newName] = newItem;

            LoadInventory();
        }
        #endregion

        #region Perks
        private void LoadPerks()
        {
            PerksPanel.Children.Clear();

            if (!_document.Contains("perks") || !_document["perks"].IsBsonArray)
                return;

            var perks = _document["perks"].AsBsonArray;

            var passivePerks = new List<BsonDocument>();
            var activePerks = new List<BsonDocument>();
            var exhaustedPerks = new List<BsonDocument>();

            // Rozdělení perků
            foreach (var perk in perks)
            {
                if (!perk.IsBsonDocument)
                    continue;

                var p = perk.AsBsonDocument;

                if (!p.Contains("uses"))
                {
                    passivePerks.Add(p);
                    continue;
                }

                var usesValue = p["uses"];

                // Pokud je string → passive
                if (usesValue.IsString && usesValue.AsString.ToLower() == "passive")
                {
                    passivePerks.Add(p);
                    continue;
                }

                // Pokud je číslo → aktivní
                if (usesValue.IsInt32)
                {
                    int uses = usesValue.AsInt32;
                    int used = p.GetValue("used", 0).ToInt32();

                    if (used >= uses)
                        exhaustedPerks.Add(p);
                    else
                        activePerks.Add(p);
                }
            }

            // 1️⃣ PASIVNÍ (oranžové)
            foreach (var p in passivePerks)
                PerksPanel.Children.Add(CreatePerkCard(p, Brushes.Yellow));

            // 2️⃣ AKTIVNÍ (zelené)
            foreach (var p in activePerks)
                PerksPanel.Children.Add(CreatePerkCard(p, Brushes.LightGreen));

            // 3️⃣ VYČERPANÉ (červené)
            foreach (var p in exhaustedPerks)
                PerksPanel.Children.Add(CreatePerkCard(p, Brushes.IndianRed));
        }
        private Border CreatePerkCard(BsonDocument p, Brush initialColor)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(50, 50, 58)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12),
                Tag = p
            };

            var stack = new StackPanel();

            // ===== HEADER =====
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition());
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameBox = new TextBox
            {
                Text = p.GetValue("name", "").ToString(),
                Foreground = initialColor,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.Bold,
                FontSize = 14
            };

            string originalName = GetSafeString(p, "name");

            nameBox.TextChanged += (s, e) =>
            {
                nameBox.Foreground =
                    nameBox.Text != originalName
                    ? Brushes.Orange
                    : initialColor;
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
                var dialog = new ConfirmDialog("Opravdu chceš smazat tento perk?");
                dialog.Owner = this;

                dialog.ShowDialog();

                if (dialog.Result)
                {
                    _document["perks"].AsBsonArray.Remove(p);
                    LoadPerks();
                }
            };

            header.Children.Add(nameBox);
            header.Children.Add(deleteBtn);

            stack.Children.Add(header);

            // ===== DESCRIPTION =====
            var descBox = new TextBox
            {
                Text = p.GetValue("description", "").ToString(),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.LightGray,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                Margin = new Thickness(0, 4, 0, 0)
            };

            string originalDesc = GetSafeString(p, "description");

            descBox.TextChanged += (s, e) =>
            {
                descBox.Foreground =
                    descBox.Text != originalDesc
                    ? Brushes.Orange
                    : Brushes.LightGray;
            };

            // ===== USES / USED =====
            if (p.Contains("uses"))
            {
                var usesValue = p["uses"];

                // Passive (string)
                if (usesValue.IsString && usesValue.AsString.ToLower() == "passive")
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = "Passive",
                        Foreground = Brushes.LightGoldenrodYellow,
                    });
                }

                // Active (int)
                if (usesValue.IsInt32)
                {
                    int uses = usesValue.AsInt32;
                    int used = p.GetValue("used", 0).ToInt32();

                    var usesRow = new Grid
                    {
                        Margin = new Thickness(0, 8, 0, 0)
                    };

                    usesRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    usesRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    usesRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    usesRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var label = new TextBlock
                    {
                        Text = "Uses:",
                        Foreground = Brushes.Gray,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 6, 0)
                    };

                    Grid.SetColumn(label, 0);
                    usesRow.Children.Add(label);

                    var usedBox = new TextBox
                    {
                        Text = p.GetValue("used", 0).ToInt32().ToString(),
                        Width = 32,
                        TextAlignment = TextAlignment.Center,
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.Bold
                    };

                    int originalUsed = p.GetValue("used", 0).ToInt32();

                    usedBox.TextChanged += (s, e) =>
                    {
                        if (int.TryParse(usedBox.Text, out int val))
                        {
                            usedBox.Foreground =
                                val != originalUsed
                                ? Brushes.Orange
                                : Brushes.White;
                        }
                    };

                    Grid.SetColumn(usedBox, 1);
                    usesRow.Children.Add(usedBox);

                    var slash = new TextBlock
                    {
                        Text = "/",
                        Foreground = Brushes.Gray,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(4, 0, 4, 0)
                    };

                    Grid.SetColumn(slash, 2);
                    usesRow.Children.Add(slash);

                    var usesBox = new TextBox
                    {
                        Text = p["uses"].AsInt32.ToString(),
                        Width = 32,
                        TextAlignment = TextAlignment.Center,
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.SemiBold
                    };

                    int originalUses = p.GetValue("uses", 0).ToInt32();

                    usesBox.TextChanged += (s, e) =>
                    {
                        if (int.TryParse(usesBox.Text, out int val))
                        {
                            usesBox.Foreground =
                                val != originalUses
                                ? Brushes.Orange
                                : Brushes.White;
                        }
                    };

                    Grid.SetColumn(usesBox, 3);
                    usesRow.Children.Add(usesBox);

                    stack.Children.Add(usesRow);

                    // dynamická změna barvy
                    usedBox.TextChanged += (s, e) =>
                        UpdatePerkColor(border, nameBox, usesBox, usedBox);

                    usesBox.TextChanged += (s, e) =>
                        UpdatePerkColor(border, nameBox, usesBox, usedBox);
                }
            }

            stack.Children.Add(descBox);

            border.Child = stack;
            return border;
        }
        private void UpdatePerkColor(Border border, TextBox nameBox, TextBox? usesBox, TextBox? usedBox)
        {
            if (usesBox == null || usedBox == null)
                return;

            if (!int.TryParse(usesBox.Text, out int uses))
                return;

            if (!int.TryParse(usedBox.Text, out int used))
                return;

            if (used >= uses)
                nameBox.Foreground = Brushes.IndianRed;
            else
                nameBox.Foreground = Brushes.LightGreen;
        }
        private void AddActivePerk_Click(object sender, RoutedEventArgs e)
        {
            AddPerkInternal(false);
        }
        private void AddPassivePerk_Click(object sender, RoutedEventArgs e)
        {
            AddPerkInternal(true);
        }
        private void AddPerkInternal(bool passive)
        {
            if (!_document.Contains("perks") || !_document["perks"].IsBsonArray)
                _document["perks"] = new BsonArray();

            var perks = _document["perks"].AsBsonArray;

            var newPerk = new BsonDocument
            {
                { "name", "Nový perk" },
                { "description", "popisek" }
            };

            if (passive)
            {
                newPerk["uses"] = "passive";
            }
            else
            {
                newPerk["uses"] = 1;
                newPerk["used"] = 0;
            }

            perks.Add(newPerk);
            LoadPerks();
        }
        #endregion

        #region Highlight
        private void HighlightIfChanged(Control control, bool changed)
        {
            control.Foreground = changed ? Brushes.Orange : Brushes.White;
        }
        private void LevelBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(LevelBox.Text, out int value))
            {
                _level = value;
                HighlightIfChanged(LevelBox, _originalLevel != _level);
            }
        }
        private void XpBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(XpBox.Text, out int value))
            {
                _xp = value;
                HighlightIfChanged(XpBox, _originalXp != _xp);
            }
        }
        #endregion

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
        private void RestoreOriginalDocument()
        {
            _document = _originalDocument.DeepClone().AsBsonDocument;

            _level = _document.GetValue("level", 0).ToInt32();
            _xp = _document.GetValue("xp", 0).ToInt32();
        }

        private void UpdateStats()
        {
            if (!_document.Contains("stats"))
                return;

            var stats = _document["stats"].AsBsonDocument;

            foreach (var pair in _statBoxes)
            {
                if (int.TryParse(pair.Value.Text, out int value))
                {
                    stats[pair.Key] = value;
                }
            }
        }
        private void UpdateInventory()
        {
            if (!_document.Contains("inventory") || !_document["inventory"].IsBsonDocument)
                return;

            var inventory = _document["inventory"].AsBsonDocument;

            foreach (var child in InventoryPanel.Children)
            {
                if (child is not Border border ||
                    border.Tag is not string originalKey ||
                    border.Child is not StackPanel stack)
                    continue;

                if (!inventory.Contains(originalKey))
                    continue;

                var itemDoc = inventory[originalKey].AsBsonDocument;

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
                    if (inventory.Contains(newName))
                    {
                        MessageBox.Show("Item s tímto názvem už existuje.");
                        return;
                    }

                    inventory.Remove(originalKey);
                    inventory[newName] = itemDoc;
                    border.Tag = newName;
                }

                // ===== COUNT =====
                var countBox = stack.Children
                    .OfType<StackPanel>()
                    .SelectMany(sp => sp.Children.OfType<TextBox>())
                    .FirstOrDefault(tb => tb.Width == 40);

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
        private void UpdatePerks()
        {
            if (!_document.Contains("perks") || !_document["perks"].IsBsonArray)
                return;

            foreach (var child in PerksPanel.Children)
            {
                if (child is not Border border ||
                    border.Tag is not BsonDocument perkDoc ||
                    border.Child is not StackPanel stack)
                    continue;

                // ===== NAME =====
                var header = stack.Children[0] as Grid;
                var nameBox = header?.Children
                    .OfType<TextBox>()
                    .FirstOrDefault();

                if (nameBox != null)
                    perkDoc["name"] = nameBox.Text;

                // ===== DESCRIPTION =====
                var descBox = stack.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.AcceptsReturn);

                if (descBox != null)
                    perkDoc["description"] = descBox.Text;

                // ===== USES / USED =====
                var usesRow = stack.Children
                    .OfType<Grid>()
                    .FirstOrDefault(g => g.Children.OfType<TextBlock>()
                        .Any(tb => tb.Text == "Uses:"));

                if (usesRow != null)
                {
                    var boxes = usesRow.Children
                        .OfType<TextBox>()
                        .ToList();

                    if (boxes.Count == 2)
                    {
                        if (int.TryParse(boxes[0].Text, out int used))
                            perkDoc["used"] = used;

                        if (int.TryParse(boxes[1].Text, out int uses))
                            perkDoc["uses"] = uses;
                    }
                }
            }
        }
        private void LoadAll()
        {
            LevelBox.Text = _level.ToString();
            XpBox.Text = _xp.ToString();

            LoadStats();
            LoadInventory();
            LoadPerks();
        }
    }
}