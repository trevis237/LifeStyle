using CommunityToolkit.Maui;
using LifeStyle.Services;
using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;
using LifeStyle.ViewModels;
using LifeStyle.Views;
using LiveChartsCore.SkiaSharpView.Maui;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace LifeStyle
{
    public static class MauiProgramExtensions
    {
        public static MauiAppBuilder UseSharedMauiApp(this MauiAppBuilder builder)
        {
            builder
                .UseSkiaSharp()
                .UseLiveCharts()
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseLocalNotification()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            // Enregistrement des services
            builder.Services.AddSingleton<RealmService>();
            builder.Services.AddSingleton<FinanceCalculService>();
            builder.Services.AddSingleton<RelanceNotificationService>();

            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<BudgetViewModel>();

            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<BudgetPage>();
            builder.Services.AddTransient<ProjetsPage>();
            builder.Services.AddTransient<ActivitesPage>();

            builder.Services.AddSingleton<ThemeService>();

            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();

            builder.Services.AddTransient<ProjetsViewModel>();
            builder.Services.AddTransient<ActivitesViewModel>();

            return builder;
        }
    }
}
