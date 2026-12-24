using LifeStyle.Models;

namespace LifeStyle.Services;

public record ResumeQuotidien(
    decimal MinimumVitalStrictJour,
    decimal MinimumEquilibreCompletJour,
    decimal PlafondMaxGlobalJour,        // Salaire / jours du mois
    decimal EnveloppeMaxVariableJour,    // (Salaire - Loyer - Dettes) / jours restants
    decimal TotalVitalMensuel,
    decimal TotalNonVitalMensuel,
    decimal TotalMensuelRequis,
    decimal RevenusDeclaresCeMois,
    decimal EcartRestantACouvrir
);

public record SuggestionReduction(
    PosteBudgetaire Poste,
    decimal AncienMontant,
    decimal NouveauMontantSuggere
)
{
    public decimal Economie => AncienMontant - NouveauMontantSuggere;
}

public record PlanOptimisation(
    bool EstEquilibre,
    bool DeficitVitalImpossible,
    string MessageConseil,
    decimal MontantAReduire,
    List<SuggestionReduction> Suggestions
);

public record BilanProjet(
    double PourcentageAccomplissement,
    decimal ResteBudget,
    StatutProjet Verdict,
    string MessageVerdict
);

public class FinanceCalculService
{
    public ResumeQuotidien CalculerBesoinQuotidien(
        IEnumerable<PosteBudgetaire> postes,
        IEnumerable<Revenu> revenusDuMois,
        decimal salaireMensuelReference,
        int joursDansLeMois,
        int joursRestantsDansLeMois)
    {
        var listePostes = postes.ToList();
        var listeRevenus = revenusDuMois.ToList();
        int nbJours = Math.Max(1, joursDansLeMois);
        int nbJoursRestants = Math.Max(1, joursRestantsDansLeMois);

        decimal vitalMensuel = listePostes
            .Where(EstPosteVital)
            .Sum(p => p.MontantMensuelCible);

        decimal nonVitalMensuel = listePostes
            .Where(p => !EstPosteVital(p))
            .Sum(p => p.MontantMensuelCible);

        decimal completMensuel = vitalMensuel + nonVitalMensuel;

        decimal chargesFixesBloquees = listePostes
            .Where(p => p.Categorie is CategoriePoste.Loyer or CategoriePoste.Dettes)
            .Sum(p => p.MontantMensuelCible);

        decimal revenusDeclares = listeRevenus
            .Where(r => r.EstDeclare)
            .Sum(r => r.Montant);

        decimal budgetRef = salaireMensuelReference > 0 ? salaireMensuelReference : revenusDeclares;

        decimal plafondGlobalJour = Math.Round(budgetRef / nbJours, 2);
        decimal resteApresFixes = Math.Max(0, budgetRef - chargesFixesBloquees);
        decimal enveloppeVariableJour = Math.Round(resteApresFixes / nbJoursRestants, 2);

        return new ResumeQuotidien(
            MinimumVitalStrictJour: Math.Round(vitalMensuel / nbJours, 2),
            MinimumEquilibreCompletJour: Math.Round(completMensuel / nbJours, 2),
            PlafondMaxGlobalJour: plafondGlobalJour,
            EnveloppeMaxVariableJour: enveloppeVariableJour,
            TotalVitalMensuel: vitalMensuel,
            TotalNonVitalMensuel: nonVitalMensuel,
            TotalMensuelRequis: completMensuel,
            RevenusDeclaresCeMois: revenusDeclares,
            EcartRestantACouvrir: Math.Max(0, completMensuel - revenusDeclares)
        );
    }

