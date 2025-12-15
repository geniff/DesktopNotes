using DesktopNotes.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Windows.Input;

namespace DesktopNotes;

public partial class MainPage : ContentPage
{
    private const string API_BASE = "https://localhost:5001";
    private readonly HttpClient _client;
    private bool _isLoading = false;

    // Коллекция заметок
    public ObservableCollection<NoteItem> Notes { get; set; } = new ObservableCollection<NoteItem>();

    // Команды
    public ICommand LoadNotesCommand { get; }
    public ICommand OpenCommentsCommand { get; }

    public MainPage()
    {
        InitializeComponent();

        Debug.WriteLine("=== MainPage СОЗДАН ===");

        // Инициализируем команды
        LoadNotesCommand = new Command(async () => await LoadNotes());
        OpenCommentsCommand = new Command<int>(async (noteId) => await OpenCommentsPage(noteId));

        // Берем HttpClient из сервиса аутентификации
        _client = App.AuthService.GetHttpClient();

        // Привязываем контекст данных
        BindingContext = this;

        // Обновляем UI и загружаем заметки
        UpdateUIForAuthStatus();
        LoadNotes();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Debug.WriteLine("=== MainPage OnAppearing ===");

        UpdateUIForAuthStatus();
        LoadNotes();
    }

    // Обновление UI в зависимости от статуса авторизации
    public void UpdateUIForAuthStatus()
    {
        try
        {
            Debug.WriteLine($"UpdateUIForAuthStatus: {App.AuthService.IsAuthenticated}");

            if (App.AuthService.IsAuthenticated && App.AuthService.CurrentUser != null)
            {
                // Показываем панель пользователя
                UserPanel.IsVisible = true;
                GuestPanel.IsVisible = false;
                UserNameLabel.Text = App.AuthService.CurrentUser.Login;

                // Показываем панель добавления заметки
                AddNoteButton.IsEnabled = true;
                TitleEntry.IsEnabled = true;
                ArticleEditor.IsEnabled = true;

                TitleEntry.Placeholder = "Заголовок заметки";
                ArticleEditor.Placeholder = "Содержание заметки...";
            }
            else
            {
                // Показываем гостевую панель
                UserPanel.IsVisible = false;
                GuestPanel.IsVisible = true;

                // Скрываем панель добавления заметки
                AddNoteButton.IsEnabled = false;
                TitleEntry.IsEnabled = false;
                ArticleEditor.IsEnabled = false;

                TitleEntry.Placeholder = "Для добавления заметок войдите в систему";
                ArticleEditor.Placeholder = "Авторизуйтесь, чтобы создавать заметки";
            }

            // Обновляем счетчики
            UpdateNotesCounter();

            Debug.WriteLine("UI успешно обновлен");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка в UpdateUIForAuthStatus: {ex.Message}");
        }
    }

