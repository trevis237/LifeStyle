using LifeStyle.Services;
using LifeStyle.Views;

namespace LifeStyle;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider, ThemeService themeService)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        themeService.AppliquerThemeSauvegarde();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
        return new Window(loginPage);
    }
}