using DesktopNotes.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;

namespace DesktopNotes;

public partial class CommentsPage : ContentPage
{
    private const string API_BASE = "https://localhost:5001";
    private readonly HttpClient _client;
    private readonly int _noteId;

    public ObservableCollection<CommentItem> Comments { get; set; } = new ObservableCollection<CommentItem>();

    // Конструктор с одним параметром
    public CommentsPage(int noteId)
    {
        InitializeComponent();
        _noteId = noteId;

        // Настройка HttpClient с использованием единого AuthService
        _client = App.AuthService.GetHttpClient();

        CommentsList.ItemsSource = Comments;
        _client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        Title = $"Комментарии к заметке #{noteId}";
        UpdateUIForAuthStatus();
        LoadComments();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateUIForAuthStatus();
    }

    private void UpdateUIForAuthStatus()
    {
        if (App.AuthService.IsAuthenticated)
        {
            AddCommentButton.IsEnabled = true;
            CommentEditor.IsEnabled = true;
            CommentEditor.Placeholder = "Введите ваш комментарий...";
            AuthMessage.IsVisible = false;
        }
        else
        {
            AddCommentButton.IsEnabled = false;
            CommentEditor.IsEnabled = false;
            CommentEditor.Placeholder = "Для добавления комментариев необходимо войти в систему";
            AuthMessage.IsVisible = true;
        }
    }

    private async void LoadComments()
    {
        try
        {
            Debug.WriteLine($"=== ЗАГРУЗКА КОММЕНТАРИЕВ ===");
            Debug.WriteLine($"Заметка ID: {_noteId}");

            var commentsUrl = $"{API_BASE}/api/CommentsApi/note/{_noteId}";
            Debug.WriteLine($"Запрос к: {commentsUrl}");

            var response = await _client.GetAsync(commentsUrl);

            Debug.WriteLine($"Статус ответа: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Полученные данные: {content}");

                var comments = ParseCommentsFromJson(content);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    Comments.Clear();
                    if (comments != null && comments.Count > 0)
                    {
                        foreach (var c in comments)
                        {
                            Comments.Add(c);
                            Debug.WriteLine($"Добавлен комментарий: {c.Author} - {c.Comment}");
                        }
                        Debug.WriteLine($"Загружено {comments.Count} комментариев");
                    }
                    else
                    {
                        Comments.Add(new CommentItem
                        {
                            IdComment = 0,
                            NoteId = _noteId,
                            Author = "Система",
                            Comment = "Комментариев пока нет. Будьте первым!",
                            Created = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                            AuthorId = 0
                        });
                    }
                });
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await DisplayAlert("Информация",
                        $"Не удалось загрузить комментарии: {response.StatusCode}", "ОК");
                    AddTestComments();
                });
            }
        }
        catch (Exception ex)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                Debug.WriteLine($"Ошибка: {ex.Message}");
                await DisplayAlert("Ошибка",
                    $"Не удалось загрузить комментарии: {ex.Message}", "ОК");
                AddTestComments();
            });
        }
    }

    private List<CommentItem> ParseCommentsFromJson(string json)
    {
        try
        {
            var comments = new List<CommentItem>();

            if (string.IsNullOrEmpty(json) || json == "[]")
            {
                return comments;
            }

            var jArray = JArray.Parse(json);

            foreach (var item in jArray)
            {
                var comment = new CommentItem
                {
                    IdComment = item["idComment"]?.Value<int>() ?? 0,
                    NoteId = item["noteId"]?.Value<int>() ?? 0,
                    Comment = item["comment"]?.Value<string>() ?? "",
                    AuthorId = item["authorId"]?.Value<int>() ?? 0
                };

                // Обработка поля created
                if (item["created"] != null)
                {
                    var createdStr = item["created"].Value<string>();
                    if (DateTime.TryParse(createdStr, out DateTime createdDate))
                    {
                        comment.Created = createdDate.ToString("dd.MM.yyyy HH:mm");
                    }
                    else
                    {
                        comment.Created = createdStr;
                    }
                }

                // Обработка поля author
                var authorToken = item["author"];
                if (authorToken != null)
                {
                    if (authorToken.Type == JTokenType.String)
                    {
                        comment.Author = authorToken.Value<string>();
                    }
                    else if (authorToken.Type == JTokenType.Object)
                    {
                        comment.Author = authorToken["login"]?.Value<string>() ?? "Неизвестный";
                    }
                }
                else
                {
                    comment.Author = "Гость";
                }

                comments.Add(comment);
            }

            return comments;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка парсинга комментариев: {ex.Message}");
            return new List<CommentItem>();
        }
    }

    private void AddTestComments()
    {
        Comments.Clear();
        Comments.Add(new CommentItem
        {
            IdComment = 1,
            NoteId = _noteId,
            Author = "Тестовый пользователь",
            Comment = "Это тестовый комментарий",
            Created = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
            AuthorId = 1
        });
    }

    private async void AddComment_Clicked(object sender, EventArgs e)
    {
        // Проверяем авторизацию
        if (!App.AuthService.IsAuthenticated)
        {
            var result = await DisplayAlert("Требуется авторизация",
                "Для добавления комментариев необходимо войти в систему. Хотите войти?",
                "Войти", "Отмена");

            if (result)
            {
                await Navigation.PushAsync(new LoginPage());
            }
            return;
        }

        var text = CommentEditor.Text?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            await DisplayAlert("Ошибка", "Введите текст комментария", "ОК");
            return;
        }

        try
        {
            // Создаем объект для отправки
            var commentData = new
            {
                noteId = _noteId,
                comment = text,
                authorId = App.AuthService.CurrentUser.AuthorId
            };

            var json = JsonConvert.SerializeObject(commentData);
            Debug.WriteLine($"Отправляем JSON: {json}");

            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var postUrl = $"{API_BASE}/api/CommentsApi";
            Debug.WriteLine($"POST запрос к: {postUrl}");

            var response = await _client.PostAsync(postUrl, content);

            Debug.WriteLine($"Статус ответа: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Ответ сервера: {responseContent}");

                // Обновляем список комментариев
                LoadComments();

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    CommentEditor.Text = "";
                });

                await DisplayAlert("Успех", "Комментарий добавлен", "ОК");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Ошибка: {errorContent}");
                await DisplayAlert("Ошибка",
                    $"Не удалось добавить комментарий: {response.StatusCode}", "ОК");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Ошибка: {ex.Message}");
            await DisplayAlert("Ошибка", $"Ошибка: {ex.Message}", "ОК");
        }
    }

    private void OnRefreshCommentsClicked(object sender, EventArgs e)
    {
        LoadComments();
    }

    private void OnClearClicked(object sender, EventArgs e)
    {
        CommentEditor.Text = string.Empty;
    }

    private async void OnLoginTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new LoginPage());
    }
}