using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using GestionPedagogique.Models;
using GestionPedagogique.Services;

namespace GestionPedagogique.Controllers
{
    public class InscriptionsController : BaseController
    {
        // GET: /Inscriptions?annee=2026-2027&idModule=3&idEtudiant=7
        // Consultation des inscriptions, filtrables par année, module et étudiant (filtres combinables).
        public ActionResult Index(string annee, int? idModule, int? idEtudiant, string tri, string ordre, int? page, int? taille)
        {
            ViewBag.Annees = new SelectList(
                db.Inscriptions.Select(i => i.AnneeUniversitaire).Distinct().OrderByDescending(a => a).ToList(), annee);
            ViewBag.Modules = new SelectList(db.Modules.OrderBy(m => m.Intitule), "IdModule", "Intitule", idModule);
            ViewBag.Etudiants = new SelectList(
                db.Etudiants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToList(), "IdEtudiant", "NomComplet", idEtudiant);
            ViewBag.Recherche = !string.IsNullOrWhiteSpace(annee) || idModule.HasValue || idEtudiant.HasValue;


            bool desc = ordre == "desc";
            IQueryable<Inscription> filtrees = Filtrer(annee, idModule, idEtudiant);
            IOrderedQueryable<Inscription> triee;
            switch (tri)
            {
                case "etudiant":
                    triee = Tri.Par(filtrees, i => i.Etudiant.Nom, desc);
                    triee = Tri.Puis(triee, i => i.Etudiant.Prenom, desc);
                    break;
                case "filiere":
                    triee = Tri.Par(filtrees, i => i.Etudiant.Filiere.NomFiliere, desc);
                    triee = Tri.Puis(triee, i => i.Etudiant.Nom, false);
                    break;
                case "module":
                    triee = Tri.Par(filtrees, i => i.Module.Intitule, desc);
                    triee = Tri.Puis(triee, i => i.Etudiant.Nom, false);
                    break;
                default:
                    tri = "annee";
                    // Par défaut : année la plus récente d'abord ; un clic sur l'en-tête inverse l'ordre.
                    triee = Tri.Par(filtrees, i => i.AnneeUniversitaire, ordre != "asc");
                    desc = ordre != "asc";
                    triee = Tri.Puis(triee, i => i.Etudiant.Nom, false);
                    triee = Tri.Puis(triee, i => i.Etudiant.Prenom, false);
                    break;
            }
            return View(Pagination.Paginer(triee, page, taille, tri, desc));
        }

        // GET: /Inscriptions/Export?annee=2026-2027&idModule=3  -> fichier CSV (mêmes filtres que l'écran)
        public ActionResult Export(string annee, int? idModule, int? idEtudiant, string format)
        {
            var lignes = new List<string[]> { new[] { "Année universitaire", "Nom", "Prénom", "Filière", "Module", "Volume horaire (h)" } };
            foreach (Inscription i in Filtrer(annee, idModule, idEtudiant)
            .OrderByDescending(x => x.AnneeUniversitaire).ThenBy(x => x.Etudiant.Nom).ThenBy(x => x.Etudiant.Prenom))
            {
                lignes.Add(new[]
                {
                    i.AnneeUniversitaire, i.Etudiant.Nom, i.Etudiant.Prenom,
                    i.Etudiant.Filiere.NomFiliere, i.Module.Intitule, i.Module.VolumeHoraire.ToString()
                });
            }
            if (format == "xlsx") return FichierExcel("inscriptions.xlsx", "Inscriptions", lignes);
            return FichierCsv("inscriptions.csv", lignes);
        }

