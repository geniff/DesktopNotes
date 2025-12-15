using Newtonsoft.Json;
using System.Text;
using System.Diagnostics;

namespace DesktopNotes;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        await PerformLoginAsync();
    }

    private async Task PerformLoginAsync()
    {
        var login = LoginEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();

        if (string.IsNullOrEmpty(login))
        {
            await DisplayAlert("Ошибка", "Введите логин", "OK");
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            await DisplayAlert("Ошибка", "Введите пароль", "OK");
            return;
        }

        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            LoginButton.IsEnabled = false;

            var success = await App.AuthService.LoginAsync(login, password);

            if (success)
            {
                // Возвращаемся на главную страницу
                await Navigation.PopAsync();

                // Обновляем главную страницу
                if (Application.Current.MainPage is NavigationPage navPage)
                {
                    if (navPage.CurrentPage is MainPage mainPage)
                    {
                        mainPage.UpdateUIForAuthStatus();
                        mainPage.LoadNotes();
                    }
                }
            }
            else
            {
                await DisplayAlert("Ошибка", "Неверный логин или пароль", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "OK");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
            LoginButton.IsEnabled = true;
        }
    }

    private async void OnRegisterTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new RegisterPage());
    }

    public async void OnGuestClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnTestLoginClicked(object sender, EventArgs e)
    {
        // Тестовые данные
        LoginEntry.Text = "admin";
        PasswordEntry.Text = "admin123";
        await PerformLoginAsync();
    }

    // Заменим TestApiConnection на простой тест подключения
    public async void OnTestServerClicked(object sender, EventArgs e)
    {
        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            // Простой тест подключения
            var result = await TestServerConnection();
            await DisplayAlert("Тест сервера", result, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "OK");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    private async void OnTestApiClicked(object sender, EventArgs e)
    {
        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            var login = LoginEntry.Text?.Trim();
            var password = PasswordEntry.Text?.Trim();

            if (string.IsNullOrEmpty(login)) login = "test";
            if (string.IsNullOrEmpty(password)) password = "test123";

            var result = await TestApiRequest(login, password);
            await DisplayAlert("Результат теста API", result, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "OK");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    private async Task<string> TestApiRequest(string login, string password)
    {
        try
        {
            var client = App.AuthService.GetHttpClient();

            // Тест 1: Проверка доступности эндпоинтов
            var sb = new StringBuilder();
            sb.AppendLine("=== ТЕСТ ДОСТУПНОСТИ ЭНДПОИНТОВ ===");

            var endpoints = new[]
            {
                "/api/Auth/login",
                "/api/Auth/register",
                "/api/Notes",
                "/api/CommentsApi"
            };

            foreach (var endpoint in endpoints)
            {
                try
                {
                    var response = await client.GetAsync(endpoint);
                    sb.AppendLine($"{endpoint}: {response.StatusCode}");
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"{endpoint}: Ошибка - {ex.Message}");
                }
            }

            // Тест 2: Попытка входа
            sb.AppendLine("\n=== ТЕСТ АВТОРИЗАЦИИ ===");

            var loginData = new
            {
                Login = login,
                Password = password
            };

            var json = JsonConvert.SerializeObject(loginData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync("/api/Auth/login", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                sb.AppendLine($"Статус: {response.StatusCode}");
                sb.AppendLine($"Ответ: {responseContent}");

                // Пробуем разные форматы JSON
                sb.AppendLine("\n=== АНАЛИЗ ОТВЕТА ===");

                try
                {
                    var parsed = JsonConvert.DeserializeObject<dynamic>(responseContent);
                    if (parsed != null)
                    {
                        sb.AppendLine("JSON разобран успешно!");

                        // Пробуем получить известные поля
                        if (parsed.Message != null)
                            sb.AppendLine($"Message: {parsed.Message}");
                        if (parsed.Token != null)
                            sb.AppendLine($"Token: {parsed.Token}");
                        if (parsed.Author != null)
                            sb.AppendLine($"Author: {parsed.Author}");
                    }
                }
                catch (JsonException)
                {
                    sb.AppendLine("Ответ не является JSON");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Ошибка запроса: {ex.Message}");
            }

            // Тест 3: Проверка структуры ответа сервера - ИСПРАВЛЕННЫЙ КОД
            sb.AppendLine("\n=== ТЕСТОВЫЕ ЗАПРОСЫ С РАЗНЫМИ ФОРМАТАМИ ===");

            // Создаем список тестовых запросов
            var testRequests = new List<(string Name, string Json)>();

            // Формат 1: с маленькой буквы
            testRequests.Add(("login/password",
                JsonConvert.SerializeObject(new { login = login, password = password })));

            // Формат 2: с большой буквы
            testRequests.Add(("Login/Password",
                JsonConvert.SerializeObject(new { Login = login, Password = password })));

            // Формат 3: username/password
            testRequests.Add(("username/password",
                JsonConvert.SerializeObject(new { username = login, password = password })));

            // Формат 4: как регистрация
            testRequests.Add(("Login/Password/ConfirmPassword",
                JsonConvert.SerializeObject(new { Login = login, Password = password, ConfirmPassword = password })));

            foreach (var testRequest in testRequests)
            {
                try
                {
                    var testContent = new StringContent(testRequest.Json, Encoding.UTF8, "application/json");
                    var testResponse = await client.PostAsync("/api/Auth/login", testContent);
                    var testResponseContent = await testResponse.Content.ReadAsStringAsync();

                    sb.AppendLine($"Формат {testRequest.Name}: {testResponse.StatusCode}");
                    if (testResponse.IsSuccessStatusCode)
                    {
                        sb.AppendLine($"  УСПЕХ! Формат работает!");
                        sb.AppendLine($"  Ответ: {testResponseContent}");
                    }
                    else
                    {
                        sb.AppendLine($"  Ошибка: {testResponseContent}");
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"Формат {testRequest.Name}: Ошибка - {ex.Message}");
                }
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"Ошибка теста: {ex.Message}\n{ex.StackTrace}";
        }
    }

    // Метод для тестирования подключения к серверу
    private async Task<string> TestServerConnection()
    {
        try
        {
            // Получаем HttpClient из AuthService
            var client = App.AuthService.GetHttpClient();

            // Пробуем разные эндпоинты
            var endpoints = new[]
            {
                "/",
                "/api",
                "/swagger",
                "/health"
            };

            foreach (var endpoint in endpoints)
            {
                try
                {
                    var response = await client.GetAsync(endpoint);
                    if (response.IsSuccessStatusCode)
                    {
                        return $"✅ Сервер доступен! Эндпоинт: {endpoint}, Статус: {response.StatusCode}";
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Ошибка на {endpoint}: {ex.Message}");
                }
            }

            return "❌ Сервер недоступен или не отвечает";
        }
        catch (Exception ex)
        {
            return $"❌ Ошибка тестирования: {ex.Message}";
        }
    }

    // Добавим метод для отладки
    private async void OnDebugClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Отладка",
            $"Логин: {LoginEntry.Text}\n" +
            $"Длина пароля: {PasswordEntry.Text?.Length ?? 0}\n" +
            $"AuthService доступен: {App.AuthService != null}\n" +
            $"Авторизован: {App.AuthService?.IsAuthenticated ?? false}",
            "OK");
    }
}