using PR3_WPF.Services;
using System.Windows;

namespace PR3_WPF.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginTextBox.Focus();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;
        var login = LoginTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ErrorTextBlock.Text = "Введите логин и пароль.";
            return;
        }

        LoginButton.IsEnabled = false;
        LoginButton.Content = "Выполняется вход...";

        try
        {
            await App.Api.LoginAsync(login, password);
            DialogResult = true;
        }
        catch (ApiException ex)
        {
            ErrorTextBlock.Text = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorTextBlock.Text = "Не удалось подключиться к API: " + ex.Message;
        }
        finally
        {
            LoginButton.IsEnabled = true;
            LoginButton.Content = "Войти";
        }
    }
}
