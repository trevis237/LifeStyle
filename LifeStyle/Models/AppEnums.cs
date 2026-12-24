using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Models
{
    public enum CategoriePoste
    {
        VitalAlimentation,
        Loyer,
        Transport,
        Dettes,
        Epargne,
        Investissement,
        Projet,
        Loisir
    }

    public enum FrequenceActivite
    {
        UneFois,
        Quotidienne,
        Hebdomadaire
    }

    public enum HorizonObjectif
    {
        CourtTerme,
        LongTerme
    }

    public enum StatutProjet
    {
        EnCours,
        Reussi,
        ReussiAvecDepassement,
        Echoue
    }

    public enum TypeActivite
    {
        Trading,
        Sport,
        Travail,
        Revision
    }
}
