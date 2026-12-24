using LifeStyle.Models;
using Realms;

namespace LifeStyle.Services;

public class RealmService
{
    private readonly RealmConfiguration _config;

    public RealmService()
    {
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "lifestyle.realm");
        _config = new RealmConfiguration(dbPath)
        {
            SchemaVersion = 2,
            MigrationCallback = (migration, oldSchemaVersion) =>
            {
                if (oldSchemaVersion < 2)
                {
                    foreach (var act in migration.NewRealm.All<Activite>())
                    {
                        act.DatePlanifiee = DateTimeOffset.Now;
                        act.FrequenceRaw = (int)FrequenceActivite.Quotidienne;
                    }
                }
            }
        };
    }

    public Realm GetRealm() => Realm.GetInstance(_config);
}