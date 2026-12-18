using PR3_WPF.Models;
using PR3_WPF.Services;
using System.Windows;

namespace PR3_WPF.Views;

public partial class RegisterWindow : Window
{
    public RegisterWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginTextBox.Focus();
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;
        var login = LoginTextBox.Text.Trim();
        var password = PasswordBox.Password;
        var confirmPassword = ConfirmPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ErrorTextBlock.Text = "Заполните логин и пароль.";
            return;
        }

        if (password != confirmPassword)
        {
            ErrorTextBlock.Text = "Пароли не совпадают.";
            return;
        }

        RegisterButton.IsEnabled = false;
        RegisterButton.Content = "Создание аккаунта...";

        try
        {
            await App.Api.RegisterAsync(new RegisterRequest
            {
                Login = login,
                Password = password,
                ConfirmPassword = confirmPassword
            });

            MessageBox.Show("Регистрация прошла успешно. Теперь войдите в аккаунт.",
                "Регистрация", MessageBoxButton.OK, MessageBoxImage.Information);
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
            RegisterButton.IsEnabled = true;
            RegisterButton.Content = "Зарегистрироваться";
        }
    }
}
