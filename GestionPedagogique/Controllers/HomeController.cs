using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    /// <summary>Nombre d'étudiants d'une filière (graphique de l'accueil).</summary>
    public class RepartitionFiliere
    {
        public string Nom { get; set; }
        public int Nombre { get; set; }
    }

    /// <summary>Nombre d'inscriptions d'un module (classement de l'accueil).</summary>
    public class ModuleDemande
    {
        public string Intitule { get; set; }
        public int Nombre { get; set; }
    }

    /// <summary>Nombre d'inscriptions d'une année universitaire (colonnes de l'accueil).</summary>
    public class InscriptionsAnnee
    {
        public string Annee { get; set; }
        public int Nombre { get; set; }
    }

    /// <summary>Ligne « module » du rapport imprimable.</summary>
    public class RapportModule
    {
        public string Intitule { get; set; }
        public string Enseignant { get; set; }
        public int Heures { get; set; }
        public int Inscrits { get; set; }
    }

    /// <summary>Ligne « enseignant » du rapport imprimable.</summary>
    public class RapportEnseignant
    {
        public string Nom { get; set; }
        public int Modules { get; set; }
        public int Heures { get; set; }
    }

    public class HomeController : BaseController
    {
        // GET: /            -> année en cours
        // GET: /?annee=2025-2026  ou  /?annee=toutes
        public ActionResult Index(string annee)
        {
            ViewBag.NbFilieres = db.Filieres.Count();
            ViewBag.NbEtudiants = db.Etudiants.Count();
            ViewBag.NbEnseignants = db.Enseignants.Count();
            ViewBag.NbModules = db.Modules.Count();
            ViewBag.NbInscriptions = db.Inscriptions.Count();
            string courante = AnneeCourante();
            ViewBag.AnneeCourante = courante;

            // Étudiants qui ne sont inscrits à aucun module cette année (alerte de l'accueil).
            ViewBag.SansInscription = db.Etudiants.Count(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == courante));

            // Année choisie : l'année en cours par défaut, « toutes » pour tout cumuler (null).
            List<string> annees = AnneesConnues();
            string choisie;
            if (annee == "toutes") choisie = null;
            else if (annee != null && annees.Contains(annee)) choisie = annee;
            else choisie = courante;
            ViewBag.Annees = annees;
            ViewBag.AnneeChoisie = choisie;

            // Répartition des étudiants par filière (barres de l'accueil).
            ViewBag.Repartition = db.Filieres
                .OrderBy(f => f.NomFiliere)
                .Select(f => new RepartitionFiliere { Nom = f.NomFiliere, Nombre = f.Etudiants.Count() })
                .ToList();

            // Colonnes : nombre d'inscriptions de chaque année (0 si aucune).
            Dictionary<string, int> parAnnee = db.Inscriptions
                .GroupBy(i => i.AnneeUniversitaire)
                .Select(g => new { Cle = g.Key, Nombre = g.Count() })
                .ToList().ToDictionary(x => x.Cle, x => x.Nombre);
            var colonnes = new List<InscriptionsAnnee>();
            foreach (string a in annees)
            {
                int n;
                colonnes.Add(new InscriptionsAnnee { Annee = a, Nombre = parAnnee.TryGetValue(a, out n) ? n : 0 });
            }
            ViewBag.InscParAnnee = colonnes;

            // Les six modules qui ont le plus d'inscriptions (pour l'année choisie, ou toutes).
            IQueryable<Inscription> source = db.Inscriptions;
            if (choisie != null)
            {
                source = source.Where(i => i.AnneeUniversitaire == choisie);
            }
            ViewBag.TopModules = source
                .GroupBy(i => i.Module.Intitule)
                .Select(g => new ModuleDemande { Intitule = g.Key, Nombre = g.Count() })
                .OrderByDescending(m => m.Nombre).ThenBy(m => m.Intitule)
                .Take(6)
                .ToList();

            // Les six dernières inscriptions enregistrées.
            ViewBag.Dernieres = db.Inscriptions
                .Include(i => i.Etudiant)
                .Include(i => i.Module)
                .OrderByDescending(i => i.IdInscription)
                .Take(6)
                .ToList();

            // Les six dernières opérations du journal (création, modification, suppression).
            ViewBag.Operations = Services.Journal.Lire(0).Take(6).ToList();

            return View();
        }

        // GET: /Home/Notifications  -> centre de notifications
        public ActionResult Notifications()
        {
            return View(Services.Notifications.Liste());
        }

        // GET: /Home/Journal?type=Étudiant&operation=Création&q=sara&page=2
        public ActionResult Journal(string type, string operation, string q, int? page, int? taille)
        {
            IEnumerable<Services.Journal.Entree> entrees = Services.Journal.Lire(0);
            if (!string.IsNullOrWhiteSpace(type)) entrees = entrees.Where(e => e.Type == type);
            if (!string.IsNullOrWhiteSpace(operation)) entrees = entrees.Where(e => e.Action == operation);
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                entrees = entrees.Where(e => e.Libelle.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0
                                          || e.Details.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
            }
            ViewBag.Type = type;
            ViewBag.Operation = operation;
            ViewBag.Q = q;
            ViewBag.Recherche = !string.IsNullOrWhiteSpace(type) || !string.IsNullOrWhiteSpace(operation) || !string.IsNullOrWhiteSpace(q);
            return View(Pagination.Paginer(entrees.AsQueryable(), page, taille, null, false));
        }

        // GET: /Home/Rapport?annee=2026-2027  -> rapport statistique imprimable (A4)
        public ActionResult Rapport(string annee)
        {
            List<string> annees = AnneesConnues();
            if (annee == null || !annees.Contains(annee)) annee = AnneeCourante();
            ViewBag.Annees = annees;
            ViewBag.Annee = annee;
            ViewBag.Capacite = CapaciteModule;

            ViewBag.NbEtudiants = db.Etudiants.Count();
            ViewBag.NbEnseignants = db.Enseignants.Count();
            ViewBag.NbModules = db.Modules.Count();
            ViewBag.NbInscriptions = db.Inscriptions.Count(i => i.AnneeUniversitaire == annee);
            ViewBag.SansInscription = db.Etudiants.Count(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == annee));

            // Par filière : étudiants, inscriptions de l'année, étudiants sans inscription.
            Dictionary<int, int> insc = db.Inscriptions.Where(i => i.AnneeUniversitaire == annee)
                .GroupBy(i => i.Etudiant.IdFiliere).Select(g => new { Cle = g.Key, N = g.Count() })
                .ToList().ToDictionary(x => x.Cle, x => x.N);
            Dictionary<int, int> sans = db.Etudiants.Where(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == annee))
                .GroupBy(e => e.IdFiliere).Select(g => new { Cle = g.Key, N = g.Count() })
                .ToList().ToDictionary(x => x.Cle, x => x.N);
            var filieres = db.Filieres.OrderBy(f => f.NomFiliere)
                .Select(f => new StatFiliere { IdFiliere = f.IdFiliere, Nom = f.NomFiliere, Etudiants = f.Etudiants.Count() }).ToList();
            foreach (StatFiliere s in filieres)
            {
                int n;
                s.Inscriptions = insc.TryGetValue(s.IdFiliere, out n) ? n : 0;
                s.SansInscription = sans.TryGetValue(s.IdFiliere, out n) ? n : 0;
            }
            ViewBag.Filieres = filieres;

            // Par module : inscrits de l'année, classés du plus demandé au moins demandé.
            ViewBag.Modules = db.Modules
                .Select(m => new RapportModule
                {
                    Intitule = m.Intitule,
                    Enseignant = m.Enseignant.Prenom + " " + m.Enseignant.Nom,
                    Heures = m.VolumeHoraire,
                    Inscrits = m.Inscriptions.Count(i => i.AnneeUniversitaire == annee)
                })
                .OrderByDescending(m => m.Inscrits).ThenBy(m => m.Intitule)
                .ToList();

            // Par enseignant : modules et charge horaire.
            ViewBag.Enseignants = db.Enseignants
                .Select(e => new RapportEnseignant
                {
                    Nom = e.Prenom + " " + e.Nom,
                    Modules = e.Modules.Count(),
                    Heures = e.Modules.Sum(m => (int?)m.VolumeHoraire) ?? 0
                })
                .OrderByDescending(e => e.Heures).ThenBy(e => e.Nom)
                .ToList();

            ViewBag.Alertes = Services.Notifications.Liste().Where(n => n.Niveau == "attention").ToList();
            return View();
        }

        // GET: /Home/Recherche?q=ben  -> recherche globale (étudiants, enseignants, modules, filières)
        // GET: /Home/Suggestions?q=sa  -> JSON pour la palette de commandes (Ctrl+K) : quelques fiches par catégorie
        public ActionResult Suggestions(string q)
        {
            var resultats = new List<object>();
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            if (q != null && q.Length >= 2)
            {
                foreach (Etudiant e in db.Etudiants.Where(x => x.Nom.Contains(q) || x.Prenom.Contains(q) || x.Email.Contains(q))
                    .OrderBy(x => x.Nom).ThenBy(x => x.Prenom).Take(5).ToList())
                {
                    resultats.Add(new { type = "Étudiant", libelle = e.NomComplet, detail = e.Email, url = Url.Action("Details", "Etudiants", new { id = e.IdEtudiant }) });
                }
                foreach (Enseignant e in db.Enseignants.Where(x => x.Nom.Contains(q) || x.Prenom.Contains(q) || x.Email.Contains(q))
                    .OrderBy(x => x.Nom).ThenBy(x => x.Prenom).Take(4).ToList())
                {
                    resultats.Add(new { type = "Enseignant", libelle = e.NomComplet, detail = e.Email, url = Url.Action("Details", "Enseignants", new { id = e.IdEnseignant }) });
                }
                foreach (Module m in db.Modules.Where(x => x.Intitule.Contains(q)).OrderBy(x => x.Intitule).Take(4).ToList())
                {
                    resultats.Add(new { type = "Module", libelle = m.Intitule, detail = m.VolumeHoraire + " h", url = Url.Action("Details", "Modules", new { id = m.IdModule }) });
                }
                foreach (Filiere f in db.Filieres.Where(x => x.NomFiliere.Contains(q)).OrderBy(x => x.NomFiliere).Take(3).ToList())
                {
                    resultats.Add(new { type = "Filière", libelle = f.NomFiliere, detail = "", url = Url.Action("Details", "Filieres", new { id = f.IdFiliere }) });
                }
            }
            return Json(resultats, JsonRequestBehavior.AllowGet);
        }

        public ActionResult Recherche(string q)
        {
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            ViewBag.Q = q;
            if (q == null)
            {
                return View();
            }

            const int Max = 8; // lignes affichées par catégorie (le lien « voir tout » donne le reste)

            IQueryable<Etudiant> etudiants = db.Etudiants.Where(e => e.Nom.Contains(q) || e.Prenom.Contains(q) || e.Email.Contains(q));
            IQueryable<Enseignant> enseignants = db.Enseignants.Where(e => e.Nom.Contains(q) || e.Prenom.Contains(q) || e.Email.Contains(q));
            IQueryable<Module> modules = db.Modules.Where(m => m.Intitule.Contains(q));
            IQueryable<Filiere> filieres = db.Filieres.Where(f => f.NomFiliere.Contains(q));

            ViewBag.NbEtudiants = etudiants.Count();
            ViewBag.NbEnseignants = enseignants.Count();
            ViewBag.NbModules = modules.Count();
            ViewBag.NbFilieres = filieres.Count();

            ViewBag.Etudiants = etudiants.Include(e => e.Filiere).OrderBy(e => e.Nom).ThenBy(e => e.Prenom).Take(Max).ToList();
            ViewBag.Enseignants = enseignants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).Take(Max).ToList();
            ViewBag.Modules = modules.Include(m => m.Enseignant).OrderBy(m => m.Intitule).Take(Max).ToList();
            ViewBag.Filieres = filieres.OrderBy(f => f.NomFiliere).Take(Max).ToList();
            return View();
        }
    }
}
