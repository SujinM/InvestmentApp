using System.Windows;
using System.Windows.Controls;
using InvestmentApp.ViewModels;

namespace InvestmentApp.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void LoginView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                if (string.IsNullOrEmpty(UserPasswordBox.Password) && !string.IsNullOrEmpty(vm.LoginPassword))
                {
                    UserPasswordBox.Password = vm.LoginPassword;
                }
            }
            UsernameBox.Focus();
            UsernameBox.SelectAll();
        }

        private void UserPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm && sender is PasswordBox pb)
            {
                vm.LoginPassword = pb.Password;
            }
        }
    }
}
