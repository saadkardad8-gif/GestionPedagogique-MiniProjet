using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Caching;
using GestionPedagogique.Controllers;
using GestionPedagogique.Models;

namespace GestionPedagogique.Services
{
    /// <summary>Une alerte du centre de notifications.</summary>
    public class Notification
    {
        /// <summary>« attention » (à traiter) ou « info » (pour information).</summary>
        public string Niveau { get; set; }
        public string Titre { get; set; }
        public string Detail { get; set; }
        public string Url { get; set; }
        public string LibelleLien { get; set; }
    }

    /// <summary>
    /// Calcule les notifications à partir des données (rien n'est stocké en base) : étudiants sans inscription,
    /// modules vides ou presque complets, enseignants très chargés, doublons probables, échéance de fin d'année.
    /// Le résultat est gardé 30 secondes en mémoire, et effacé dès qu'une fiche est enregistrée.
    /// </summary>
    public static class Notifications
    {
        /// <summary>Charge horaire à partir de laquelle un enseignant est signalé (valeur indicative, fixe).</summary>
        public const int SeuilChargeHeures = 60;
        /// <summary>Remplissage (en %) à partir duquel un module est dit « presque complet ».</summary>
        public const int SeuilPresquePleinPourcent = 90;

        private const string CleCache = "gp.notifications";

        public static List<Notification> Liste()
        {
            Cache cache = HttpRuntime.Cache;
            List<Notification> liste = cache[CleCache] as List<Notification>;
            if (liste != null) return liste;
            try
            {
                using (var db = new DepartementContext())
                {
                    liste = Calculer(db);
                }
            }
            catch
            {
                // base inaccessible : la barre du haut ne doit pas empêcher d'afficher la page
                return new List<Notification>();
            }
            cache.Insert(CleCache, liste, null, DateTime.Now.AddSeconds(30), Cache.NoSlidingExpiration);
            return liste;
        }

        /// <summary>Nombre d'alertes à traiter (pastille de la cloche).</summary>
        public static int Nombre()
        {
            return Liste().Count(n => n.Niveau == "attention");
        }

        public static void Invalider()
        {
            HttpRuntime.Cache.Remove(CleCache);
        }

        // « A, B, C et 2 autres » : au plus trois noms, puis le nombre restant.
        private static string Enumerer(List<string> noms)
        {
            noms = noms.OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (noms.Count <= 3) return string.Join(", ", noms);
            int reste = noms.Count - 3;
            return string.Join(", ", noms.Take(3)) + " et " + reste + (reste > 1 ? " autres" : " autre");
        }

        private static string Pluriel(int n, string singulier, string pluriel)
        {
            return n + " " + (n > 1 ? pluriel : singulier);
        }

