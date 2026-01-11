using System.Configuration;
using System.Data;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WpfApp3.Services;
using WpfApp3.Services.Interfaces;
using WpfApp3.ViewModels;

namespace WpfApp3
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider _serviceProvider;

        public App()
        {
            // Cấu hình Dependency Injection
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);
            _serviceProvider = serviceCollection.BuildServiceProvider();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Đăng ký Services
            services.AddSingleton<IPersistenceService, PersistenceService>();
            services.AddSingleton<IOcrService, OcrService>();
            services.AddSingleton<IActionService, ActionService>();
            services.AddSingleton<ClipboardMonitorService>();
            services.AddSingleton<IUrlSafetyService, UrlSafetyService>(); 
            // Đăng ký ViewModel
            services.AddSingleton<ClipboardViewModel>();

            // Đăng ký MainWindow
            services.AddSingleton<MainWindow>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Lấy MainWindow từ DI container
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }
}
