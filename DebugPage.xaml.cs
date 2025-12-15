using System.Diagnostics;

namespace DesktopNotes
{
    public partial class DebugPage : ContentPage
    {
        public DebugPage()
        {
            try
            {
                InitializeComponent();
                Console.WriteLine("DebugPage инициализирован");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка InitializeComponent: {ex.Message}");
                CreateUIProgrammatically();
            }
        }

        private void CreateUIProgrammatically()
        {
            var scrollView = new ScrollView();
            var mainLayout = new StackLayout
            {
                Padding = new Thickness(20),
                Spacing = 10
            };

            // Заголовок
            mainLayout.Children.Add(new Label
            {
                Text = "🔧 Отладка авторизации",
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center
            });

            // Логин
            var loginEntry = new Entry
            {
                Placeholder = "Логин",
                FontSize = 16,
                HeightRequest = 45
            };
            mainLayout.Children.Add(loginEntry);

            // Пароль
            var passwordEntry = new Entry
            {
                Placeholder = "Пароль",
                IsPassword = true,
                FontSize = 16,
                HeightRequest = 45
            };
            mainLayout.Children.Add(passwordEntry);

            // Кнопка теста регистрации
            var testRegisterButton = new Button
            {
                Text = "Тест регистрации",
                BackgroundColor = Color.FromArgb("#3498DB"),
                TextColor = Colors.White,
                CornerRadius = 8,
                HeightRequest = 45,
                FontSize = 16
            };
            testRegisterButton.Clicked += async (s, e) =>
            {
                var login = loginEntry.Text;
                var password = passwordEntry.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    await DisplayAlert("Ошибка", "Заполните логин и пароль", "OK");
                    return;
                }

                try
                {
                    // Используем обычный RegisterAsync
                    var success = await App.AuthService.RegisterAsync(login, password);

                    if (success)
                    {
                        await DisplayAlert("Успех", "Регистрация прошла успешно", "OK");
                    }
                    else
                    {
                        await DisplayAlert("Ошибка", "Регистрация не удалась", "OK");
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Ошибка", ex.Message, "OK");
                }
            };
            mainLayout.Children.Add(testRegisterButton);

            // Кнопка теста логина
            var testLoginButton = new Button
            {
                Text = "Тест логина",
                BackgroundColor = Color.FromArgb("#2ECC71"),
                TextColor = Colors.White,
                CornerRadius = 8,
                HeightRequest = 45,
                FontSize = 16
            };
            testLoginButton.Clicked += async (s, e) =>
            {
                var login = loginEntry.Text;
                var password = passwordEntry.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    await DisplayAlert("Ошибка", "Заполните логин и пароль", "OK");
                    return;
                }

                try
                {
                    var success = await App.AuthService.LoginAsync(login, password);

                    if (success)
                    {
                        await DisplayAlert("Успех", "Авторизация успешна!", "OK");
                        await Navigation.PopAsync(); // Возвращаемся назад
                    }
                    else
                    {
                        await DisplayAlert("Ошибка", "Неверный логин или пароль", "OK");
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Ошибка", ex.Message, "OK");
                }
            };
            mainLayout.Children.Add(testLoginButton);

            // Кнопка "Назад"
            var backButton = new Button
            {
                Text = "Назад",
                BackgroundColor = Color.FromArgb("#95A5A6"),
                TextColor = Colors.White,
                CornerRadius = 8,
                HeightRequest = 45,
                FontSize = 16
            };
            backButton.Clicked += async (s, e) => await Navigation.PopAsync();
            mainLayout.Children.Add(backButton);

            scrollView.Content = mainLayout;
            this.Content = scrollView;
        }

        private async void OnTestRegisterClicked(object sender, EventArgs e)
        {
            try
            {
                var login = DebugLogin?.Text;
                var password = DebugPassword?.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    await DisplayAlert("Ошибка", "Заполните логин и пароль", "OK");
                    return;
                }

                // Используем RegisterAsync вместо RegisterAsyncWithDebug
                var success = await App.AuthService.RegisterAsync(login, password);

                if (success)
                {
                    await DisplayAlert("Успех", "Регистрация прошла успешно", "OK");
                }
                else
                {
                    await DisplayAlert("Ошибка", "Регистрация не удалась", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async void OnTestLoginSameFormatClicked(object sender, EventArgs e)
        {
            try
            {
                var login = DebugLogin?.Text;
                var password = DebugPassword?.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    await DisplayAlert("Ошибка", "Заполните логин и пароль", "OK");
                    return;
                }

                var success = await App.AuthService.LoginAsync(login, password);

                if (success)
                {
                    await DisplayAlert("Успех", "Авторизация успешна!", "OK");
                    await Navigation.PopAsync(); // Возвращаемся назад
                }
                else
                {
                    await DisplayAlert("Ошибка", "Неверный логин или пароль", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async void OnTestNormalLoginClicked(object sender, EventArgs e)
        {
            try
            {
                var login = DebugLogin?.Text;
                var password = DebugPassword?.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                {
                    await DisplayAlert("Ошибка", "Заполните логин и пароль", "OK");
                    return;
                }

                var success = await App.AuthService.LoginAsync(login, password);

                if (success)
                {
                    await DisplayAlert("Успех", "Авторизация успешна!", "OK");
                    await Navigation.PopAsync(); // Возвращаемся назад
                }
                else
                {
                    await DisplayAlert("Ошибка", "Неверный логин или пароль", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }
}