    public PlanOptimisation GenererPlanReduction(IEnumerable<PosteBudgetaire> postes, decimal salaireMensuel)
    {
        var liste = postes.ToList();
        if (salaireMensuel <= 0)
        {
            return new PlanOptimisation(false, false,
                "Indiquez votre salaire mensuel ci-dessus pour calculer un plan d'optimisation.",
                0, new());
        }

        decimal totalVital = liste.Where(EstPosteVital).Sum(p => p.MontantMensuelCible);
        decimal totalNonVital = liste.Where(p => !EstPosteVital(p)).Sum(p => p.MontantMensuelCible);
        decimal totalGlobal = totalVital + totalNonVital;

        if (totalGlobal <= salaireMensuel)
        {
            decimal surplus = salaireMensuel - totalGlobal;
            return new PlanOptimisation(true, false,
                $"Votre salaire suffit ! Vous respectez votre budget avec un surplus de {surplus:N0}.",
                0, new());
        }

        decimal depassement = totalGlobal - salaireMensuel;

        if (salaireMensuel < totalVital)
        {
            decimal manqueVital = totalVital - salaireMensuel;
            return new PlanOptimisation(false, true,
                $"Alerte : même en supprimant toutes les dépenses non-vitales, il manque {manqueVital:N0} pour couvrir vos charges vitales. Réduisez un poste fixe ou ajoutez un revenu.",
                depassement, new());
        }

        // Priorité de réduction des dépenses non-vitales :
        // 1. Loisirs -> 2. Projets -> 3. Investissement -> 4. Épargne
        var nonVitauxTries = liste
            .Where(p => !EstPosteVital(p) && p.MontantMensuelCible > 0)
            .OrderBy(p => p.Categorie switch
            {
                CategoriePoste.Loisir => 1,
                CategoriePoste.Projet => 2,
                CategoriePoste.Investissement => 3,
                CategoriePoste.Epargne => 4,
                _ => 5
            })
            .ThenByDescending(p => p.MontantMensuelCible)
            .ToList();

        var suggestions = new List<SuggestionReduction>();
        decimal resteAReduire = depassement;

        foreach (var poste in nonVitauxTries)
        {
            if (resteAReduire <= 0) break;

            decimal reductionPossible = Math.Min(poste.MontantMensuelCible, resteAReduire);
            decimal nouveauMontant = poste.MontantMensuelCible - reductionPossible;

            suggestions.Add(new SuggestionReduction(poste, poste.MontantMensuelCible, nouveauMontant));
            resteAReduire -= reductionPossible;
        }

        return new PlanOptimisation(
            EstEquilibre: false,
            DeficitVitalImpossible: false,
            MessageConseil: $"Pour tenir le mois avec {salaireMensuel:N0}, vous devez réduire vos dépenses non-vitales de {depassement:N0} :",
            MontantAReduire: depassement,
            Suggestions: suggestions
        );
    }

    private static bool EstPosteVital(PosteBudgetaire p) =>
        p.EstObligatoire ||
        p.Categorie is CategoriePoste.Loyer
                    or CategoriePoste.Dettes
                    or CategoriePoste.Transport
                    or CategoriePoste.VitalAlimentation;

    public BilanProjet EvaluerProjet(Projet projet)
    {
        var etapes = projet.Etapes.ToList();
        double totalPoids = etapes.Sum(e => e.PoidsPourcentage);
        double poidsAccompli = etapes.Where(e => e.EstAccompli).Sum(e => e.PoidsPourcentage);
        double pourcentage = totalPoids > 0 ? Math.Round((poidsAccompli / totalPoids) * 100, 1) : 0;

        decimal resteBudget = projet.BudgetAlloue - projet.MontantDepense;
        bool respectBudget = projet.MontantDepense <= projet.BudgetAlloue;
        bool delaiRespecte = DateTimeOffset.Now.Date <= projet.DateFinCible.Date;

        if (!projet.EstCloture && delaiRespecte && pourcentage < 100)
            return new(pourcentage, resteBudget, StatutProjet.EnCours, $"En cours ({pourcentage}%). Budget restant : {resteBudget:N0}.");

        if (pourcentage >= 100 && respectBudget)
            return new(pourcentage, resteBudget, StatutProjet.Reussi, $"Projet réussi à 100% dans le budget (reste : {resteBudget:N0}).");

        if (pourcentage >= 100)
            return new(pourcentage, resteBudget, StatutProjet.ReussiAvecDepassement, $"Objectifs atteints à 100%, mais dépassement de {Math.Abs(resteBudget):N0}.");

        return new(pourcentage, resteBudget, StatutProjet.Echoue, $"Échéance dépassée ({pourcentage}% accompli).");
    }
}