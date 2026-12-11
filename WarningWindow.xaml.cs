using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace GameTimer
{
    public partial class WarningWindow : Window
    {
        private readonly DispatcherTimer _autoCloseTimer;
        private TaskCompletionSource<bool>? _confirmationSource;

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

            Closing += (_, _) =>
            {
                _confirmationSource?.TrySetResult(false);
                _confirmationSource = null;
            };
        }

        public void ShowWarning(string title, string message, bool isUrgent, int autoCloseSeconds)
        {
            _confirmationSource = null;
            ConfirmationButtons.Visibility = Visibility.Collapsed;
            ApplyAppearance(title, message, isUrgent);

            _autoCloseTimer.Interval = TimeSpan.FromSeconds(Math.Max(3, autoCloseSeconds));
            _autoCloseTimer.Stop();
            _autoCloseTimer.Start();
            ShowAndActivate();
        }

        public Task<bool> ShowConfirmationAsync(string title, string message, bool isUrgent)
        {
            ApplyAppearance(title, message, isUrgent);
            ConfirmationButtons.Visibility = Visibility.Visible;

            _autoCloseTimer.Stop();
            _confirmationSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ShowAndActivate();
            return _confirmationSource.Task;
        }

        private void ApplyAppearance(string title, string message, bool isUrgent)
        {
            Title = title;
            TitleText.Text = title;
            MessageText.Text = message;

            if (isUrgent)
            {
                WarningBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(254, 226, 226));
                TitleText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 27, 27));
                MessageText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(127, 29, 29));
            }
            else
            {
                WarningBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(254, 243, 199));
                TitleText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(146, 64, 14));
                MessageText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(120, 53, 15));
            }
        }

        private void ShowAndActivate()
        {
            if (!IsVisible)
            {
                Show();
            }

            Activate();
        }

        private void YesButton_Click(object sender, RoutedEventArgs e)
        {
            _confirmationSource?.TrySetResult(true);
            Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            _confirmationSource?.TrySetResult(false);
            Close();
        }
    }
}
