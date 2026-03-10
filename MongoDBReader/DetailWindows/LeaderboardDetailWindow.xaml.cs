using MongoDB.Bson;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Linq;

namespace MongoDBReader
{
    public partial class LeaderboardDetailWindow : Window
    {
        private BsonDocument _document;
        private BsonDocument _originalDocument;
        private MongoService _mongoService;

        public LeaderboardDetailWindow(BsonDocument userDoc, MongoService mongoService)
        {
            InitializeComponent();

            _document = userDoc;
            _originalDocument = userDoc.DeepClone().AsBsonDocument;
            _mongoService = mongoService;

            this.StateChanged += (s, e) =>
            {
                MaxButton.Content =
                    this.WindowState == WindowState.Maximized
                    ? "❐"
                    : "☐";
            };
        }

        // ===== CUSTOM TITLE BAR =====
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
