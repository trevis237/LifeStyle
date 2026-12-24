using MongoDB.Bson;
using Realms;
using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Models
{
    public partial class PosteBudgetaire : IRealmObject
    {
        [PrimaryKey]
        public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

        public string Nom { get; set; } = string.Empty;

        public int CategorieRaw { get; set; }

        [Ignored]
        public CategoriePoste Categorie
        {
            get => (CategoriePoste)CategorieRaw;
            set => CategorieRaw = (int)value;
        }

        public decimal MontantMensuelCible { get; set; }

        // True pour Loyer, Dettes, Transport, Alimentation
        public bool EstObligatoire { get; set; }

        // Renseigné uniquement si Categorie == Dettes (suivi du reste à rembourser)
        public decimal? DetteTotaleRestante { get; set; }
    }
}
