using System;
using System.Windows;
using System.Windows.Input;
using InvestmentApp.Services;
using InvestmentApp.ViewModels;

namespace InvestmentApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var dbService = new SqliteDatabaseService();
            var marketService = new MarketDataService();
            DataContext = new MainViewModel(dbService, marketService);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximizeRestore();
                return;
            }

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximizeRestore();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ToggleMaximizeRestore()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                RootWindowBorder.Padding = new Thickness(7);
                MaximizeRestoreButton.Content = "❐";
            }
            else
            {
                RootWindowBorder.Padding = new Thickness(0);
                MaximizeRestoreButton.Content = "☐";
            }
        }
    }
}
