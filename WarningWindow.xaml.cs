using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace GameTimer
{
    public partial class WarningWindow : Window
    {
        private readonly DispatcherTimer _autoCloseTimer;

        public WarningWindow(Window owner)
        {
            InitializeComponent();
            Owner = owner;

            _autoCloseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(12)
            };
            _autoCloseTimer.Tick += (_, _) =>
            {
                _autoCloseTimer.Stop();
                Close();
            };
        }

        public void ShowWarning(string title, string message, bool isUrgent, int autoCloseSeconds)
        {
            Title = title;
            TitleText.Text = title;
            MessageText.Text = message;

            if (isUrgent)
            {
                WarningBorder.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                TitleText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                MessageText.Foreground = new SolidColorBrush(Color.FromRgb(127, 29, 29));
            }
            else
            {
                WarningBorder.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199));
                TitleText.Foreground = new SolidColorBrush(Color.FromRgb(146, 64, 14));
                MessageText.Foreground = new SolidColorBrush(Color.FromRgb(120, 53, 15));
            }

            _autoCloseTimer.Interval = TimeSpan.FromSeconds(Math.Max(3, autoCloseSeconds));
            _autoCloseTimer.Stop();
            _autoCloseTimer.Start();

            if (!IsVisible)
            {
                Show();
            }

            Activate();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            _autoCloseTimer.Stop();
            Close();
        }
    }
}
