using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    public class EnseignantsController : BaseController
    {
        // GET: /Enseignants?q=ben&tri=charge&ordre=desc&page=2&taille=25
        // Recherche par nom ou prénom, tri par colonne et pagination.
        public ActionResult Index(string q, string tri, string ordre, int? page, int? taille)
        {
            IQueryable<Enseignant> enseignants = db.Enseignants.Include(e => e.Modules);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                enseignants = enseignants.Where(e => e.Nom.Contains(q) || e.Prenom.Contains(q));
            }

            bool desc = ordre == "desc";
            IOrderedQueryable<Enseignant> triee;
            switch (tri)
            {
                case "modules":
                    triee = Tri.Par(enseignants, e => e.Modules.Count, desc);
                    break;
                case "charge":
                    triee = Tri.Par(enseignants, e => e.Modules.Sum(m => (int?)m.VolumeHoraire) ?? 0, desc);
                    break;
                default:
                    tri = "nom";
                    triee = Tri.Par(enseignants, e => e.Nom, desc);
                    break;
            }
            triee = Tri.Puis(triee, e => e.Prenom, desc);

            ViewBag.Q = q;
            // La plus grande charge sert d'échelle aux jauges : calculée sur toute la liste, pas seulement sur la page affichée.
            ViewBag.MaxCharge = Math.Max(1, enseignants.Select(e => e.Modules.Sum(m => (int?)m.VolumeHoraire)).Max() ?? 0);
            return View(Pagination.Paginer(triee, page, taille, tri, desc));
        }

        // GET: /Enseignants/Details/5  -> fiche + modules pris en charge
        public ActionResult Details(int? id)
        {
            if (id == null) return Introuvable("enseignant");
            Enseignant enseignant = db.Enseignants.Include(e => e.Modules).SingleOrDefault(e => e.IdEnseignant == id);
            if (enseignant == null) return Introuvable("enseignant");
            enseignant.Modules = enseignant.Modules.OrderBy(m => m.Intitule).ToList();
            return View(enseignant);
        }

        // GET: /Enseignants/Create
        public ActionResult Create()
        {
            return View(new Enseignant());
        }

        // POST: /Enseignants/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Nom,Prenom,Email")] Enseignant enseignant)
        {
            if (ModelState.IsValid)
            {
                Nettoyer(enseignant);
                if (EmailDejaPris(enseignant))
                {
                    ModelState.AddModelError("Email", "Cette adresse e-mail est déjà utilisée par un autre enseignant.");
                }
                else
                {
                    db.Enseignants.Add(enseignant);
                    if (Enregistrer("L'enseignant n'a pas pu être enregistré. Vérifiez les informations saisies."))
                    {
                        Succes(enseignant.NomComplet + " a été ajouté(e).");
                        return RedirectToAction("Index");
                    }
                }
            }
            return View(enseignant);
        }

        // GET: /Enseignants/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return Introuvable("enseignant");
            Enseignant enseignant = db.Enseignants.Find(id);
            if (enseignant == null) return Introuvable("enseignant");
            return View(enseignant);
        }

        // POST: /Enseignants/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdEnseignant,Nom,Prenom,Email")] Enseignant enseignant)
        {
            if (ModelState.IsValid)
            {
                Nettoyer(enseignant);
                if (EmailDejaPris(enseignant))
                {
                    ModelState.AddModelError("Email", "Cette adresse e-mail est déjà utilisée par un autre enseignant.");
                }
                else
                {
                    db.Entry(enseignant).State = EntityState.Modified;
                    if (Enregistrer("L'enseignant n'a pas pu être modifié. Vérifiez les informations saisies."))
                    {
                        Succes("La fiche de " + enseignant.NomComplet + " a été modifiée.");
                        return RedirectToAction("Details", new { id = enseignant.IdEnseignant });
                    }
                }
            }
            return View(enseignant);
        }

        // GET: /Enseignants/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null) return Introuvable("enseignant");
            Enseignant enseignant = db.Enseignants.Include(e => e.Modules).SingleOrDefault(e => e.IdEnseignant == id);
            if (enseignant == null) return Introuvable("enseignant");
            return View(enseignant);
        }

        // POST: /Enseignants/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Enseignant enseignant = db.Enseignants.Include(e => e.Modules).SingleOrDefault(e => e.IdEnseignant == id);
            if (enseignant == null) return Introuvable("enseignant");

            // Règle 2 : un module a toujours un responsable -> on refuse si l'enseignant en a encore.
            if (enseignant.Modules.Any())
            {
                Erreur("Impossible de supprimer " + enseignant.NomComplet + " : "
                    + enseignant.Modules.Count + " module(s) lui sont confiés. Réaffectez-les d'abord.");
                return RedirectToAction("Details", new { id });
            }

            db.Enseignants.Remove(enseignant);
            if (Enregistrer("La suppression a été refusée par la base de données."))
            {
                Succes(enseignant.NomComplet + " a été supprimé(e).");
                return RedirectToAction("Index");
            }
            return View(enseignant);
        }

        private static void Nettoyer(Enseignant e)
        {
            e.Nom = e.Nom.Trim();
            e.Prenom = e.Prenom.Trim();
            e.Email = e.Email.Trim();
        }

        private bool EmailDejaPris(Enseignant e)
        {
            return db.Enseignants.Any(x => x.Email == e.Email && x.IdEnseignant != e.IdEnseignant);
        }
    }
}
