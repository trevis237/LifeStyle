using LifeStyle.Models;
using LifeStyle.ViewModels;

namespace LifeStyle.Views;

public partial class ProjetsPage : ContentPage
{
    private readonly ProjetsViewModel _vm;

    public ProjetsPage(ProjetsViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.ChargerDonnees();
    }

    private void OnGererProjetClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Projet projet)
            _vm.SelectionnerProjet(projet);
    }

    private async void OnBasculerEtapeClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is ObjectifEtape etape)
            await _vm.BasculerEtapeAsync(etape);
    }
}