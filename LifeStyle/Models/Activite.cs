using MongoDB.Bson;
using Realms;

namespace LifeStyle.Models;

public partial class Activite : IRealmObject
{
    [PrimaryKey]
    public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

    public int TypeRaw { get; set; }

    [Ignored]
    public TypeActivite Type
    {
        get => (TypeActivite)TypeRaw;
        set => TypeRaw = (int)value;
    }

    public string Titre { get; set; } = string.Empty;

    // Date de l'activité (ou date de début si récurrente)
    public DateTimeOffset DatePlanifiee { get; set; } = DateTimeOffset.Now;

    public int HeurePlanifieeMinutes { get; set; }

    [Ignored]
    public TimeSpan HeurePlanifiee
    {
        get => TimeSpan.FromMinutes(HeurePlanifieeMinutes);
        set => HeurePlanifieeMinutes = (int)value.TotalMinutes;
    }

    public int FrequenceRaw { get; set; }

    [Ignored]
    public FrequenceActivite Frequence
    {
        get => (FrequenceActivite)FrequenceRaw;
        set => FrequenceRaw = (int)value;
    }

    public int DureeMinutes { get; set; }
    public int NotificationId { get; set; }

    public bool EstCompleteAujourdHui { get; set; }
    public DateTimeOffset? DerniereValidation { get; set; }

    [Ignored]
    public string ResumePlanification =>
        $"{Type} • {DatePlanifiee:dd/MM/yyyy} à {HeurePlanifiee:hh\\:mm} ({Frequence})";

    public bool EstPrevuePourDate(DateTime date) => Frequence switch
    {
        FrequenceActivite.Quotidienne => date.Date >= DatePlanifiee.LocalDateTime.Date,
        FrequenceActivite.Hebdomadaire => date.Date >= DatePlanifiee.LocalDateTime.Date &&
                                          date.DayOfWeek == DatePlanifiee.LocalDateTime.DayOfWeek,
        _ => DatePlanifiee.LocalDateTime.Date == date.Date
    };
}