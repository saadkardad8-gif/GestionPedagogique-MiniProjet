using System.Web.Mvc;

namespace GestionPedagogique.Controllers
{
    /// <summary>Pages d'erreur appelées par Web.config (customErrors) : page introuvable (404) et erreur interne (500).</summary>
    public class ErreursController : Controller
    {
        // GET: /Erreurs/Introuvable
        public ActionResult Introuvable()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            ViewBag.Objet = "page";
            return View("~/Views/Shared/Introuvable.cshtml");
        }

        // GET: /Erreurs/Interne
        public ActionResult Interne()
        {
            Response.StatusCode = 500;
            Response.TrySkipIisCustomErrors = true;
            return View("~/Views/Shared/Error.cshtml");
        }
    }
}
