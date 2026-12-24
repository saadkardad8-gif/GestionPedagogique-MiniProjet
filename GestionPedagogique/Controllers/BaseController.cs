using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data.Entity.Infrastructure;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    /// <summary>
    /// Classe mère de tous les contrôleurs : elle porte le DbContext (un par requête HTTP)
    /// et quelques outils partagés (messages, enregistrement sécurisé, année universitaire).
    /// </summary>
    public abstract class BaseController : Controller
    {
        /// <summary>
        /// Nombre de places par module et par année universitaire. Valeur indicative, fixe pour tous les modules :
        /// elle n'est pas enregistrée en base (les tables de l'énoncé restent inchangées) et ne bloque aucune inscription.
        /// </summary>
        public const int CapaciteModule = 20;

        protected readonly DepartementContext db = new DepartementContext();

        /// <summary>
        /// Renvoie un fichier CSV (séparateur « ; », UTF-8 avec BOM) que Excel ouvre directement,
        /// accents compris. La première ligne contient les titres des colonnes.
        /// </summary>
        protected ActionResult FichierCsv(string nomFichier, IEnumerable<string[]> lignes)
        {
            var sb = new StringBuilder();
            foreach (string[] ligne in lignes)
            {
                for (int i = 0; i < ligne.Length; i++)
                {
                    if (i > 0) sb.Append(';');
                    sb.Append(ProtegerCsv(ligne[i]));
                }
                sb.Append("\r\n");
            }
            byte[] contenu = new UTF8Encoding(true).GetPreamble();
            byte[] texte = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] tout = new byte[contenu.Length + texte.Length];
            contenu.CopyTo(tout, 0);
            texte.CopyTo(tout, contenu.Length);
            return File(tout, "text/csv", nomFichier);
        }

        /// <summary>Renvoie un classeur Excel (.xlsx) : première ligne = titres, en gras, figée et filtrable.</summary>
        protected ActionResult FichierExcel(string nomFichier, string nomFeuille, IEnumerable<string[]> lignes)
        {
            return File(ExcelWriter.Creer(nomFeuille, lignes.ToList()), ExcelWriter.TypeMime, nomFichier);
        }

        // Entoure de guillemets les valeurs qui contiennent ; " ou un saut de ligne.
        // Les valeurs qui commencent par = + - @ reçoivent une apostrophe : Excel ne les prendra pas pour une formule.
        private static string ProtegerCsv(string valeur)
        {
            if (valeur == null) return "";
            if (valeur.Length > 0 && "=+-@".IndexOf(valeur[0]) >= 0) valeur = "'" + valeur;
            if (valeur.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0)
                valeur = "\"" + valeur.Replace("\"", "\"\"") + "\"";
            return valeur;
        }

        /// <summary>Années universitaires qui ont des inscriptions, plus l'année en cours, triées de la plus ancienne à la plus récente.</summary>
        protected List<string> AnneesConnues()
        {
            List<string> annees = db.Inscriptions.Select(i => i.AnneeUniversitaire).Distinct().ToList();
            string courante = AnneeCourante();
            if (!annees.Contains(courante)) annees.Add(courante);
            annees.Sort(StringComparer.Ordinal);
            return annees;
        }

        /// <summary>Message vert affiché en haut de la page suivante (après une redirection).</summary>
        protected void Succes(string message)
        {
            TempData["Succes"] = message;
        }

        /// <summary>Message rouge affiché en haut de la page suivante (après une redirection).</summary>
        protected void Erreur(string message)
        {
            TempData["Erreur"] = message;
        }

        /// <summary>
        /// Enregistre les changements. Si la base refuse (contrainte UNIQUE, clé étrangère...),
        /// on affiche un message compréhensible au lieu d'une page d'erreur technique.
        /// </summary>
        protected bool Enregistrer(string messageSiRefus)
        {
            try
            {
                db.SaveChanges();
                return true;
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", messageSiRefus);
                return false;
            }
        }

        /// <summary>Page « fiche introuvable » avec le code HTTP 404.</summary>
        protected ActionResult Introuvable(string objet)
        {
            Response.StatusCode = 404;
            ViewBag.Objet = objet;
            return View("~/Views/Shared/Introuvable.cshtml");
        }

        /// <summary>Année universitaire en cours : de septembre à août (ex. 2026-2027).</summary>
        public static string AnneeCourante()
        {
            DateTime today = DateTime.Today;
            int debut = today.Month >= 9 ? today.Year : today.Year - 1;
            return debut + "-" + (debut + 1);
        }

        /// <summary>Vérifie le format AAAA-AAAA et que la seconde année suit la première.</summary>
        protected static bool AnneeCoherente(string annee)
        {
            if (string.IsNullOrEmpty(annee)) return false;
            string[] parties = annee.Split('-');
            int debut, fin;
            return parties.Length == 2
                && int.TryParse(parties[0], out debut)
                && int.TryParse(parties[1], out fin)
                && fin == debut + 1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
