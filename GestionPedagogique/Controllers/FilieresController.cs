using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    /// <summary>Une ligne de la page « Statistiques par filière ».</summary>
    public class StatFiliere
    {
        public int IdFiliere { get; set; }
        public string Nom { get; set; }
        public int Etudiants { get; set; }
        public int Inscriptions { get; set; }
        public int SansInscription { get; set; }

        /// <summary>Nombre moyen de modules suivis par étudiant (année en cours).</summary>
        public double Moyenne
        {
            get { return Etudiants == 0 ? 0 : (double)Inscriptions / Etudiants; }
        }
    }

    public class FilieresController : BaseController
    {
        // GET: /Filieres
        public ActionResult Index()
        {
            // Include charge les étudiants en même temps : un seul aller-retour vers SQL Server.
            var filieres = db.Filieres.Include(f => f.Etudiants).OrderBy(f => f.NomFiliere).ToList();
            return View(filieres);
        }

        // GET: /Filieres/Statistiques?annee=2025-2026  -> chiffres clés de chaque filière (année en cours par défaut)
        public ActionResult Statistiques(string annee)
        {
            List<string> annees = AnneesConnues();
            if (annee == null || !annees.Contains(annee)) annee = AnneeCourante();
            ViewBag.Annees = annees;

            // Trois requêtes de comptage, puis on assemble les résultats en mémoire.
            Dictionary<int, int> inscriptions = db.Inscriptions
                .Where(i => i.AnneeUniversitaire == annee)
                .GroupBy(i => i.Etudiant.IdFiliere)
                .Select(g => new { Cle = g.Key, Nombre = g.Count() })
                .ToList().ToDictionary(x => x.Cle, x => x.Nombre);

            Dictionary<int, int> sansInscription = db.Etudiants
                .Where(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == annee))
                .GroupBy(e => e.IdFiliere)
                .Select(g => new { Cle = g.Key, Nombre = g.Count() })
                .ToList().ToDictionary(x => x.Cle, x => x.Nombre);

            List<StatFiliere> stats = db.Filieres
                .OrderBy(f => f.NomFiliere)
                .Select(f => new StatFiliere { IdFiliere = f.IdFiliere, Nom = f.NomFiliere, Etudiants = f.Etudiants.Count() })
                .ToList();

            foreach (StatFiliere s in stats)
            {
                int n;
                s.Inscriptions = inscriptions.TryGetValue(s.IdFiliere, out n) ? n : 0;
                s.SansInscription = sansInscription.TryGetValue(s.IdFiliere, out n) ? n : 0;
            }

            ViewBag.Annee = annee;
            return View(stats);
        }

        // GET: /Filieres/Details/5  -> la filière et ses étudiants
        public ActionResult Details(int? id)
        {
            if (id == null) return Introuvable("filière");
            Filiere filiere = db.Filieres
                .Include(f => f.Etudiants)
                .SingleOrDefault(f => f.IdFiliere == id);
            if (filiere == null) return Introuvable("filière");
            filiere.Etudiants = filiere.Etudiants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToList();
            return View(filiere);
        }

        // GET: /Filieres/Create
        public ActionResult Create()
        {
            return View(new Filiere());
        }

        // POST: /Filieres/Create
        // [Bind(Include=...)] limite les champs acceptés (protection contre le sur-envoi de données).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "NomFiliere")] Filiere filiere, bool? creerQuandMeme)
        {
            if (ModelState.IsValid)
            {
                filiere.NomFiliere = filiere.NomFiliere.Trim();
                if (NomDejaPris(filiere))
                {
                    ModelState.AddModelError("NomFiliere", "Une filière porte déjà ce nom.");
                }
                else if (creerQuandMeme != true && SignalerDoublons(filiere))
                {
                    // Une filière au nom très proche existe déjà : avertissement affiché, confirmation attendue.
                }
                else
                {
                    db.Filieres.Add(filiere);
                    if (Enregistrer("La filière n'a pas pu être enregistrée. Vérifiez les informations saisies."))
                    {
                        Succes("La filière « " + filiere.NomFiliere + " » a été ajoutée.");
                        return RedirectToAction("Index");
                    }
                }
            }
            return View(filiere);
        }

        // GET: /Filieres/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return Introuvable("filière");
            Filiere filiere = db.Filieres.Find(id);
            if (filiere == null) return Introuvable("filière");
            return View(filiere);
        }

        // POST: /Filieres/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdFiliere,NomFiliere")] Filiere filiere)
        {
            if (ModelState.IsValid)
            {
                filiere.NomFiliere = filiere.NomFiliere.Trim();
                if (NomDejaPris(filiere))
                {
                    ModelState.AddModelError("NomFiliere", "Une autre filière porte déjà ce nom.");
                }
                else
                {
                    db.Entry(filiere).State = EntityState.Modified;
                    if (Enregistrer("La filière n'a pas pu être modifiée. Vérifiez les informations saisies."))
                    {
                        Succes("La filière « " + filiere.NomFiliere + " » a été modifiée.");
                        return RedirectToAction("Index");
                    }
                }
            }
            return View(filiere);
        }

        // GET: /Filieres/Delete/5  -> page de confirmation
        public ActionResult Delete(int? id)
        {
            if (id == null) return Introuvable("filière");
            Filiere filiere = db.Filieres.Include(f => f.Etudiants).SingleOrDefault(f => f.IdFiliere == id);
            if (filiere == null) return Introuvable("filière");
            return View(filiere);
        }

        // POST: /Filieres/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Filiere filiere = db.Filieres.Include(f => f.Etudiants).SingleOrDefault(f => f.IdFiliere == id);
            if (filiere == null) return Introuvable("filière");

            // Règle de gestion : on ne supprime pas une filière utilisée par des étudiants.
            if (filiere.Etudiants.Any())
            {
                Erreur("Impossible de supprimer « " + filiere.NomFiliere + " » : "
                    + filiere.Etudiants.Count + " étudiant(s) y sont rattachés. Changez leur filière d'abord.");
                return RedirectToAction("Index");
            }

            db.Filieres.Remove(filiere);
            if (Enregistrer("La suppression a été refusée par la base de données."))
            {
                Succes("La filière « " + filiere.NomFiliere + " » a été supprimée.");
                return RedirectToAction("Index");
            }
            return View(filiere);
        }

        private bool NomDejaPris(Filiere filiere)
        {
            return db.Filieres.Any(f => f.NomFiliere == filiere.NomFiliere && f.IdFiliere != filiere.IdFiliere);
        }

        // Cherche les filières au nom très proche (accents, majuscules, petite faute) ; si oui, prépare l'avertissement.
        private bool SignalerDoublons(Filiere f)
        {
            var similaires = Doublons.FilieresSimilaires(f.NomFiliere, db.Filieres.ToList());
            if (similaires.Count == 0) return false;
            ViewBag.Doublons = similaires;
            return true;
        }
    }
}
