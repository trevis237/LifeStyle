using LifeStyle.Models;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace LifeStyle.Services
{
    public class RelanceNotificationService
    {
        public async Task VerifierPermissionAsync()
        {
            if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
            {
                await LocalNotificationCenter.Current.RequestNotificationPermission();
            }
        }

        public async Task PlanifierRelanceRevenuAsync(Revenu revenu)
        {
            if (revenu.EstDeclare) return;

            await VerifierPermissionAsync();

            // Alerte programmée à 18h00 à la date prévue
            var dateRappel = revenu.DatePrevue.LocalDateTime.Date.AddHours(18);
            if (dateRappel <= DateTime.Now)
                dateRappel = DateTime.Now.AddMinutes(1);

            var request = new NotificationRequest
            {
                NotificationId = revenu.NotificationId,
                Title = "Déclaration de revenu en attente",
                Description = $"Vous n'avez pas encore déclaré '{revenu.Source}' (prévu le {revenu.DatePrevue:dd/MM/yyyy}).",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = dateRappel,
                    NotifyRepeatInterval = TimeSpan.FromDays(1) // Relance quotidienne tant que non déclaré
                }
            };

            await LocalNotificationCenter.Current.Show(request);
        }

        public async Task PlanifierRappelActiviteAsync(Activite activite)
        {
            await VerifierPermissionAsync();

            var dateHeureActivite = activite.DatePlanifiee.LocalDateTime.Date.Add(activite.HeurePlanifiee);
            var dateRappel = dateHeureActivite.AddMinutes(-15);

            if (activite.Frequence == FrequenceActivite.UneFois)
            {
                if (dateHeureActivite <= DateTime.Now) return;
                if (dateRappel <= DateTime.Now)
                    dateRappel = DateTime.Now.AddSeconds(10);
            }
            else if (activite.Frequence == FrequenceActivite.Quotidienne)
            {
                while (dateRappel <= DateTime.Now)
                    dateRappel = dateRappel.AddDays(1);
            }
            else if (activite.Frequence == FrequenceActivite.Hebdomadaire)
            {
                while (dateRappel <= DateTime.Now)
                    dateRappel = dateRappel.AddDays(7);
            }

            var repeatType = activite.Frequence switch
            {
                FrequenceActivite.Quotidienne => NotificationRepeat.Daily,
                FrequenceActivite.Hebdomadaire => NotificationRepeat.Weekly,
                _ => NotificationRepeat.No
            };

            var request = new NotificationRequest
            {
                NotificationId = activite.NotificationId,
                Title = $"Rappel {activite.Type}",
                Description = $"{activite.Titre} prévu à {activite.HeurePlanifiee:hh\\:mm} ({activite.DureeMinutes} min).",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = dateRappel,
                    RepeatType = repeatType
                }
            };

            await LocalNotificationCenter.Current.Show(request);
        }

        public void AnnulerRelance(int notificationId)
        {
            LocalNotificationCenter.Current.Cancel(notificationId);
        }
    }
}