        // Requête commune à l'écran et à l'export : filtres combinables (le tri est ajouté par l'appelant).
        private IQueryable<Inscription> Filtrer(string annee, int? idModule, int? idEtudiant)
        {
            IQueryable<Inscription> inscriptions = db.Inscriptions
                .Include(i => i.Etudiant.Filiere)
                .Include(i => i.Module);

            if (!string.IsNullOrWhiteSpace(annee))
            {
                inscriptions = inscriptions.Where(i => i.AnneeUniversitaire == annee);
            }
            if (idModule.HasValue)
            {
                inscriptions = inscriptions.Where(i => i.IdModule == idModule.Value);
            }
            if (idEtudiant.HasValue)
            {
                inscriptions = inscriptions.Where(i => i.IdEtudiant == idEtudiant.Value);
            }

            return inscriptions;
        }

        // GET: /Inscriptions/Create?idEtudiant=3&depuis=etudiant
        // Les paramètres facultatifs pré-remplissent le formulaire quand on arrive depuis une fiche.
        public ActionResult Create(int? idEtudiant, int? idModule, string depuis)
        {
            var inscription = new Inscription
            {
                IdEtudiant = idEtudiant ?? 0,
                IdModule = idModule ?? 0,
                AnneeUniversitaire = AnneeCourante()
            };
            ChargerListes(inscription);
            ViewBag.Depuis = depuis;
            return View(inscription);
        }

        // POST: /Inscriptions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "IdEtudiant,IdModule,AnneeUniversitaire")] Inscription inscription, string depuis)
        {
            if (ModelState.IsValid)
            {
                inscription.AnneeUniversitaire = inscription.AnneeUniversitaire.Trim();

                if (!AnneeCoherente(inscription.AnneeUniversitaire))
                {
                    ModelState.AddModelError("AnneeUniversitaire",
                        "La seconde année doit suivre la première (exemple : 2026-2027).");
                }
                // Règle 4 : pas deux fois la même inscription (étudiant + module + année).
                else if (db.Inscriptions.Any(i => i.IdEtudiant == inscription.IdEtudiant
                                               && i.IdModule == inscription.IdModule
                                               && i.AnneeUniversitaire == inscription.AnneeUniversitaire))
                {
                    ModelState.AddModelError("",
                        "Cet étudiant est déjà inscrit à ce module pour l'année " + inscription.AnneeUniversitaire + ".");
                }
                else
                {
                    db.Inscriptions.Add(inscription);
                    // La contrainte UNIQUE de la base sert de filet de sécurité (double clic, deux utilisateurs...).
                    if (Enregistrer("L'inscription n'a pas pu être enregistrée : elle existe peut-être déjà."))
                    {
                        string message = "Inscription enregistrée pour l'année " + inscription.AnneeUniversitaire + ".";
                        // Alerte douce : on prévient quand le module atteint ou dépasse sa capacité, sans bloquer l'inscription.
                        int occupees = db.Inscriptions.Count(i => i.IdModule == inscription.IdModule
                                                               && i.AnneeUniversitaire == inscription.AnneeUniversitaire);
                        if (occupees >= CapaciteModule)
                        {
                            string intitule = db.Modules.Where(m => m.IdModule == inscription.IdModule).Select(m => m.Intitule).First();
                            message += " Attention : « " + intitule + " » est maintenant complet (" + occupees + " / " + CapaciteModule + " places).";
                        }
                        Succes(message);
                        if (depuis == "etudiant")
                            return RedirectToAction("Details", "Etudiants", new { id = inscription.IdEtudiant });
                        if (depuis == "module")
                            return RedirectToAction("Details", "Modules", new { id = inscription.IdModule });
                        return RedirectToAction("Index", new { annee = inscription.AnneeUniversitaire });
                    }
                }
            }
            ChargerListes(inscription);
            ViewBag.Depuis = depuis;
            return View(inscription);
        }

