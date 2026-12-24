using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Services
{
    public class ThemeService
    {
        private const string ThemeKey = "AppThemeChoice"; // "Auto", "Clair", "Sombre"

        public string ThemeActuel => Preferences.Default.Get(ThemeKey, "Auto");

        public void AppliquerThemeSauvegarde() => AppliquerTheme(ThemeActuel);

        public void AppliquerTheme(string choix)
        {
            Preferences.Default.Set(ThemeKey, choix);
            if (Application.Current == null) return;

            Application.Current.UserAppTheme = choix switch
            {
                "Clair" => AppTheme.Light,
                "Sombre" => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        }
    }
}
