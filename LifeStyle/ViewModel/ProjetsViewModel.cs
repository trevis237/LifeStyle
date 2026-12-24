using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeStyle.Models;
using LifeStyle.Services;
using Realms;

namespace LifeStyle.ViewModels;

public partial class ProjetsViewModel : ObservableObject
{
    private readonly RealmService _realmService;
    private readonly FinanceCalculService _calculService;
    private Realm? _realm;

    // Création projet
    [ObservableProperty] private string titreProjet = string.Empty;
    [ObservableProperty] private string budgetAlloueTexte = string.Empty;
    [ObservableProperty] private DateTime? dateFinCible = DateTime.Today.AddMonths(3);

    // Détail projet sélectionné
    [ObservableProperty] private Projet? projetSelectionne;
    [ObservableProperty] private bool aProjetSelectionne;
    [ObservableProperty] private double pourcentageAccomplissement;
    [ObservableProperty] private double progressionBarre; // 0 à 1
    [ObservableProperty] private decimal resteBudget;
    [ObservableProperty] private string messageVerdict = string.Empty;

    // Ajout dépense & étape sur projet sélectionné
    [ObservableProperty] private string montantDepenseAjoutTexte = string.Empty;
    [ObservableProperty] private string titreEtape = string.Empty;
    [ObservableProperty] private HorizonObjectif horizonSelectionne = HorizonObjectif.CourtTerme;
    [ObservableProperty] private string poidsEtapeTexte = "20";

    public List<HorizonObjectif> HorizonsDisponibles { get; } = Enum.GetValues<HorizonObjectif>().ToList();
    public ObservableCollection<Projet> Projets { get; } = new();
    public ObservableCollection<ObjectifEtape> EtapesProjet { get; } = new();

    public ProjetsViewModel(RealmService realmService, FinanceCalculService calculService)
    {
        _realmService = realmService;
        _calculService = calculService;
    }

    public void ChargerDonnees()
    {
        _realm ??= _realmService.GetRealm();

        Projets.Clear();
        foreach (var p in _realm.All<Projet>().ToList())
            Projets.Add(p);

        if (ProjetSelectionne != null)
            ActualiserDetailProjet();
    }

    [RelayCommand]
    private async Task CreerProjetAsync()
    {
        if (string.IsNullOrWhiteSpace(TitreProjet) ||
            !decimal.TryParse(BudgetAlloueTexte, out decimal budget) || budget <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Attention", "Entrez un titre et un budget alloué valide.", "OK");
            return;
        }

        _realm ??= _realmService.GetRealm();
        var nouveau = new Projet
        {
            Titre = TitreProjet.Trim(),
            BudgetAlloue = budget,
            MontantDepense = 0,
            DateDebut = DateTimeOffset.Now,
            DateFinCible = new DateTimeOffset(DateFinCible ?? DateTime.Today.AddMonths(3)),
            EstCloture = false
        };

        await _realm.WriteAsync(() => _realm.Add(nouveau));

        TitreProjet = string.Empty;
        BudgetAlloueTexte = string.Empty;
        ChargerDonnees();
        SelectionnerProjet(nouveau);
    }

    public void SelectionnerProjet(Projet projet)
    {
        ProjetSelectionne = projet;
        AProjetSelectionne = true;
        ActualiserDetailProjet();
    }

    private void ActualiserDetailProjet()
    {
        if (ProjetSelectionne == null) return;

        var bilan = _calculService.EvaluerProjet(ProjetSelectionne);
        PourcentageAccomplissement = bilan.PourcentageAccomplissement;
        ProgressionBarre = bilan.PourcentageAccomplissement / 100.0;
        ResteBudget = bilan.ResteBudget;
        MessageVerdict = bilan.MessageVerdict;

        EtapesProjet.Clear();
        foreach (var e in ProjetSelectionne.Etapes.OrderBy(x => x.HorizonRaw))
            EtapesProjet.Add(e);
    }

    [RelayCommand]
    private async Task AjouterDepenseProjetAsync()
    {
        if (ProjetSelectionne == null || _realm == null) return;
        if (!decimal.TryParse(MontantDepenseAjoutTexte, out decimal depense) || depense <= 0) return;

        await _realm.WriteAsync(() => ProjetSelectionne.MontantDepense += depense);
        MontantDepenseAjoutTexte = string.Empty;
        ActualiserDetailProjet();
    }

    [RelayCommand]
    private async Task AjouterEtapeAsync()
    {
        if (ProjetSelectionne == null || _realm == null) return;
        if (string.IsNullOrWhiteSpace(TitreEtape) || !int.TryParse(PoidsEtapeTexte, out int poids) || poids <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Attention", "Saisissez un titre d'objectif et un poids (%).", "OK");
            return;
        }

        await _realm.WriteAsync(() =>
        {
            ProjetSelectionne.Etapes.Add(new ObjectifEtape
            {
                Titre = TitreEtape.Trim(),
                Horizon = HorizonSelectionne,
                PoidsPourcentage = poids,
                EstAccompli = false,
                DateLimite = ProjetSelectionne.DateFinCible
            });
        });

        TitreEtape = string.Empty;
        ActualiserDetailProjet();
    }

    public async Task BasculerEtapeAsync(ObjectifEtape etape)
    {
        if (_realm == null) return;
        await _realm.WriteAsync(() => etape.EstAccompli = !etape.EstAccompli);
        ActualiserDetailProjet();
    }

    [RelayCommand]
    private async Task CloturerEtEvaluerAsync()
    {
        if (ProjetSelectionne == null || _realm == null) return;
        await _realm.WriteAsync(() => ProjetSelectionne.EstCloture = true);
        ActualiserDetailProjet();
        await Shell.Current.DisplayAlertAsync("Verdict du projet", MessageVerdict, "OK");
    }
}