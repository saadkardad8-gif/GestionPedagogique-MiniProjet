using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    /// <summary>Un module suivi par beaucoup de camarades de filière (suggestion de la fiche étudiant).</summary>
    public class ModuleConseille
    {
        public int IdModule { get; set; }
        public string Intitule { get; set; }
        public int Nombre { get; set; }
        public int Total { get; set; }
    }

    public class EtudiantsController : BaseController
    {
        // GET: /Etudiants?q=ali&idFiliere=2
        // Recherche par nom ou prénom + filtre par filière (les deux se combinent).
        public ActionResult Index(string q, int? idFiliere, bool? sansInscription, string tri, string ordre, int? page, int? taille)
        {
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

            ViewBag.Q = q;
            ViewBag.Filieres = new SelectList(db.Filieres.OrderBy(f => f.NomFiliere), "IdFiliere", "NomFiliere", idFiliere);
            ViewBag.Sans = sansInscription == true;
            ViewBag.Annee = AnneeCourante();
            ViewBag.Recherche = q != null || idFiliere.HasValue || sansInscription == true;

            bool desc = ordre == "desc";
            IQueryable<Etudiant> filtres = Rechercher(q, idFiliere, sansInscription == true);
            IOrderedQueryable<Etudiant> triee;
            switch (tri)
            {
                case "filiere":
                    triee = Tri.Par(filtres, e => e.Filiere.NomFiliere, desc);
                    triee = Tri.Puis(triee, e => e.Nom, false);
                    break;
                case "email":
                    triee = Tri.Par(filtres, e => e.Email, desc);
                    break;
                default:
                    tri = "nom";
                    triee = Tri.Par(filtres, e => e.Nom, desc);
                    triee = Tri.Puis(triee, e => e.Prenom, desc);
                    break;
            }
            return View(Pagination.Paginer(triee, page, taille, tri, desc));
        }

        // GET: /Etudiants/Export?q=ali&idFiliere=2  -> fichier CSV de la liste (mêmes filtres que l'écran)
        public ActionResult Export(string q, int? idFiliere, bool? sansInscription, string format)
        {
            q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            var lignes = new List<string[]> { new[] { "Nom", "Prénom", "E-mail", "Filière" } };
            foreach (Etudiant e in Rechercher(q, idFiliere, sansInscription == true).OrderBy(x => x.Nom).ThenBy(x => x.Prenom))
            {
                lignes.Add(new[] { e.Nom, e.Prenom, e.Email, e.Filiere.NomFiliere });
            }
            if (format == "xlsx") return FichierExcel("etudiants.xlsx", "Étudiants", lignes);
            return FichierCsv("etudiants.csv", lignes);
        }

        // Requête commune à l'écran et à l'export : recherche par nom/prénom + filière (le tri est ajouté par l'appelant).
        private IQueryable<Etudiant> Rechercher(string q, int? idFiliere, bool sansInscription)
        {
            IQueryable<Etudiant> etudiants = db.Etudiants.Include(e => e.Filiere);
            if (q != null)
            {
                etudiants = etudiants.Where(e => e.Nom.Contains(q) || e.Prenom.Contains(q));
            }
            if (idFiliere.HasValue)
            {
                etudiants = etudiants.Where(e => e.IdFiliere == idFiliere.Value);
            }
            if (sansInscription)
            {
                // Étudiants qui n'ont aucune inscription pour l'année universitaire en cours.
                string annee = AnneeCourante();
                etudiants = etudiants.Where(e => !e.Inscriptions.Any(i => i.AnneeUniversitaire == annee));
            }
            return etudiants;
        }

        // GET: /Etudiants/Details/5  -> fiche + modules suivis
        public ActionResult Details(int? id)
        {
            if (id == null) return Introuvable("étudiant");
            Etudiant etudiant = db.Etudiants
                .Include(e => e.Filiere)
                .Include(e => e.Inscriptions.Select(i => i.Module.Enseignant))
                .SingleOrDefault(e => e.IdEtudiant == id);
            if (etudiant == null) return Introuvable("étudiant");
            ViewBag.AnneeCourante = AnneeCourante();
            ViewBag.Historique = Journal.Lire(etudiant.IdEtudiant).Take(15).ToList();
            ViewBag.Conseilles = ModulesConseilles(etudiant);
            return View(etudiant);
        }

        // Modules suivis cette année par au moins la moitié des étudiants de la même filière, que cet étudiant ne suit pas encore.
        private List<ModuleConseille> ModulesConseilles(Etudiant etudiant)
        {
            string annee = AnneeCourante();
            int nbCamarades = db.Etudiants.Count(e => e.IdFiliere == etudiant.IdFiliere);
            if (nbCamarades < 2) return new List<ModuleConseille>();

            List<int> dejaSuivis = etudiant.Inscriptions.Where(i => i.AnneeUniversitaire == annee).Select(i => i.IdModule).ToList();
            var populaires = db.Inscriptions
                .Where(i => i.AnneeUniversitaire == annee && i.Etudiant.IdFiliere == etudiant.IdFiliere)
                .GroupBy(i => i.IdModule)
                .Select(g => new { IdModule = g.Key, Nombre = g.Select(x => x.IdEtudiant).Distinct().Count() })
                .ToList()
                .Where(x => x.Nombre * 2 >= nbCamarades && !dejaSuivis.Contains(x.IdModule))
                .ToList();
            List<int> ids = populaires.Select(x => x.IdModule).ToList();
            Dictionary<int, string> intitules = db.Modules.Where(m => ids.Contains(m.IdModule)).ToDictionary(m => m.IdModule, m => m.Intitule);

            return populaires
                .Select(x => new ModuleConseille { IdModule = x.IdModule, Intitule = intitules[x.IdModule], Nombre = x.Nombre, Total = nbCamarades })
                .OrderByDescending(x => x.Nombre).ThenBy(x => x.Intitule)
                .ToList();
        }

        // GET: /Etudiants/Create
        public ActionResult Create(int? idFiliere)
        {
            ChargerFilieres(idFiliere);
            return View(new Etudiant { IdFiliere = idFiliere ?? 0 });
        }

        // POST: /Etudiants/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Nom,Prenom,Email,IdFiliere")] Etudiant etudiant, bool? creerQuandMeme)
        {
            if (ModelState.IsValid)
            {
                Nettoyer(etudiant);
                if (EmailDejaPris(etudiant))
                {
                    ModelState.AddModelError("Email", "Cette adresse e-mail est déjà utilisée par un autre étudiant.");
                }
                else if (creerQuandMeme != true && SignalerDoublons(etudiant))
                {
                    // Un étudiant très ressemblant existe déjà : on affiche l'avertissement et on attend la confirmation.
                }
                else
                {
                    db.Etudiants.Add(etudiant);
                    if (Enregistrer("L'étudiant n'a pas pu être enregistré. Vérifiez la filière choisie."))
                    {
                        Succes(etudiant.NomComplet + " a été ajouté(e).");
                        return RedirectToAction("Index");
                    }
                }
            }
            ChargerFilieres(etudiant.IdFiliere);
            return View(etudiant);
        }

        // GET: /Etudiants/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return Introuvable("étudiant");
            Etudiant etudiant = db.Etudiants.Find(id);
            if (etudiant == null) return Introuvable("étudiant");
            ChargerFilieres(etudiant.IdFiliere);
            return View(etudiant);
        }

        // POST: /Etudiants/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdEtudiant,Nom,Prenom,Email,IdFiliere")] Etudiant etudiant)
        {
            if (ModelState.IsValid)
            {
                Nettoyer(etudiant);
                if (EmailDejaPris(etudiant))
                {
                    ModelState.AddModelError("Email", "Cette adresse e-mail est déjà utilisée par un autre étudiant.");
                }
                else
                {
                    db.Entry(etudiant).State = EntityState.Modified;
                    if (Enregistrer("L'étudiant n'a pas pu être modifié. Vérifiez la filière choisie."))
                    {
                        Succes("La fiche de " + etudiant.NomComplet + " a été modifiée.");
                        return RedirectToAction("Details", new { id = etudiant.IdEtudiant });
                    }
                }
            }
            ChargerFilieres(etudiant.IdFiliere);
            return View(etudiant);
        }

        // GET: /Etudiants/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null) return Introuvable("étudiant");
            Etudiant etudiant = db.Etudiants
                .Include(e => e.Filiere)
                .Include(e => e.Inscriptions)
                .SingleOrDefault(e => e.IdEtudiant == id);
            if (etudiant == null) return Introuvable("étudiant");
            return View(etudiant);
        }

        // POST: /Etudiants/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Etudiant etudiant = db.Etudiants.Include(e => e.Inscriptions).SingleOrDefault(e => e.IdEtudiant == id);
            if (etudiant == null) return Introuvable("étudiant");

            // Règle 7 : pas de références orphelines -> on refuse si des inscriptions existent.
            if (etudiant.Inscriptions.Any())
            {
                Erreur("Impossible de supprimer " + etudiant.NomComplet + " : "
                    + etudiant.Inscriptions.Count + " inscription(s) existent. Désinscrivez l'étudiant d'abord.");
                return RedirectToAction("Details", new { id });
            }

            db.Etudiants.Remove(etudiant);
            if (Enregistrer("La suppression a été refusée par la base de données."))
            {
                Succes(etudiant.NomComplet + " a été supprimé(e).");
                return RedirectToAction("Index");
            }
            return View(etudiant);
        }

        private void ChargerFilieres(int? selection)
        {
            ViewBag.ListeFilieres = new SelectList(db.Filieres.OrderBy(f => f.NomFiliere), "IdFiliere", "NomFiliere", selection);
        }

        private static void Nettoyer(Etudiant e)
        {
            e.Nom = e.Nom.Trim();
            e.Prenom = e.Prenom.Trim();
            e.Email = e.Email.Trim();
        }

        // Cherche les étudiants qui ont le même nom et prénom ; si oui, prépare l'avertissement du formulaire.
        private bool SignalerDoublons(Etudiant e)
        {
            var similaires = Doublons.EtudiantsSimilaires(e, db.Etudiants.ToList());
            if (similaires.Count == 0) return false;
            ViewBag.Doublons = similaires;
            return true;
        }

        private bool EmailDejaPris(Etudiant e)
        {
            return db.Etudiants.Any(x => x.Email == e.Email && x.IdEtudiant != e.IdEtudiant);
        }
    }
}
