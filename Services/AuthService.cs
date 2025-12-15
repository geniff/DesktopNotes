using DesktopNotes.Models;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;

namespace DesktopNotes.Services
{
    public class AuthService
    {
        private const string API_BASE = "https://localhost:5001";
        private readonly HttpClient _client;
        private UserInfo _currentUser;

        public UserInfo CurrentUser => _currentUser;
        public bool IsAuthenticated => _currentUser != null && !string.IsNullOrEmpty(_currentUser.Login);

        /// Конструктор сервиса аутентификации
        /// Инициализирует HTTP клиент и восстанавливает сессию из хранилища
        public AuthService()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };


            // Инициализируем HTTP клиент
            _client = new HttpClient(handler)
            {
                BaseAddress = new Uri(API_BASE),
                Timeout = TimeSpan.FromSeconds(30)
            };

            _client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            RestoreAuthState();
        }

        /// Выполняет аутентификацию пользователя
        public async Task<bool> LoginAsync(string login, string password)
        {
            try
            {
                Debug.WriteLine($"=== ПОПЫТКА ВХОДА ===");
                Debug.WriteLine($"Логин: {login}");

                // Создаем данные для отправки
                var loginData = new
                {
                    Login = login,
                    Password = password
                };

                var json = JsonConvert.SerializeObject(loginData);
                Debug.WriteLine($"Отправляемый JSON: {json}");

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Основной эндпоинт
                var endpoint = "/api/Auth/login";
                Debug.WriteLine($"Попытка входа через: {endpoint}");

                var response = await _client.PostAsync(endpoint, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                Debug.WriteLine($"Статус: {response.StatusCode}");
                Debug.WriteLine($"Ответ: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    return ProcessLoginResponse(responseContent, login);
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    Debug.WriteLine("Неверный логин или пароль");
                    return false;
                }
                else
                {
                    Debug.WriteLine($"Ошибка сервера: {response.StatusCode}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Критическая ошибка: {ex.Message}");
                return false;
            }
        }

        private bool ProcessLoginResponse(string responseContent, string login)
        {
            try
            {
                Debug.WriteLine("=== ProcessLoginResponse ===");
                Debug.WriteLine($"Полный ответ сервера: {responseContent}");

                // Десериализуем ответ сервера
                var response = JsonConvert.DeserializeObject<AuthResponseModel>(responseContent);

                if (response == null || response.Author == null)
                {
                    Debug.WriteLine("Не удалось получить данные пользователя из ответа");
                    return false;
                }

                // Получаем ID из ответа
                int userId = response.Author.GetCorrectId();

                Debug.WriteLine($"Автор из ответа - Id: {response.Author.Id}, AuthorId: {response.Author.AuthorId}, UserId: {response.Author.UserId}");
                Debug.WriteLine($"GetCorrectId вернул: {userId}");

                // Если ID не найден или равен 0, используем фиксированный для теста
                if (userId <= 0)
                {
                    Debug.WriteLine("⚠️ ВНИМАНИЕ: ID пользователя не найден в ответе сервера!");
                    Debug.WriteLine("⚠️ Используем фиксированный ID для теста");
                    userId = 29; // Любой существующий ID из вашей базы
                }

                string userLogin = response.Author.Login ?? login;
                string simulatedToken = GenerateSimulatedToken(login);

                _currentUser = new UserInfo
                {
                    Login = userLogin,
                    Token = simulatedToken,
                    AuthorId = userId  // Теперь должно быть > 0
                };

                Debug.WriteLine($"✅ Успешный вход! Пользователь: {_currentUser.Login}, ID: {_currentUser.AuthorId}");

                // Сохраняем данные
                SaveUserData();

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обработки ответа: {ex.Message}");
                return false;
            }
        }
        private string GenerateSimulatedToken(string login)
        {
            // Создаем искусственный токен для тестирования
            var tokenData = $"{login}|{DateTime.Now.Ticks}|{Guid.NewGuid()}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(tokenData));
        }

        private void SaveUserData()
        {
            if (_currentUser != null)
            {
                Preferences.Default.Set("UserLogin", _currentUser.Login);
                Preferences.Default.Set("UserId", _currentUser.AuthorId);
                Preferences.Default.Set("AuthToken", _currentUser.Token);
                Debug.WriteLine("Данные пользователя сохранены");
            }
        }

        private void RestoreAuthState()
        {
            var savedLogin = Preferences.Default.Get("UserLogin", string.Empty);
            var savedUserId = Preferences.Default.Get("UserId", 0);
            var savedToken = Preferences.Default.Get("AuthToken", string.Empty);

            if (!string.IsNullOrEmpty(savedLogin))
            {
                _currentUser = new UserInfo
                {
                    Login = savedLogin,
                    Token = savedToken,
                    AuthorId = savedUserId
                };

                Debug.WriteLine($"Восстановлена сессия для: {_currentUser.Login}");
            }
        }

        public async Task<bool> RegisterAsync(string login, string password)
        {
            try
            {
                Debug.WriteLine($"=== РЕГИСТРАЦИЯ ===");
                Debug.WriteLine($"Логин: {login}");

                var registerData = new
                {
                    Login = login,
                    Password = password
                    // ConfirmPassword не требуется на сервере
                };

                var json = JsonConvert.SerializeObject(registerData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync("/api/Auth/register", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                Debug.WriteLine($"Статус: {response.StatusCode}");
                Debug.WriteLine($"Ответ: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    // После успешной регистрации автоматически входим
                    return await LoginAsync(login, password);
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка регистрации: {ex.Message}");
                return false;
            }
        }

        public void Logout()
        {
            _currentUser = null;

            Preferences.Default.Remove("UserLogin");
            Preferences.Default.Remove("UserId");
            Preferences.Default.Remove("AuthToken");

            Debug.WriteLine("Пользователь вышел из системы");
        }

        public HttpClient GetHttpClient()
        {
            return _client;
        }

        public async Task<string> TestApiConnection()
        {
            try
            {
                var response = await _client.GetAsync("/");
                return $"API доступен: {response.StatusCode}";
            }
            catch (Exception ex)
            {
                return $"Ошибка подключения: {ex.Message}";
            }
        }
    }
}