using MongoDB.Bson;
using Realms;
using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Models
{
    public partial class Revenu : IRealmObject
    {
        [PrimaryKey]
        public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

        // Sert d'identifiant unique pour annuler la notification une fois déclaré
        public int NotificationId { get; set; }

        public string Source { get; set; } = string.Empty;
        public decimal Montant { get; set; }

        public DateTimeOffset DatePrevue { get; set; }
        public DateTimeOffset? DateDeclaration { get; set; }

        [Ignored]
        public bool EstDeclare => DateDeclaration.HasValue;

    }
}
