using System.Security.Cryptography;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LifeStyle.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private const string KeyUser = "AuthUserName";
    private const string KeyPassHash = "AuthPassHash";

    [ObservableProperty] private string nomUtilisateur = string.Empty;
    [ObservableProperty] private string motDePasse = string.Empty;
    [ObservableProperty] private bool estPremiereInscription;
    [ObservableProperty] private string titreBouton = "Se connecter";
    [ObservableProperty] private string sousTitre = "Connectez-vous pour accéder à vos finances";
    [ObservableProperty] private string messageErreur = string.Empty;

    public LoginViewModel()
    {
        bool compteExiste = Preferences.Default.ContainsKey(KeyPassHash);
        EstPremiereInscription = !compteExiste;

        if (EstPremiereInscription)
        {
            TitreBouton = "Créer mon accès";
            SousTitre = "Première utilisation : créez votre profil local sécurisé";
        }
        else
        {
            NomUtilisateur = Preferences.Default.Get(KeyUser, string.Empty);
        }
    }

    [RelayCommand]
    private void Valider()
    {
        MessageErreur = string.Empty;

        if (string.IsNullOrWhiteSpace(NomUtilisateur) || string.IsNullOrWhiteSpace(MotDePasse))
        {
            MessageErreur = "Veuillez remplir votre nom et votre code/mot de passe.";
            return;
        }

        string hashSaisi = Hasher(MotDePasse.Trim());

        if (EstPremiereInscription)
        {
            if (MotDePasse.Trim().Length < 4)
            {
                MessageErreur = "Le code / mot de passe doit contenir au moins 4 caractères.";
                return;
            }

            Preferences.Default.Set(KeyUser, NomUtilisateur.Trim());
            Preferences.Default.Set(KeyPassHash, hashSaisi);
            OuvrirApplication();
            return;
        }

        string userSauve = Preferences.Default.Get(KeyUser, string.Empty);
        string hashSauve = Preferences.Default.Get(KeyPassHash, string.Empty);

        if (!string.Equals(NomUtilisateur.Trim(), userSauve, StringComparison.OrdinalIgnoreCase) ||
            hashSaisi != hashSauve)
        {
            MessageErreur = "Identifiant ou mot de passe incorrect.";
            return;
        }

        OuvrirApplication();
    }

    private static void OuvrirApplication()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AppShell();
        }
    }

    private static string Hasher(string texte)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(texte));
        return Convert.ToHexString(bytes);
    }
}