using LifeStyle.Models;
using LifeStyle.ViewModels;

namespace LifeStyle.Views;

public partial class BudgetPage : ContentPage
{
    private readonly BudgetViewModel _vm;

    public BudgetPage(BudgetViewModel vm)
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

    private void OnModifierPosteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is PosteBudgetaire poste)
        {
            _vm.DemarrerEditionPoste(poste);
        }
    }

    private async void OnSupprimerPosteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is PosteBudgetaire poste)
        {
            await _vm.SupprimerPosteAsync(poste);
        }
    }
}