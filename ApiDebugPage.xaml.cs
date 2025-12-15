using Newtonsoft.Json;
using System.Text;
using System.Diagnostics;

namespace DesktopNotes;

public partial class ApiDebugPage : ContentPage
{
    public ApiDebugPage()
    {
        InitializeComponent();
        TestApi();
    }

    private async void TestApi()
    {
        try
        {
            DebugLabel.Text = "⏳ Тестирование API...";

            var client = App.AuthService.GetHttpClient();
            var sb = new StringBuilder();

            // 1. Проверка структуры API
            sb.AppendLine("=== СТРУКТУРА API ===");

            var endpoints = new[]
            {
                "/api/Auth",
                "/api/Notes",
                "/api/CommentsApi",
                "/api/Authors"
            };

            foreach (var endpoint in endpoints)
            {
                try
                {
                    var response = await client.GetAsync(endpoint);
                    sb.AppendLine($"{endpoint}: {response.StatusCode}");

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        sb.AppendLine($"  Данные: {content.Substring(0, Math.Min(200, content.Length))}...");
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"{endpoint}: Ошибка - {ex.Message}");
                }
            }

            // 2. Тест существующего пользователя
            sb.AppendLine("\n=== ТЕСТ СУЩЕСТВУЮЩИХ ПОЛЬЗОВАТЕЛЕЙ ===");

            // Пробуем стандартные учетки
            var testAccounts = new[]
            {
                new { login = "admin", password = "admin123" },
                new { login = "user", password = "user123" },
                new { login = "test", password = "test123" }
            };

            foreach (var account in testAccounts)
            {
                try
                {
                    var loginData = new { Login = account.login, Password = account.password };
                    var json = JsonConvert.SerializeObject(loginData);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("/api/Auth/login", content);
                    var responseContent = await response.Content.ReadAsStringAsync();

                    sb.AppendLine($"Логин: {account.login}");
                    sb.AppendLine($"  Статус: {response.StatusCode}");
                    sb.AppendLine($"  Ответ: {responseContent}");

                    if (response.IsSuccessStatusCode)
                    {
                        // Пробуем распарсить
                        try
                        {
                            var parsed = JsonConvert.DeserializeObject<dynamic>(responseContent);
                            if (parsed != null && parsed.Message != null)
                            {
                                sb.AppendLine($"  Сообщение: {parsed.Message}");
                            }
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"  Ошибка: {ex.Message}");
                }
            }

            // 3. Создаем нового пользователя для теста
            sb.AppendLine("\n=== СОЗДАНИЕ ТЕСТОВОГО ПОЛЬЗОВАТЕЛЯ ===");

            var testUser = $"testuser_{DateTime.Now.Ticks % 10000}";
            var registerData = new
            {
                Login = testUser,
                Password = "Test123!",
                ConfirmPassword = "Test123!"
            };

            try
            {
                var json = JsonConvert.SerializeObject(registerData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("/api/Auth/register", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                sb.AppendLine($"Регистрация {testUser}: {response.StatusCode}");
                sb.AppendLine($"Ответ: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    // Пробуем войти с новым пользователем
                    sb.AppendLine("\n=== ВХОД С НОВЫМ ПОЛЬЗОВАТЕЛЕМ ===");

                    var loginResponse = await client.PostAsync("/api/Auth/login", content);
                    var loginResponseContent = await loginResponse.Content.ReadAsStringAsync();

                    sb.AppendLine($"Вход {testUser}: {loginResponse.StatusCode}");
                    sb.AppendLine($"Ответ: {loginResponseContent}");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Ошибка регистрации: {ex.Message}");
            }

            DebugLabel.Text = sb.ToString();
        }
        catch (Exception ex)
        {
            DebugLabel.Text = $"Ошибка: {ex.Message}\n{ex.StackTrace}";
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    // Добавьте этот метод для обработки нажатия кнопки обновления
    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await TestApiAsync();
    }

    // Создайте отдельный async метод для тестирования
    private async Task TestApiAsync()
    {
        try
        {
            DebugLabel.Text = "⏳ Тестирование API...";

            var client = App.AuthService.GetHttpClient();
            var sb = new StringBuilder();

            // 1. Проверка структуры API
            sb.AppendLine("=== СТРУКТУРА API ===");

            var endpoints = new[]
            {
                "/api/Auth",
                "/api/Notes",
                "/api/CommentsApi",
                "/api/Authors"
            };

            foreach (var endpoint in endpoints)
            {
                try
                {
                    var response = await client.GetAsync(endpoint);
                    sb.AppendLine($"{endpoint}: {response.StatusCode}");

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        sb.AppendLine($"  Данные: {content.Substring(0, Math.Min(200, content.Length))}...");
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"{endpoint}: Ошибка - {ex.Message}");
                }
            }

            // 2. Тест существующего пользователя
            sb.AppendLine("\n=== ТЕСТ СУЩЕСТВУЮЩИХ ПОЛЬЗОВАТЕЛЕЙ ===");

            var testAccounts = new[]
            {
                new { login = "admin", password = "admin123" },
                new { login = "user", password = "user123" },
                new { login = "test", password = "test123" }
            };

            foreach (var account in testAccounts)
            {
                try
                {
                    var loginData = new { Login = account.login, Password = account.password };
                    var json = JsonConvert.SerializeObject(loginData);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("/api/Auth/login", content);
                    var responseContent = await response.Content.ReadAsStringAsync();

                    sb.AppendLine($"Логин: {account.login}");
                    sb.AppendLine($"  Статус: {response.StatusCode}");
                    sb.AppendLine($"  Ответ: {responseContent}");

                    if (response.IsSuccessStatusCode)
                    {
                        try
                        {
                            var parsed = JsonConvert.DeserializeObject<dynamic>(responseContent);
                            if (parsed != null && parsed.Message != null)
                            {
                                sb.AppendLine($"  Сообщение: {parsed.Message}");
                            }
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"  Ошибка: {ex.Message}");
                }
            }

            DebugLabel.Text = sb.ToString();
        }
        catch (Exception ex)
        {
            DebugLabel.Text = $"Ошибка: {ex.Message}\n{ex.StackTrace}";
        }
    }
}