using System.Web.Mvc;
using System.Web.Routing;

namespace GestionPedagogique
{
    public static class RouteConfig
    {
        /// <summary>
        /// Une seule route : /Controleur/Action/Id.
        /// Exemple : /Etudiants/Details/3 appelle EtudiantsController.Details(3).
        /// </summary>
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
