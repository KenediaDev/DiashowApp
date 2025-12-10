using DiashowApp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;
using Wpf.Ui;

namespace DiashowApp.Extensions
{
    public static class HostExtension
    {
        public static IHost ConfigureServicesAndBuild(this IHostBuilder hostBuilder)
        {
            hostBuilder.ConfigureServices((hostContext, services) =>
            {
                services.AddScoped<ISnackbarService, SnackbarService>();
                services.AddScoped<INavigationService, NavigationService>();
                services.AddScoped<IContentDialogService, ContentDialogService>();
                services.AddScoped<ImageService>();
                services.AddScoped<MainWindow>();
            });

            return hostBuilder.Build();
        }
    }
}