    // Загрузка заметок с сервера
    public async Task LoadNotes()
    {
        if (_isLoading) return;
        _isLoading = true;

        try
        {
            Debug.WriteLine("=== Загрузка заметок ===");

            // Показываем индикатор загрузки
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            var notesUrl = $"{API_BASE}/api/Notes";
            Debug.WriteLine($"Запрос к: {notesUrl}");

            var response = await _client.GetAsync(notesUrl);
            Debug.WriteLine($"Статус ответа: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var notes = ParseNotesFromJson(content);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    Notes.Clear();

                    if (notes != null && notes.Count > 0)
                    {
                        // Добавляем вычисляемые свойства для отображения
                        foreach (var note in notes)
                        {
                            note.ShortArticle = note.Article.Length > 150
                                ? note.Article.Substring(0, 150) + "..."
                                : note.Article;

                            note.CreatedString = note.Created.ToString("dd.MM.yyyy");

                            // Определяем, является ли заметка "моей"
                            if (App.AuthService.IsAuthenticated && App.AuthService.CurrentUser != null)
                            {
                                note.IsMyNote = note.AuthorId == App.AuthService.CurrentUser.AuthorId;
                            }
                            else
                            {
                                note.IsMyNote = false;
                            }

                            Notes.Add(note);
                        }

                        Debug.WriteLine($"Загружено {notes.Count} заметок");
                    }
                    else
                    {
                        AddTestData();
                    }

                    // Обновляем счетчики
                    UpdateNotesCounter();
                });
            }
            else
            {
                Debug.WriteLine($"Ошибка сервера: {response.StatusCode}");
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    AddTestData();
                });
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка загрузки: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                AddTestData();
            });
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
            _isLoading = false;
            Debug.WriteLine("=== Загрузка завершена ===");
        }
    }

    // Парсинг JSON с заметками
    private List<NoteItem> ParseNotesFromJson(string json)
    {
        try
        {
            var notes = new List<NoteItem>();

            if (string.IsNullOrEmpty(json) || json == "[]" || json == "null")
            {
                Debug.WriteLine("Пустой JSON ответ");
                return notes;
            }

            var jArray = JArray.Parse(json);
            Debug.WriteLine($"Найдено {jArray.Count} элементов");

            foreach (var item in jArray)
            {
                try
                {
                    var note = new NoteItem
                    {
                        NoteId = item["noteId"]?.Value<int>() ??
                                item["id"]?.Value<int>() ??
                                item["Id"]?.Value<int>() ?? 0,
                        Title = item["title"]?.Value<string>() ??
                               item["Title"]?.Value<string>() ??
                               "Без названия",
                        Article = item["article"]?.Value<string>() ??
                                 item["Article"]?.Value<string>() ??
                                 item["content"]?.Value<string>() ??
                                 "",
                        AuthorId = item["authorId"]?.Value<int>() ??
                                  item["AuthorId"]?.Value<int>() ??
                                  item["userId"]?.Value<int>() ?? 0
                    };

                    // Обработка даты
                    if (item["createdAt"] != null)
                    {
                        if (DateTime.TryParse(item["createdAt"].Value<string>(), out DateTime createdAt))
                        {
                            note.Created = createdAt;
                        }
                        else
                        {
                            note.Created = DateTime.Now;
                        }
                    }
                    else
                    {
                        note.Created = DateTime.Now;
                    }

                    // Обработка автора
                    var authorToken = item["author"];
                    if (authorToken != null)
                    {
                        if (authorToken.Type == JTokenType.String)
                        {
                            note.Author = authorToken.Value<string>();
                        }
                        else if (authorToken.Type == JTokenType.Object)
                        {
                            note.Author = authorToken["login"]?.Value<string>() ??
                                         authorToken["Login"]?.Value<string>() ??
                                         authorToken["name"]?.Value<string>() ??
                                         "Неизвестный";
                        }
                    }
                    else
                    {
                        note.Author = "Гость";
                    }

                    notes.Add(note);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Ошибка парсинга элемента: {ex.Message}");
                }
            }

            return notes;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка парсинга JSON: {ex.Message}");
            return null;
        }
    }

    // Добавление тестовых данных
    private void AddTestData()
    {
        Notes.Clear();

        Notes.Add(new NoteItem
        {
            NoteId = 1,
            Title = "Добро пожаловать в Notes App!",
            Article = "Это тестовая заметка. Создавайте свои заметки и делитесь ими с другими.",
            Author = "Система",
            AuthorId = 0,
            Created = DateTime.Now.AddDays(-1),
            ShortArticle = "Это тестовая заметка. Создавайте свои заметки...",
            CreatedString = DateTime.Now.AddDays(-1).ToString("dd.MM.yyyy"),
            IsMyNote = false
        });

        Notes.Add(new NoteItem
        {
            NoteId = 2,
            Title = "Как пользоваться приложением",
            Article = "1. Зарегистрируйтесь или войдите\n2. Создавайте заметки\n3. Просматривайте заметки других пользователей\n4. Оставляйте комментарии",
            Author = "Система",
            AuthorId = 0,
            Created = DateTime.Now.AddDays(-2),
            ShortArticle = "1. Зарегистрируйтесь или войдите\n2. Создавайте заметки...",
            CreatedString = DateTime.Now.AddDays(-2).ToString("dd.MM.yyyy"),
            IsMyNote = false
        });

        Notes.Add(new NoteItem
        {
            NoteId = 3,
            Title = "Пример заметки",
            Article = "Здесь вы можете написать любой текст: мысли, идеи, планы, списки дел.",
            Author = "Гость",
            AuthorId = 0,
            Created = DateTime.Now.AddHours(-5),
            ShortArticle = "Здесь вы можете написать любой текст: мысли, идеи...",
            CreatedString = DateTime.Now.AddHours(-5).ToString("dd.MM.yyyy"),
            IsMyNote = false
        });

        Debug.WriteLine("Добавлены тестовые данные");
        UpdateNotesCounter();
    }

    // Обновление счетчиков заметок
    private void UpdateNotesCounter()
    {
        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Общее количество заметок
                int totalNotes = Notes.Count;
                TotalNotesLabel.Text = totalNotes.ToString();
                HeaderCounter.Text = $"{totalNotes} {GetNoun(totalNotes, "заметка", "заметки", "заметок")}";

                // Количество моих заметок
                int myNotes = 0;
                int todayNotes = 0;
                var today = DateTime.Now.Date;

                if (App.AuthService.IsAuthenticated && App.AuthService.CurrentUser != null)
                {
                    myNotes = Notes.Count(n => n.AuthorId == App.AuthService.CurrentUser.AuthorId);

                    // Заметки за сегодня
                    todayNotes = Notes.Count(n => n.Created.Date == today);
                }

                MyNotesLabel.Text = myNotes.ToString();
                TodayNotesLabel.Text = todayNotes.ToString();

                // Показываем/скрываем счетчик "мои заметки" если пользователь не авторизован
                if (!App.AuthService.IsAuthenticated)
                {
                    MyNotesLabel.Text = "—";
                }

                Debug.WriteLine($"Счетчики: Всего={totalNotes}, Мои={myNotes}, Сегодня={todayNotes}");
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка обновления счетчиков: {ex.Message}");
        }
    }

    // Вспомогательный метод для склонения слов
    private string GetNoun(int number, string one, string two, string five)
    {
        number = Math.Abs(number);
        number %= 100;

        if (number >= 11 && number <= 19)
            return five;

        number %= 10;
        if (number == 1)
            return one;
        if (number >= 2 && number <= 4)
            return two;
        return five;
    }

    // Добавление новой заметки
    private async void AddNote_Clicked(object sender, EventArgs e)
    {
        if (!App.AuthService.IsAuthenticated)
        {
            await DisplayAlert("Ошибка", "Вы не авторизованы.", "ОК");
            return;
        }

        var user = App.AuthService.CurrentUser;

        if (user == null || user.AuthorId <= 0)
        {
            await DisplayAlert("Ошибка", "Некорректный ID пользователя. Перезайдите в систему.", "ОК");
            return;
        }

        var title = TitleEntry.Text?.Trim();
        var article = ArticleEditor.Text?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            await DisplayAlert("Ошибка", "Введите заголовок", "ОК");
            return;
        }

        if (string.IsNullOrEmpty(article))
        {
            await DisplayAlert("Ошибка", "Введите содержание", "ОК");
            return;
        }

        try
        {
            AddNoteButton.IsEnabled = false;
            AddNoteButton.Text = "Добавление...";

            int authorIdToSend = user.AuthorId;

            var noteData = new
            {
                Title = title,
                Article = article,
                AuthorId = authorIdToSend
            };

            string json = JsonConvert.SerializeObject(noteData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _client.PostAsync($"{API_BASE}/api/Notes", content);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Успех", "Заметка добавлена!", "ОК");
                TitleEntry.Text = "";
                ArticleEditor.Text = "";
                await LoadNotes();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Не удалось добавить заметку.\n{response.StatusCode}", "ОК");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Ошибка: " + ex.Message);
            await DisplayAlert("Ошибка", ex.Message, "ОК");
        }
        finally
        {
            AddNoteButton.IsEnabled = true;
            AddNoteButton.Text = "📝 Добавить заметку";
        }
    }

    // Открытие страницы комментариев
    private async Task OpenCommentsPage(int noteId)
    {
        Debug.WriteLine($"Открываем комментарии для заметки ID: {noteId}");

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            if (noteId > 0)
            {
                await Navigation.PushAsync(new CommentsPage(noteId));
            }
            else
            {
                await DisplayAlert("Информация", "Тестовая заметка - комментарии недоступны", "ОК");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка перехода: {ex.Message}");
            await DisplayAlert("Ошибка", $"Не удалось открыть комментарии: {ex.Message}", "ОК");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }

        NotesList.SelectedItem = null;
    }

    // Обработчики UI событий
    private async void NotesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection == null || e.CurrentSelection.Count == 0)
            return;

        var note = e.CurrentSelection[0] as NoteItem;

        if (note != null)
        {
            await OpenCommentsPage(note.NoteId);
        }

        NotesList.SelectedItem = null;
    }

    private void OnRefreshClicked(object sender, EventArgs e)
    {
        Debug.WriteLine("Обновление списка заметок...");
        LoadNotes();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        Debug.WriteLine("Переход на страницу входа");
        await Navigation.PushAsync(new LoginPage());
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        Debug.WriteLine("Переход на страницу регистрации");
        await Navigation.PushAsync(new RegisterPage());
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        var confirm = await DisplayAlert("Выход", "Вы действительно хотите выйти из системы?", "Да", "Нет");

        if (confirm)
        {
            Debug.WriteLine("Выход из системы");
            App.AuthService.Logout();
            UpdateUIForAuthStatus();
            await DisplayAlert("Информация", "Вы вышли из системы", "ОК");
        }
    }

    private async void OnProfileClicked(object sender, EventArgs e)
    {
        if (App.AuthService.IsAuthenticated && App.AuthService.CurrentUser != null)
        {
            int userNotesCount = Notes.Count(n => n.AuthorId == App.AuthService.CurrentUser.AuthorId);

            await DisplayAlert("Профиль пользователя",
                $"👤 Логин: {App.AuthService.CurrentUser.Login}\n" +
                $"🆔 ID: {App.AuthService.CurrentUser.AuthorId}\n\n" +
                $"Статус: Авторизован\n" +
                $"Заметок создано: {userNotesCount}",
                "ОК");
        }
        else
        {
            await DisplayAlert("Профиль", "Вы не авторизованы", "ОК");
        }
    }
}