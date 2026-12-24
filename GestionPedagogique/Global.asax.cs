using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using GestionPedagogique.Services;

namespace GestionPedagogique
{
    /// <summary>Filtre global : écrit l'exception dans le journal des erreurs, puis laisse MVC afficher la page d'erreur.</summary>
    public class JournaliserErreurAttribute : HandleErrorAttribute
    {
        public override void OnException(ExceptionContext filterContext)
        {
            Journal.Erreur(filterContext.HttpContext.Request.RawUrl, filterContext.Exception);
            base.OnException(filterContext);
        }
    }

    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            GlobalFilters.Filters.Add(new JournaliserErreurAttribute());
            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }

        // Erreurs qui n'ont pas traversé un contrôleur (adresse inconnue, fichier introuvable...) : on les note, sauf les 404 banals.
        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            HttpException http = ex as HttpException;
            if (ex != null && (http == null || http.GetHttpCode() != 404))
            {
                Journal.Erreur(Request == null ? "" : Request.RawUrl, ex);
            }
        }
    }
}