        public static List<Notification> Calculer(DepartementContext db)
        {
            var liste = new List<Notification>();
            string annee = BaseController.AnneeCourante();
            int capacite = BaseController.CapaciteModule;

            // 1. Étudiants sans inscription cette année.
            int sans = db.Etudiants.Count(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == annee));
            if (sans > 0)
            {
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = Pluriel(sans, "étudiant n'est inscrit", "étudiants ne sont inscrits") + " à aucun module en " + annee,
                    Detail = "Ils ne suivent aucun cours cette année : à inscrire ou à vérifier.",
                    Url = "/Etudiants?sansInscription=true",
                    LibelleLien = "Voir la liste"
                });
            }

            // 2. Remplissage des modules.
            var modules = db.Modules
                .Select(m => new { m.Intitule, Nombre = m.Inscriptions.Count(i => i.AnneeUniversitaire == annee) })
                .ToList();
            List<string> vides = modules.Where(m => m.Nombre == 0).Select(m => m.Intitule).ToList();
            List<string> complets = modules.Where(m => m.Nombre >= capacite).Select(m => m.Intitule).ToList();
            List<string> presque = modules.Where(m => m.Nombre < capacite && m.Nombre * 100 >= capacite * SeuilPresquePleinPourcent)
                .Select(m => m.Intitule).ToList();
            if (complets.Count > 0)
            {
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = Pluriel(complets.Count, "module est complet", "modules sont complets") + " (" + capacite + " places)",
                    Detail = Enumerer(complets) + ". Les inscriptions restent possibles, mais le groupe est plein.",
                    Url = "/Modules?tri=places&ordre=desc",
                    LibelleLien = "Voir les modules"
                });
            }
            if (presque.Count > 0)
            {
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = Pluriel(presque.Count, "module est presque complet", "modules sont presque complets") + " (au moins " + SeuilPresquePleinPourcent + " %)",
                    Detail = Enumerer(presque) + ".",
                    Url = "/Modules?tri=places&ordre=desc",
                    LibelleLien = "Voir les modules"
                });
            }
            if (vides.Count > 0)
            {
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = Pluriel(vides.Count, "module n'a aucune inscription", "modules n'ont aucune inscription") + " en " + annee,
                    Detail = Enumerer(vides) + ".",
                    Url = "/Modules?tri=places",
                    LibelleLien = "Voir les modules"
                });
            }

            // 3. Enseignants très chargés.
            var charges = db.Enseignants
                .Select(e => new { e.Prenom, e.Nom, Heures = e.Modules.Sum(m => (int?)m.VolumeHoraire) ?? 0 })
                .ToList();
            List<string> lourds = charges.Where(c => c.Heures > SeuilChargeHeures)
                .Select(c => c.Prenom + " " + c.Nom + " (" + c.Heures + " h)").ToList();
            if (lourds.Count > 0)
            {
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = Pluriel(lourds.Count, "enseignant dépasse", "enseignants dépassent") + " " + SeuilChargeHeures + " h de charge",
                    Detail = Enumerer(lourds) + ".",
                    Url = "/Enseignants?tri=charge&ordre=desc",
                    LibelleLien = "Voir les charges"
                });
            }

            // 4. Doublons probables (même nom écrit autrement).
            List<Etudiant> etudiants = db.Etudiants.ToList();
            var groupes = etudiants
                .GroupBy(e => string.Join("|", new[] { Doublons.Normaliser(e.Nom), Doublons.Normaliser(e.Prenom) }.OrderBy(s => s)))
                .Where(g => g.Count() > 1).ToList();
            List<Filiere> filieres = db.Filieres.ToList();
            var paires = new List<string>();
            for (int i = 0; i < filieres.Count; i++)
            {
                for (int j = i + 1; j < filieres.Count; j++)
                {
                    if (Doublons.NomsSimilaires(filieres[i].NomFiliere, filieres[j].NomFiliere))
                    {
                        paires.Add("« " + filieres[i].NomFiliere + " » et « " + filieres[j].NomFiliere + " »");
                    }
                }
            }
            if (groupes.Count > 0 || paires.Count > 0)
            {
                var morceaux = new List<string>();
                if (groupes.Count > 0) morceaux.Add(Pluriel(groupes.Count, "étudiant en double", "étudiants en double") + " : " + Enumerer(groupes.Select(g => g.First().NomComplet).ToList()));
                if (paires.Count > 0) morceaux.Add(Pluriel(paires.Count, "filière au nom très proche", "filières aux noms très proches") + " : " + Enumerer(paires));
                liste.Add(new Notification
                {
                    Niveau = "attention",
                    Titre = "Doublons probables dans les données",
                    Detail = string.Join(". ", morceaux) + ".",
                    Url = paires.Count > 0 && groupes.Count == 0 ? "/Filieres" : "/Etudiants",
                    LibelleLien = "Vérifier"
                });
            }

            // 5. Échéance : fin de l'année universitaire (31 août).
            int finAnnee = int.Parse(annee.Substring(5, 4));
            DateTime cloture = new DateTime(finAnnee, 8, 31);
            int jours = (int)(cloture - DateTime.Today).TotalDays;
            liste.Add(new Notification
            {
                Niveau = jours <= 30 ? "attention" : "info",
                Titre = "Clôture de l'année " + annee + " : " + (jours > 0 ? "dans " + Pluriel(jours, "jour", "jours") : "aujourd'hui"),
                Detail = "L'année universitaire se termine le 31 août " + finAnnee + ". Pensez à préparer les inscriptions de l'année suivante.",
                Url = "/Home/Rapport",
                LibelleLien = "Ouvrir le rapport"
            });

            return liste;
        }
    }
}
