using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeStyle.Models;
using LifeStyle.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Realms;
using SkiaSharp;

namespace LifeStyle.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly RealmService _realmService;
    private readonly FinanceCalculService _calculService;
    private readonly RelanceNotificationService _notifService;
    private readonly ThemeService _themeService;
    private readonly IServiceProvider _serviceProvider;
    private Realm? _realm;

    [ObservableProperty] private string texteBoutonTheme = "Thème: Auto";
    // Salaire mensuel mémorisé localement
    [ObservableProperty] private string salaireMensuelTexte = string.Empty;

    // Indicateurs quotidiens
    [ObservableProperty] private decimal minimumVitalStrictJour;
    [ObservableProperty] private decimal minimumEquilibreCompletJour;
    [ObservableProperty] private decimal plafondMaxGlobalJour;
    [ObservableProperty] private decimal enveloppeMaxVariableJour;

    // Indicateurs mensuels
    [ObservableProperty] private decimal totalMensuelRequis;
    [ObservableProperty] private decimal revenusDeclaresCeMois;
    [ObservableProperty] private decimal ecartRestantACouvrir;
    [ObservableProperty] private double progressionRevenus;

    // Optimiseur / Planificateur
    [ObservableProperty] private string messageOptimisation = string.Empty;
    [ObservableProperty] private bool aDesSuggestionsReduction;
    [ObservableProperty] private bool estBudgetEquilibre;

    // Alertes revenus
    [ObservableProperty] private bool aDesRevenusEnAttente;
    [ObservableProperty] private string messageAlerteRevenu = string.Empty;

    // Charts LiveCharts2
    [ObservableProperty] private ISeries[] seriesRepartition = Array.Empty<ISeries>();
    [ObservableProperty] private ISeries[] seriesComparaison = Array.Empty<ISeries>();
    public Axis[] AxesComparaison { get; } =
    [
        new Axis { Labels = ["Salaire", "Vital", "Non-vital"] }
    ];

    public ObservableCollection<Revenu> RevenusEnAttente { get; } = new();
    public ObservableCollection<SuggestionReduction> SuggestionsReduction { get; } = new();
    public ObservableCollection<Activite> ActivitesDuJour { get; } = new();

    public DashboardViewModel(
        RealmService realmService,
        FinanceCalculService calculService,
        RelanceNotificationService notifService,
        ThemeService themeService,
        IServiceProvider serviceProvider)
    {
        _realmService = realmService;
        _calculService = calculService;
        _notifService = notifService;
        _themeService = themeService;
        _serviceProvider = serviceProvider;

        TexteBoutonTheme = $"Thème: {_themeService.ThemeActuel}";

        decimal salaireSauve = (decimal)Preferences.Default.Get("SalaireMensuel", 0.0);
        if (salaireSauve > 0)
            SalaireMensuelTexte = salaireSauve.ToString("0.##");
    }

    [RelayCommand]
    private void EnregistrerSalaireEtAnalyser()
    {
        if (decimal.TryParse(SalaireMensuelTexte, out decimal salaire) && salaire >= 0)
        {
            Preferences.Default.Set("SalaireMensuel", (double)salaire);
        }
        ChargerDonnees();
    }

    [RelayCommand]
    private async Task AppliquerPlanReductionAsync()
    {
        if (_realm == null || SuggestionsReduction.Count == 0) return;

        await _realm.WriteAsync(() =>
        {
            foreach (var sug in SuggestionsReduction)
            {
                sug.Poste.MontantMensuelCible = sug.NouveauMontantSuggere;
            }
        });

        await Shell.Current.DisplayAlertAsync("Plan appliqué",
            "Vos dépenses non-vitales ont été ajustées pour tenir le mois avec votre salaire !", "OK");
        ChargerDonnees();
    }

    public void ChargerDonnees()
    {
        _realm ??= _realmService.GetRealm();

        var postes = _realm.All<PosteBudgetaire>().ToList();
        var maintenant = DateTimeOffset.Now;
        int joursDansLeMois = DateTime.DaysInMonth(maintenant.Year, maintenant.Month);
        int joursRestants = Math.Max(1, joursDansLeMois - maintenant.Day + 1);

        var tousRevenus = _realm.All<Revenu>().ToList();
        var revenusDuMois = tousRevenus
            .Where(r => r.DatePrevue.Year == maintenant.Year && r.DatePrevue.Month == maintenant.Month)
            .ToList();

        decimal.TryParse(SalaireMensuelTexte, out decimal salaireSaisi);
        decimal salaireReference = salaireSaisi > 0
            ? salaireSaisi
            : revenusDuMois.Sum(r => r.Montant);

        var resume = _calculService.CalculerBesoinQuotidien(
            postes, revenusDuMois, salaireReference, joursDansLeMois, joursRestants);

        MinimumVitalStrictJour = resume.MinimumVitalStrictJour;
        MinimumEquilibreCompletJour = resume.MinimumEquilibreCompletJour;
        PlafondMaxGlobalJour = resume.PlafondMaxGlobalJour;
        EnveloppeMaxVariableJour = resume.EnveloppeMaxVariableJour;

        TotalMensuelRequis = resume.TotalMensuelRequis;
        RevenusDeclaresCeMois = resume.RevenusDeclaresCeMois;
        EcartRestantACouvrir = resume.EcartRestantACouvrir;

        ProgressionRevenus = TotalMensuelRequis > 0
            ? Math.Min(1.0, (double)(RevenusDeclaresCeMois / TotalMensuelRequis))
            : 0;

        // Planificateur / Réduction des dépenses non-vitales
        var plan = _calculService.GenererPlanReduction(postes, salaireReference);
        MessageOptimisation = plan.MessageConseil;
        EstBudgetEquilibre = plan.EstEquilibre;

        SuggestionsReduction.Clear();
        foreach (var s in plan.Suggestions)
            SuggestionsReduction.Add(s);

        ADesSuggestionsReduction = SuggestionsReduction.Count > 0;

        // Mise à jour des graphiques
        ConstruireGraphiques(postes, salaireReference, resume.TotalVitalMensuel, resume.TotalNonVitalMensuel);

        // Revenus en attente
        RevenusEnAttente.Clear();
        foreach (var rev in tousRevenus
            .Where(r => !r.EstDeclare && r.DatePrevue.Date <= maintenant.Date)
            .OrderBy(r => r.DatePrevue))
        {
            RevenusEnAttente.Add(rev);
        }

        ADesRevenusEnAttente = RevenusEnAttente.Count > 0;
        MessageAlerteRevenu = ADesRevenusEnAttente
            ? $"{RevenusEnAttente.Count} revenu(s) à déclarer maintenant !"
            : string.Empty;

        ActivitesDuJour.Clear();
        foreach (var act in _realm.All<Activite>().ToList()
            .Where(a => a.EstPrevuePourDate(DateTime.Today))
            .OrderBy(a => a.HeurePlanifieeMinutes))
        {
            ActivitesDuJour.Add(act);
        }
    }

    private void ConstruireGraphiques(
        List<PosteBudgetaire> postes,
        decimal salaire,
        decimal totalVital,
        decimal totalNonVital)
    {
        // 1. Camembert (Donut) de répartition par catégorie
        var parCategorie = postes
            .Where(p => p.MontantMensuelCible > 0)
            .GroupBy(p => p.Categorie)
            .Select(g => new
            {
                Nom = g.Key.ToString(),
                Total = (double)g.Sum(x => x.MontantMensuelCible)
            })
            .ToList();

        SeriesRepartition = parCategorie
            .Select(c => (ISeries)new PieSeries<double>
            {
                Name = c.Nom,
                Values = [c.Total],
                InnerRadius = 45
            })
            .ToArray();

        // 2. Barres comparatives Salaire vs Vital vs Non-vital
        SeriesComparaison =
        [
            new ColumnSeries<double>
            {
                Name = "Montant",
                Values = [(double)salaire, (double)totalVital, (double)totalNonVital],
                Fill = new SolidColorPaint(SKColors.DodgerBlue)
            }
        ];
    }

    public async Task DeclarerRevenuAsync(Revenu revenu)
    {
        if (_realm == null) return;
        await _realm.WriteAsync(() => revenu.DateDeclaration = DateTimeOffset.Now);
        _notifService.AnnulerRelance(revenu.NotificationId);
        ChargerDonnees();
    }
}