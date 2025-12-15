namespace DesktopNotes;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        var login = LoginEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();
        var confirmPassword = ConfirmPasswordEntry.Text?.Trim();

        // Валидация
        if (string.IsNullOrEmpty(login))
        {
            ShowError("Введите логин");
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowError("Введите пароль");
            return;
        }

        if (password.Length < 6)
        {
            ShowError("Пароль должен быть не менее 6 символов");
            return;
        }

        if (password != confirmPassword)
        {
            ShowError("Пароли не совпадают");
            return;
        }

        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            var success = await App.AuthService.RegisterAsync(login, password);

            if (success)
            {
                ShowSuccess("Регистрация успешна! Вы вошли в систему.");

                // Ждем немного и возвращаемся на главную
                await Task.Delay(2000);
                await Navigation.PopAsync();
            }
            else
            {
                ShowError("Ошибка регистрации. Возможно, такой логин уже существует.");
            }
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка: {ex.Message}");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    private async void OnLoginTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorFrame.IsVisible = true;
        SuccessFrame.IsVisible = false;
    }

    private void ShowSuccess(string message)
    {
        SuccessLabel.Text = message;
        SuccessFrame.IsVisible = true;
        ErrorFrame.IsVisible = false;
    }
}