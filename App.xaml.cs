using DesktopNotes.Services;
using Microsoft.Maui.Controls;

namespace DesktopNotes
{
    public partial class App : Application
    {
        // Статическое свойство для доступа к сервису авторизации
        public static AuthService AuthService { get; private set; }

        public App()
        {
            InitializeComponent();

            Console.WriteLine("=== ПРИЛОЖЕНИЕ ЗАПУЩЕНО ===");

            // Создаем единый экземпляр AuthService
            AuthService = new AuthService();
            Console.WriteLine($"AuthService создан. IsAuthenticated: {AuthService.IsAuthenticated}");

            // Стартуем с главной страницы
            var mainPage = new MainPage();
            MainPage = new NavigationPage(mainPage);
        }

        protected override void OnStart()
        {
            base.OnStart();
            Console.WriteLine("=== OnStart ВЫЗВАН ===");
        }

        protected override void OnSleep()
        {
            base.OnSleep();
            Console.WriteLine("=== OnSleep ВЫЗВАН ===");
        }

        protected override void OnResume()
        {
            base.OnResume();
            Console.WriteLine("=== OnResume ВЫЗВАН ===");
        }
    }
}