        // GET: /Inscriptions/Impact?idEtudiant=3&idModule=5&annee=2026-2027
        // Simulateur « et si ? » : ce que changerait cette inscription, sans rien enregistrer.
        public ActionResult Impact(int? idEtudiant, int? idModule, string annee)
        {
            if (!idEtudiant.HasValue || !idModule.HasValue) return Json(new { pret = false }, JsonRequestBehavior.AllowGet);
            annee = string.IsNullOrWhiteSpace(annee) ? AnneeCourante() : annee.Trim();
            if (!AnneeCoherente(annee)) return Json(new { pret = false, erreur = "Année au format AAAA-AAAA." }, JsonRequestBehavior.AllowGet);

            Etudiant etudiant = db.Etudiants.Include(e => e.Filiere).SingleOrDefault(e => e.IdEtudiant == idEtudiant.Value);
            Module module = db.Modules.Include(m => m.Enseignant).SingleOrDefault(m => m.IdModule == idModule.Value);
            if (etudiant == null || module == null) return Json(new { pret = false }, JsonRequestBehavior.AllowGet);

            var suivis = db.Inscriptions
                .Where(i => i.IdEtudiant == etudiant.IdEtudiant && i.AnneeUniversitaire == annee)
                .Select(i => new { i.IdModule, i.Module.VolumeHoraire })
                .ToList();
            bool dejaInscrit = suivis.Any(s => s.IdModule == module.IdModule);
            int heuresAvant = suivis.Sum(s => s.VolumeHoraire);
            int placesAvant = db.Inscriptions.Count(i => i.IdModule == module.IdModule && i.AnneeUniversitaire == annee);

            return Json(new
            {
                pret = true,
                etudiant = etudiant.NomComplet,
                filiere = etudiant.Filiere.NomFiliere,
                module = module.Intitule,
                enseignant = module.Enseignant.NomComplet,
                volume = module.VolumeHoraire,
                annee = annee,
                dejaInscrit = dejaInscrit,
                modulesAvant = suivis.Count,
                modulesApres = suivis.Count + (dejaInscrit ? 0 : 1),
                heuresAvant = heuresAvant,
                heuresApres = heuresAvant + (dejaInscrit ? 0 : module.VolumeHoraire),
                placesAvant = placesAvant,
                placesApres = placesAvant + (dejaInscrit ? 0 : 1),
                capacite = CapaciteModule
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: /Inscriptions/Delete/5  -> désinscrire (page de confirmation)
        public ActionResult Delete(int? id, string depuis)
        {
            if (id == null) return Introuvable("inscription");
            Inscription inscription = db.Inscriptions
                .Include(i => i.Etudiant)
                .Include(i => i.Module)
                .SingleOrDefault(i => i.IdInscription == id);
            if (inscription == null) return Introuvable("inscription");
            ViewBag.Depuis = depuis;
            return View(inscription);
        }

        // POST: /Inscriptions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id, string depuis)
        {
            Inscription inscription = db.Inscriptions
                .Include(i => i.Etudiant)
                .Include(i => i.Module)
                .SingleOrDefault(i => i.IdInscription == id);
            if (inscription == null) return Introuvable("inscription");

            int idEtudiant = inscription.IdEtudiant;
            int idModule = inscription.IdModule;
            string resume = inscription.Etudiant.NomComplet + " n'est plus inscrit(e) à « " + inscription.Module.Intitule + " ».";

            db.Inscriptions.Remove(inscription);
            if (Enregistrer("La désinscription a été refusée par la base de données."))
            {
                Succes(resume);
                if (depuis == "etudiant")
                    return RedirectToAction("Details", "Etudiants", new { id = idEtudiant });
                if (depuis == "module")
                    return RedirectToAction("Details", "Modules", new { id = idModule });
                return RedirectToAction("Index");
            }
            ViewBag.Depuis = depuis;
            return View(inscription);
        }

        private void ChargerListes(Inscription inscription)
        {
            ViewBag.ListeEtudiants = new SelectList(
                db.Etudiants.OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToList(), "IdEtudiant", "NomComplet", inscription.IdEtudiant);
            ViewBag.ListeModules = new SelectList(
                db.Modules.OrderBy(m => m.Intitule), "IdModule", "Intitule", inscription.IdModule);
        }
    }
}
