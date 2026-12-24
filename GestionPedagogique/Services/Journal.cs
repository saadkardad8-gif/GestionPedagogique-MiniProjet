using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Hosting;

namespace GestionPedagogique.Services
{
    /// <summary>
    /// Journal de l'application, écrit dans des fichiers texte du dossier App_Data : la base de données de l'énoncé
    /// n'est pas modifiée. Écrire dans le journal ne doit jamais faire échouer une opération : toute erreur est ignorée.
    /// </summary>
    public static class Journal
    {
        private static readonly object Verrou = new object();

        public const string FichierOperations = "journal.log";

        /// <summary>Une ligne du journal des opérations (création, modification ou suppression d'une fiche).</summary>
        public class Entree
        {
            public DateTime Date { get; set; }
            public string Action { get; set; }
            public string Type { get; set; }
            public int Id { get; set; }
            public string Libelle { get; set; }
            public string Details { get; set; }
            /// <summary>Étudiant concerné (0 si l'opération ne concerne pas un étudiant) : sert à l'historique de sa fiche.</summary>
            public int IdEtudiant { get; set; }
        }

        /// <summary>Ajoute une opération au journal : date, action, type, identifiant, libellé, détails, étudiant concerné.</summary>
        public static void Operation(string action, string type, int id, string libelle, string details, int idEtudiant)
        {
            Ajouter(FichierOperations, string.Join("\t", new[]
            {
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                Nettoyer(action), Nettoyer(type), id.ToString(CultureInfo.InvariantCulture),
                Nettoyer(libelle), Nettoyer(details), idEtudiant.ToString(CultureInfo.InvariantCulture)
            }));
        }

        /// <summary>Lit le journal des opérations, de la plus récente à la plus ancienne. idEtudiant = 0 pour tout lire.</summary>
        public static List<Entree> Lire(int idEtudiant)
        {
            var resultat = new List<Entree>();
            try
            {
                string dossier = HostingEnvironment.MapPath("~/App_Data");
                if (dossier == null) return resultat;
                string chemin = Path.Combine(dossier, FichierOperations);
                if (!File.Exists(chemin)) return resultat;

                string[] lignes;
                lock (Verrou)
                {
                    lignes = File.ReadAllLines(chemin, Encoding.UTF8);
                }
                for (int i = lignes.Length - 1; i >= 0; i--)
                {
                    string[] c = lignes[i].Split('\t');
                    if (c.Length < 7) continue;
                    DateTime date;
                    int id, ide;
                    if (!DateTime.TryParseExact(c[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) continue;
                    int.TryParse(c[3], out id);
                    int.TryParse(c[6], out ide);
                    if (idEtudiant != 0 && ide != idEtudiant) continue;
                    resultat.Add(new Entree { Date = date, Action = c[1], Type = c[2], Id = id, Libelle = c[4], Details = c[5], IdEtudiant = ide });
                }
            }
            catch
            {
                // un journal illisible ne doit pas empêcher d'afficher la page
            }
            return resultat;
        }

        /// <summary>Ajoute une ligne à la fin d'un fichier de App_Data (créé au besoin).</summary>
        public static void Ajouter(string fichier, string ligne)
        {
            try
            {
                string dossier = HostingEnvironment.MapPath("~/App_Data");
                if (dossier == null) return;
                lock (Verrou)
                {
                    if (!Directory.Exists(dossier)) Directory.CreateDirectory(dossier);
                    File.AppendAllText(Path.Combine(dossier, fichier), ligne + Environment.NewLine, new UTF8Encoding(false));
                }
            }
            catch
            {
                // volontairement ignoré
            }
        }

        /// <summary>Une valeur sur une seule ligne, sans tabulation (le journal est un fichier à colonnes séparées par des tabulations).</summary>
        public static string Nettoyer(string valeur)
        {
            return valeur == null ? "" : valeur.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>Enregistre une erreur technique (type, message, trace) dans erreurs.log.</summary>
        public static void Erreur(string contexte, Exception ex)
        {
            if (ex == null) return;
            Ajouter("erreurs.log",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + Nettoyer(contexte) + "\t" +
                Nettoyer(ex.GetType().FullName) + "\t" + Nettoyer(ex.Message) + "\t" + Nettoyer(ex.StackTrace));
        }
    }
}
