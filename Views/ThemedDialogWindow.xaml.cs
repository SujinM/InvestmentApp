using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace InvestmentApp.Views
{
    public enum ThemedDialogKind
    {
        ConfirmDelete,
        Warning,
        Information
    }

    public partial class ThemedDialogWindow : Window
    {
        public bool IsConfirmed { get; private set; }

        public ThemedDialogWindow(
            string headerTitle,
            string heading,
            string message,
            ThemedDialogKind kind = ThemedDialogKind.ConfirmDelete,
            string primaryButtonText = "Confirm",
            string cancelButtonText = "Cancel",
            bool showCancelButton = true)
        {
            InitializeComponent();

            if (Application.Current?.MainWindow != null &&
                Application.Current.MainWindow != this &&
                Application.Current.MainWindow.IsVisible)
            {
                Owner = Application.Current.MainWindow;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            DialogHeaderTitleText.Text = headerTitle.ToUpperInvariant();
            DialogHeadingText.Text = heading;
            DialogMessageText.Text = message;
            PrimaryActionBtn.Content = primaryButtonText;
            CancelBtn.Content = cancelButtonText;
            CancelBtn.Visibility = showCancelButton ? Visibility.Visible : Visibility.Collapsed;

            ConfigureKindVisuals(kind);
        }

        private void ConfigureKindVisuals(ThemedDialogKind kind)
        {
            var app = Application.Current;
            switch (kind)
            {
                case ThemedDialogKind.ConfirmDelete:
                    IconBadgeText.Text = "🗑";
                    if (app?.TryFindResource("LossSoftBackgroundBrush") is Brush lossBg)
                        IconBadgeBorder.Background = lossBg;
                    if (app?.TryFindResource("LossBrush") is Brush lossFg)
                    {
                        IconBadgeBorder.BorderBrush = lossFg;
                        IconBadgeText.Foreground = lossFg;
                    }
                    if (app?.TryFindResource("DangerButtonStyle") is Style dangerStyle)
                        PrimaryActionBtn.Style = dangerStyle;
                    break;

                case ThemedDialogKind.Warning:
                    IconBadgeText.Text = "⚠";
                    if (app?.TryFindResource("SurfaceElevatedBrush") is Brush warnBg)
                        IconBadgeBorder.Background = warnBg;
                    if (app?.TryFindResource("WarningBrush") is Brush warnFg)
                    {
                        IconBadgeBorder.BorderBrush = warnFg;
                        IconBadgeText.Foreground = warnFg;
                    }
                    if (app?.TryFindResource("PrimaryButtonStyle") is Style warnBtnStyle)
                        PrimaryActionBtn.Style = warnBtnStyle;
                    break;

                case ThemedDialogKind.Information:
                default:
                    IconBadgeText.Text = "✔";
                    if (app?.TryFindResource("ProfitSoftBackgroundBrush") is Brush infoBg)
                        IconBadgeBorder.Background = infoBg;
                    if (app?.TryFindResource("ProfitBrush") is Brush infoFg)
                    {
                        IconBadgeBorder.BorderBrush = infoFg;
                        IconBadgeText.Foreground = infoFg;
                    }
                    if (app?.TryFindResource("PrimaryButtonStyle") is Style primaryStyle)
                        PrimaryActionBtn.Style = primaryStyle;
                    break;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void PrimaryButton_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = true;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }

        public static bool ShowConfirmDelete(string heading, string message, string deleteButtonText = "🗑 Delete Position")
        {
            var dlg = new ThemedDialogWindow(
                "CONFIRM DELETION",
                heading,
                message,
                ThemedDialogKind.ConfirmDelete,
                deleteButtonText,
                "Cancel",
                showCancelButton: true);
            dlg.ShowDialog();
            return dlg.IsConfirmed;
        }

        public static void ShowWarning(string heading, string message)
        {
            var dlg = new ThemedDialogWindow(
                "VALIDATION NOTICE",
                heading,
                message,
                ThemedDialogKind.Warning,
                "OK",
                "Close",
                showCancelButton: false);
            dlg.ShowDialog();
        }

        public static void ShowInfo(string heading, string message)
        {
            var dlg = new ThemedDialogWindow(
                "INVESTPRO NOTIFICATION",
                heading,
                message,
                ThemedDialogKind.Information,
                "OK",
                "Close",
                showCancelButton: false);
            dlg.ShowDialog();
        }
    }
}
