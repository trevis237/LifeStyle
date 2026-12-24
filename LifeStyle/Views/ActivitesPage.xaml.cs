using LifeStyle.Models;
using LifeStyle.ViewModels;

namespace LifeStyle.Views;

public partial class ActivitesPage : ContentPage
{
    private readonly ActivitesViewModel _vm;

    public ActivitesPage(ActivitesViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.ChargerDonnees();
    }

    private async void OnValiderActiviteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Activite act)
            await _vm.BasculerValidationAsync(act);
    }

    private async void OnSupprimerActiviteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Activite act)
            await _vm.SupprimerActiviteAsync(act);
    }
}