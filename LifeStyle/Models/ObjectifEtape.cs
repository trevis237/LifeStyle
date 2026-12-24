using MongoDB.Bson;
using Realms;
using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Models
{
    public partial class ObjectifEtape : IRealmObject
    {
        [PrimaryKey]
        public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

        public string Titre { get; set; } = string.Empty;

        public int HorizonRaw { get; set; }

        [Ignored]
        public HorizonObjectif Horizon
        {
            get => (HorizonObjectif)HorizonRaw;
            set => HorizonRaw = (int)value;
        }

        public int PoidsPourcentage { get; set; }
        public bool EstAccompli { get; set; }
        public DateTimeOffset DateLimite { get; set; }
    }

    public partial class Projet : IRealmObject
    {
        [PrimaryKey]
        public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

        public string Titre { get; set; } = string.Empty;
        public decimal BudgetAlloue { get; set; }
        public decimal MontantDepense { get; set; }

        public DateTimeOffset DateDebut { get; set; }
        public DateTimeOffset DateFinCible { get; set; }
        public bool EstCloture { get; set; }

        // Relation 1-à-plusieurs native avec Realm
        public IList<ObjectifEtape> Etapes { get; } = null!;
    }
}
