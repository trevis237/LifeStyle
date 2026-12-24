using LifeStyle.Models;
using LifeStyle.ViewModels;

namespace LifeStyle.Views;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _vm;

    public DashboardPage(DashboardViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.ChargerDonnees();
    }

    private async void OnDeclarerRevenuClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Revenu revenu)
        {
            await _vm.DeclarerRevenuAsync(revenu);
        }
    }
}