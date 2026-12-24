using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeStyle.Models;
using LifeStyle.Services;
using Realms;

namespace LifeStyle.ViewModels;

public partial class BudgetViewModel : ObservableObject
{
    private readonly RealmService _realmService;
    private readonly RelanceNotificationService _notifService;
    private readonly ThemeService _themeService;
    private readonly IServiceProvider _serviceProvider;
    private Realm? _realm;

    [ObservableProperty] private string nomPoste = string.Empty;
    [ObservableProperty] private CategoriePoste categorieSelectionnee = CategoriePoste.Loyer;
    [ObservableProperty] private string montantPosteTexte = string.Empty;
    [ObservableProperty] private bool estObligatoire = true;
    [ObservableProperty] private string detteTotaleTexte = string.Empty;
    [ObservableProperty] private bool estUneDette;

    [ObservableProperty] private string sourceRevenu = string.Empty;
    [ObservableProperty] private string montantRevenuTexte = string.Empty;
    [ObservableProperty] private DateTime? datePrevueRevenu = DateTime.Today;

    private PosteBudgetaire? _posteEnEdition;
    [ObservableProperty] private bool estEnEdition;
    [ObservableProperty] private string texteBoutonPoste = "Enregistrer le poste";

    public List<CategoriePoste> CategoriesDisponibles { get; } =
        Enum.GetValues<CategoriePoste>().ToList();

    public ObservableCollection<PosteBudgetaire> Postes { get; } = new();
    public ObservableCollection<Revenu> Revenus { get; } = new();

    public BudgetViewModel(RealmService realmService, RelanceNotificationService notifService)
    {
        _realmService = realmService;
        _notifService = notifService;
    }

    [ObservableProperty] private string texteBoutonTheme = "Thème: Auto";
    public string NomUtilisateur => Preferences.Default.Get("AuthUserName", "Utilisateur");

    [RelayCommand]
    private void BasculerTheme()
    {
        string suivant = _themeService.ThemeActuel switch
        {
            "Auto" => "Clair",
            "Clair" => "Sombre",
            _ => "Auto"
        };
        _themeService.AppliquerTheme(suivant);
        TexteBoutonTheme = $"Thème: {suivant}";
    }

    [RelayCommand]
    private void Deconnexion()
    {
        if (Application.Current?.Windows.Count > 0)
            Application.Current.Windows[0].Page = _serviceProvider.GetRequiredService<LifeStyle.Views.LoginPage>();
    }

    partial void OnCategorieSelectionneeChanged(CategoriePoste value)
    {
        EstUneDette = value == CategoriePoste.Dettes;
        EstObligatoire = value is CategoriePoste.Loyer
                               or CategoriePoste.Dettes
                               or CategoriePoste.Transport
                               or CategoriePoste.VitalAlimentation;
    }

    public void ChargerDonnees()
    {
        _realm ??= _realmService.GetRealm();

        Postes.Clear();
        foreach (var p in _realm.All<PosteBudgetaire>().ToList())
            Postes.Add(p);

        Revenus.Clear();
        foreach (var r in _realm.All<Revenu>().ToList().OrderByDescending(x => x.DatePrevue))
            Revenus.Add(r);
    }

    [RelayCommand]
    public void DemarrerEditionPoste(PosteBudgetaire poste)
    {
        _posteEnEdition = poste;
        EstEnEdition = true;
        TexteBoutonPoste = "Mettre à jour le poste";

        NomPoste = poste.Nom;
        CategorieSelectionnee = poste.Categorie;
        MontantPosteTexte = poste.MontantMensuelCible.ToString("0.##");
        EstObligatoire = poste.EstObligatoire;
        DetteTotaleTexte = poste.DetteTotaleRestante?.ToString("0.##") ?? string.Empty;
    }

    [RelayCommand]
    private void AnnulerEdition()
    {
        _posteEnEdition = null;
        EstEnEdition = false;
        TexteBoutonPoste = "Enregistrer le poste";

        NomPoste = string.Empty;
        MontantPosteTexte = string.Empty;
        DetteTotaleTexte = string.Empty;
    }

    [RelayCommand]
    private async Task AjouterPosteAsync()
    {
        if (string.IsNullOrWhiteSpace(NomPoste) ||
            !decimal.TryParse(MontantPosteTexte, out decimal montant) || montant < 0)
        {
            await Shell.Current.DisplayAlertAsync("Attention", "Saisissez un nom et un montant mensuel valide.", "OK");
            return;
        }

        decimal? detteTotale = null;
        if (EstUneDette && decimal.TryParse(DetteTotaleTexte, out decimal detteVal))
            detteTotale = detteVal;

        _realm ??= _realmService.GetRealm();

        await _realm.WriteAsync(() =>
        {
            if (_posteEnEdition != null)
            {
                _posteEnEdition.Nom = NomPoste.Trim();
                _posteEnEdition.Categorie = CategorieSelectionnee;
                _posteEnEdition.MontantMensuelCible = montant;
                _posteEnEdition.EstObligatoire = EstObligatoire;
                _posteEnEdition.DetteTotaleRestante = detteTotale;
            }
            else
            {
                _realm.Add(new PosteBudgetaire
                {
                    Nom = NomPoste.Trim(),
                    Categorie = CategorieSelectionnee,
                    MontantMensuelCible = montant,
                    EstObligatoire = EstObligatoire,
                    DetteTotaleRestante = detteTotale
                });
            }
        });

        AnnulerEdition();
        ChargerDonnees();
    }

    [RelayCommand]
    private async Task AjouterRevenuPrevuAsync()
    {
        if (string.IsNullOrWhiteSpace(SourceRevenu) ||
            !decimal.TryParse(MontantRevenuTexte, out decimal montant) || montant <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Attention", "Saisissez une source et un montant valide.", "OK");
            return;
        }

        var dateChoisie = DatePrevueRevenu ?? DateTime.Today;
        _realm ??= _realmService.GetRealm();

        var nouveauRevenu = new Revenu
        {
            Source = SourceRevenu.Trim(),
            Montant = montant,
            DatePrevue = new DateTimeOffset(dateChoisie),
            NotificationId = Random.Shared.Next(1000, 999999)
        };

        await _realm.WriteAsync(() =>
        {
            _realm.Add(nouveauRevenu);
        });

        await _notifService.PlanifierRelanceRevenuAsync(nouveauRevenu);

        SourceRevenu = string.Empty;
        MontantRevenuTexte = string.Empty;
        ChargerDonnees();
    }

    public async Task DeclarerRevenuAsync(Revenu revenu)
    {
        if (revenu.EstDeclare || _realm == null) return;

        await _realm.WriteAsync(() =>
        {
            revenu.DateDeclaration = DateTimeOffset.Now;
        });

        _notifService.AnnulerRelance(revenu.NotificationId);
        ChargerDonnees();
    }

    public async Task SupprimerPosteAsync(PosteBudgetaire poste)
    {
        if (_realm == null) return;
        await _realm.WriteAsync(() => _realm.Remove(poste));
        ChargerDonnees();
    }
}