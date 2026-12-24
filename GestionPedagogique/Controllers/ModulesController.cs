using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    public class ModulesController : BaseController
    {
        // GET: /Modules?q=reseau&idEnseignant=3&tri=places&ordre=desc&page=2
        // Recherche par intitulé + filtre par enseignant, tri par colonne et pagination.
        public ActionResult Index(string q, int? idEnseignant, string tri, string ordre, int? page, int? taille)
        {
            IQueryable<Module> modules = db.Modules.Include(m => m.Enseignant).Include(m => m.Inscriptions);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                modules = modules.Where(m => m.Intitule.Contains(q));
            }
            if (idEnseignant.HasValue)
            {
                modules = modules.Where(m => m.IdEnseignant == idEnseignant.Value);
            }

            string annee = AnneeCourante();
            bool desc = ordre == "desc";
            IOrderedQueryable<Module> triee;
            switch (tri)
            {
                case "enseignant":
                    triee = Tri.Par(modules, m => m.Enseignant.Nom, desc);
                    triee = Tri.Puis(triee, m => m.Enseignant.Prenom, desc);
                    break;
                case "volume":
                    triee = Tri.Par(modules, m => m.VolumeHoraire, desc);
                    break;
                case "places":
                    triee = Tri.Par(modules, m => m.Inscriptions.Count(i => i.AnneeUniversitaire == annee), desc);
                    break;
                default:
                    tri = "intitule";
                    triee = Tri.Par(modules, m => m.Intitule, desc);
                    break;
            }
            triee = Tri.Puis(triee, m => m.Intitule, false);

            ViewBag.Q = q;
            ViewBag.Enseignants = new SelectList(
                db.Enseignants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToList(), "IdEnseignant", "NomComplet", idEnseignant);
            ViewBag.Recherche = !string.IsNullOrEmpty(q) || idEnseignant.HasValue;
            ViewBag.MaxHeures = Math.Max(1, modules.Select(m => (int?)m.VolumeHoraire).Max() ?? 0);
            return View(Pagination.Paginer(triee, page, taille, tri, desc));
        }

        // GET: /Modules/Details/5  -> module + étudiants inscrits (filtrables par année)
        public ActionResult Details(int? id, string annee)
        {
            if (id == null) return Introuvable("module");
            Module module = db.Modules
                .Include(m => m.Enseignant)
                .Include(m => m.Inscriptions.Select(i => i.Etudiant.Filiere))
                .SingleOrDefault(m => m.IdModule == id);
            if (module == null) return Introuvable("module");

            ViewBag.Annees = module.Inscriptions.Select(i => i.AnneeUniversitaire).Distinct()
                .OrderByDescending(a => a).ToList();
            ViewBag.Annee = annee;
            return View(module);
        }

        // GET: /Modules/Create
        public ActionResult Create(int? idEnseignant)
        {
            ChargerEnseignants(idEnseignant);
            return View(new Module { IdEnseignant = idEnseignant ?? 0 });
        }

        // POST: /Modules/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Intitule,VolumeHoraire,IdEnseignant")] Module module)
        {
            if (ModelState.IsValid)
            {
                module.Intitule = module.Intitule.Trim();
                db.Modules.Add(module);
                if (Enregistrer("Le module n'a pas pu être enregistré. Vérifiez l'enseignant choisi."))
                {
                    Succes("Le module « " + module.Intitule + " » a été ajouté.");
                    return RedirectToAction("Index");
                }
            }
            ChargerEnseignants(module.IdEnseignant);
            return View(module);
        }

        // GET: /Modules/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return Introuvable("module");
            Module module = db.Modules.Find(id);
            if (module == null) return Introuvable("module");
            ChargerEnseignants(module.IdEnseignant);
            return View(module);
        }

        // POST: /Modules/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdModule,Intitule,VolumeHoraire,IdEnseignant")] Module module)
        {
            if (ModelState.IsValid)
            {
                module.Intitule = module.Intitule.Trim();
                db.Entry(module).State = EntityState.Modified;
                if (Enregistrer("Le module n'a pas pu être modifié. Vérifiez l'enseignant choisi."))
                {
                    Succes("Le module « " + module.Intitule + " » a été modifié.");
                    return RedirectToAction("Details", new { id = module.IdModule });
                }
            }
            ChargerEnseignants(module.IdEnseignant);
            return View(module);
        }

        // GET: /Modules/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null) return Introuvable("module");
            Module module = db.Modules
                .Include(m => m.Enseignant)
                .Include(m => m.Inscriptions)
                .SingleOrDefault(m => m.IdModule == id);
            if (module == null) return Introuvable("module");
            return View(module);
        }

        // POST: /Modules/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Module module = db.Modules.Include(m => m.Inscriptions).SingleOrDefault(m => m.IdModule == id);
            if (module == null) return Introuvable("module");

            if (module.Inscriptions.Any())
            {
                Erreur("Impossible de supprimer « " + module.Intitule + " » : "
                    + module.Inscriptions.Count + " inscription(s) y sont rattachées.");
                return RedirectToAction("Details", new { id });
            }

            db.Modules.Remove(module);
            if (Enregistrer("La suppression a été refusée par la base de données."))
            {
                Succes("Le module « " + module.Intitule + " » a été supprimé.");
                return RedirectToAction("Index");
            }
            return View(module);
        }

        private void ChargerEnseignants(int? selection)
        {
            ViewBag.ListeEnseignants = new SelectList(
                db.Enseignants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToList(), "IdEnseignant", "NomComplet", selection);
        }
    }
}
