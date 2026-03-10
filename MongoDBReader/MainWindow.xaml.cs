using MongoDB.Bson;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;



namespace MongoDBReader
{
    public partial class MainWindow : Window
    {
        private readonly MongoService _mongoService;
        private List<BsonDocument>? _currentDocuments;
        private string? _currentCollectionName;

        public MainWindow()
        {
            InitializeComponent();

            string connectionString ="mongodb+srv://dndatabase:dndatabase@dndbot.aie6mre.mongodb.net/DnDBot?retryWrites=true&w=majority";

            string databaseName = "discord_bot";

            _mongoService = new MongoService(connectionString, databaseName);

            LoadCollections();

            this.StateChanged += (s, e) =>
            {
                MaxButton.Content =
                    this.WindowState == WindowState.Maximized
                    ? "❐"
                    : "☐";
            };
        }

        private async void LoadCollections()
        {
            try
            {
                var collections = await _mongoService.GetCollectionsAsync();
                CollectionsComboBox.ItemsSource = collections;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Chyba při načítání kolekcí:\n\n" + ex.Message);
            }
        }

        private async void CollectionsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CollectionsComboBox.SelectedItem is not string selectedCollection)
                return;

            _currentCollectionName = selectedCollection;

            try
            {
                _currentDocuments = await _mongoService.GetDocumentsAsync(selectedCollection);
                UsersItemsControl.ItemsSource = _currentDocuments;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Chyba při načítání dokumentů:\n\n" + ex.Message);
            }
        }

        private void Card_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Border border ||
                border.DataContext is not BsonDocument doc ||
                _currentCollectionName == null)
                return;

            Window? detailWindow = _currentCollectionName switch
            {
                "users"        => new UserDetailWindow(doc, _mongoService),
                "camps"        => new CampDetailWindow(doc, _mongoService),
                "leaderboards" => new LeaderboardDetailWindow(doc, _mongoService),
                "initiative"   => new InitiativeDetailWindow(doc, _mongoService),
                _ => null
            };

            if (detailWindow != null)
            {
                detailWindow.Owner = this;
                detailWindow.ShowDialog();
            }
        }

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
    }
}