using DiashowApp.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Configuration;
using System.Data;
using System.Windows;
using Application = System.Windows.Application;

namespace DiashowApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            var hostBuilder = Host.CreateDefaultBuilder();
            ServiceHost = hostBuilder.ConfigureServicesAndBuild();

        }

        public IHost ServiceHost { get; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            MainWindow = ServiceHost.Services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
    }
}
