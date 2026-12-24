using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeStyle.Models;
using LifeStyle.Services;
using Realms;

namespace LifeStyle.ViewModels;

public partial class ActivitesViewModel : ObservableObject
{
    private readonly RealmService _realmService;
    private readonly RelanceNotificationService _notifService;
    private Realm? _realm;

    [ObservableProperty] private TypeActivite typeSelectionne = TypeActivite.Trading;
    [ObservableProperty] private string titreActivite = string.Empty;
    [ObservableProperty] private TimeSpan? heurePlanifiee = new TimeSpan(8, 0, 0);
    [ObservableProperty] private string dureeMinutesTexte = "60";
    [ObservableProperty] private string resumeJournee = "0 / 0 terminée(s) aujourd'hui";
    [ObservableProperty] private string filtreActif = "Tout";

    [ObservableProperty] private DateTime? datePlanifiee = DateTime.Today;
    [ObservableProperty] private FrequenceActivite frequenceSelectionnee = FrequenceActivite.UneFois;

    public List<FrequenceActivite> FrequencesDisponibles { get; } =
        Enum.GetValues<FrequenceActivite>().ToList();

    public List<TypeActivite> TypesDisponibles { get; } = Enum.GetValues<TypeActivite>().ToList();
    public ObservableCollection<Activite> Activites { get; } = new();

    public ActivitesViewModel(RealmService realmService, RelanceNotificationService notifService)
    {
        _realmService = realmService;
        _notifService = notifService;
    }

    public void ChargerDonnees()
    {
        _realm ??= _realmService.GetRealm();
        var toutes = _realm.All<Activite>().ToList();

        // Remise à zéro automatique si la dernière validation date d'un jour précédent
        var aReset = toutes.Where(a =>
            a.EstCompleteAujourdHui &&
            a.DerniereValidation.HasValue &&
            a.DerniereValidation.Value.LocalDateTime.Date < DateTime.Today).ToList();

        if (aReset.Count > 0)
        {
            _realm.Write(() =>
            {
                foreach (var a in aReset) a.EstCompleteAujourdHui = false;
            });
        }

        int faites = toutes.Count(a => a.EstCompleteAujourdHui);
        ResumeJournee = $"{faites} / {toutes.Count} activité(s) terminée(s) aujourd'hui";

        var filtrees = FiltreActif == "Tout"
            ? toutes
            : toutes.Where(a => a.Type.ToString() == FiltreActif);

        Activites.Clear();
        foreach (var act in filtrees
            .OrderBy(a => a.DatePlanifiee)
            .ThenBy(a => a.HeurePlanifieeMinutes))
        {
            Activites.Add(act);
        }
    } // <-- C'est cette accolade qui manquait !

    [RelayCommand]
    private void Filtrer(string filtre)
    {
        FiltreActif = filtre;
        ChargerDonnees();
    }

    [RelayCommand]
    private async Task AjouterActiviteAsync()
    {
        if (string.IsNullOrWhiteSpace(TitreActivite) ||
            !int.TryParse(DureeMinutesTexte, out int duree) || duree <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Attention", "Entrez un titre et une durée en minutes.", "OK");
            return;
        }

        var dateChoisie = (DatePlanifiee ?? DateTime.Today).Date;
        var heureChoisie = HeurePlanifiee ?? new TimeSpan(8, 0, 0);

        if (FrequenceSelectionnee == FrequenceActivite.UneFois &&
            dateChoisie.Add(heureChoisie) <= DateTime.Now)
        {
            await Shell.Current.DisplayAlertAsync("Date passée",
                "Pour une activité ponctuelle, choisissez une date et une heure dans le futur.", "OK");
            return;
        }

        _realm ??= _realmService.GetRealm();
        var nouvelle = new Activite
        {
            Type = TypeSelectionne,
            Titre = TitreActivite.Trim(),
            DatePlanifiee = new DateTimeOffset(dateChoisie),
            HeurePlanifiee = heureChoisie,
            Frequence = FrequenceSelectionnee,
            DureeMinutes = duree,
            NotificationId = Random.Shared.Next(1000000, 9999999),
            EstCompleteAujourdHui = false
        };

        await _realm.WriteAsync(() => _realm.Add(nouvelle));
        await _notifService.PlanifierRappelActiviteAsync(nouvelle);

        TitreActivite = string.Empty;
        ChargerDonnees();
        await Shell.Current.DisplayAlertAsync("Planifié",
            $"Activité enregistrée avec rappel programmé le {dateChoisie:dd/MM/yyyy} à {heureChoisie:hh\\:mm}.", "OK");
    }

    public async Task BasculerValidationAsync(Activite activite)
    {
        if (_realm == null) return;
        await _realm.WriteAsync(() =>
        {
            activite.EstCompleteAujourdHui = !activite.EstCompleteAujourdHui;
            if (activite.EstCompleteAujourdHui)
                activite.DerniereValidation = DateTimeOffset.Now;
        });
        ChargerDonnees();
    }

    public async Task SupprimerActiviteAsync(Activite activite)
    {
        if (_realm == null) return;
        _notifService.AnnulerRelance(activite.NotificationId);
        await _realm.WriteAsync(() => _realm.Remove(activite));
        ChargerDonnees();
    }
}