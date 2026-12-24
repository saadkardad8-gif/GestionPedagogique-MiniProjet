using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace GestionPedagogique.Services
{
    /// <summary>Une page d'une liste (par exemple les étudiants 11 à 20), avec le tri utilisé.</summary>
    public class PageDeListe<T> : IEnumerable<T>
    {
        public List<T> Elements { get; set; }
        public int Page { get; set; }
        public int TaillePage { get; set; }
        public int Total { get; set; }
        /// <summary>Clé de la colonne triée (ex. « nom »).</summary>
        public string Tri { get; set; }
        public bool Desc { get; set; }

        public int NbPages
        {
            get { return TaillePage <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)TaillePage)); }
        }
        public int Debut { get { return Total == 0 ? 0 : (Page - 1) * TaillePage + 1; } }
        public int Fin { get { return Math.Min(Total, Page * TaillePage); } }

        public IEnumerator<T> GetEnumerator() { return Elements.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    /// <summary>Découpe une requête déjà triée en pages (le découpage est fait par SQL Server : Skip/Take).</summary>
    public static class Pagination
    {
        public static readonly int[] Tailles = { 10, 25, 50 };

        public static PageDeListe<T> Paginer<T>(IQueryable<T> triee, int? page, int? taille, string tri, bool desc)
        {
            int t = (taille.HasValue && Array.IndexOf(Tailles, taille.Value) >= 0) ? taille.Value : Tailles[0];
            int total = triee.Count();
            int nbPages = Math.Max(1, (int)Math.Ceiling(total / (double)t));
            int p = Math.Min(Math.Max(1, page ?? 1), nbPages);
            return new PageDeListe<T>
            {
                Elements = triee.Skip((p - 1) * t).Take(t).ToList(),
                Page = p,
                TaillePage = t,
                Total = total,
                Tri = tri,
                Desc = desc
            };
        }
    }

    /// <summary>Petits outils pour écrire un tri « par colonne » sans répéter OrderBy / OrderByDescending.</summary>
    public static class Tri
    {
        public static IOrderedQueryable<T> Par<T, K>(IQueryable<T> source, Expression<Func<T, K>> cle, bool desc)
        {
            return desc ? source.OrderByDescending(cle) : source.OrderBy(cle);
        }

        public static IOrderedQueryable<T> Puis<T, K>(IOrderedQueryable<T> source, Expression<Func<T, K>> cle, bool desc)
        {
            return desc ? source.ThenByDescending(cle) : source.ThenBy(cle);
        }
    }

    /// <summary>Aides d'affichage : en-têtes de colonnes triables et barre de pagination.</summary>
    public static class ListeHelpers
    {
        // Reconstruit l'adresse de la page courante en gardant tous les filtres, sauf ceux qu'on remplace.
        private static string Adresse(HtmlHelper html, IDictionary<string, string> changements)
        {
            HttpRequestBase requete = html.ViewContext.HttpContext.Request;
            var morceaux = new List<string>();
            foreach (string cle in requete.QueryString.AllKeys)
            {
                if (cle == null || changements.ContainsKey(cle)) continue;
                foreach (string valeur in requete.QueryString.GetValues(cle))
                {
                    morceaux.Add(HttpUtility.UrlEncode(cle) + "=" + HttpUtility.UrlEncode(valeur));
                }
            }
            foreach (KeyValuePair<string, string> c in changements)
            {
                if (c.Value != null) morceaux.Add(HttpUtility.UrlEncode(c.Key) + "=" + HttpUtility.UrlEncode(c.Value));
            }
            string adresse = requete.Path;
            return morceaux.Count == 0 ? adresse : adresse + "?" + string.Join("&", morceaux);
        }

        /// <summary>En-tête de colonne cliquable : un clic trie, un second clic inverse l'ordre.</summary>
        public static MvcHtmlString EnteteTri<T>(this HtmlHelper html, PageDeListe<T> page, string libelle, string cle, string classe = null)
        {
            bool actif = page.Tri == cle;
            bool prochainDesc = actif && !page.Desc;
            var changements = new Dictionary<string, string>
            {
                { "tri", cle }, { "ordre", prochainDesc ? "desc" : "asc" }, { "page", null }
            };
            string href = HttpUtility.HtmlAttributeEncode(Adresse(html, changements));
            string sens = !actif ? "none" : (page.Desc ? "descending" : "ascending");
            string fleche = !actif ? "\u2195" : (page.Desc ? "\u25BC" : "\u25B2");
            string titre = "Trier par " + libelle.ToLowerInvariant();
            return MvcHtmlString.Create(
                "<th" + (classe != null ? " class=\"" + classe + "\"" : "") + " aria-sort=\"" + sens + "\">" +
                "<a class=\"tri" + (actif ? " actif" : "") + "\" href=\"" + href + "\" title=\"" + HttpUtility.HtmlAttributeEncode(titre) + "\">" +
                HttpUtility.HtmlEncode(libelle) + " <span class=\"fleche\" aria-hidden=\"true\">" + fleche + "</span></a></th>");
        }

        /// <summary>Barre sous le tableau : « 1 à 10 sur 25 », numéros de pages, nombre de lignes par page.</summary>
        public static MvcHtmlString Pagination<T>(this HtmlHelper html, PageDeListe<T> page)
        {
            if (page.Total <= Services.Pagination.Tailles[0]) return MvcHtmlString.Empty;

            var sb = new StringBuilder();
            sb.Append("<nav class=\"pagination-liste\" aria-label=\"Pagination\">");
            sb.Append("<p class=\"pagination-info\">Éléments " + page.Debut + " à " + page.Fin + " sur " + page.Total + "</p>");

            sb.Append("<ul class=\"pagination-pages\">");
            sb.Append(LienPage(html, page, page.Page - 1, "‹ Précédent", page.Page > 1, false));
            int dernier = 0;
            for (int n = 1; n <= page.NbPages; n++)
            {
                bool afficher = n == 1 || n == page.NbPages || Math.Abs(n - page.Page) <= 1;
                if (!afficher) continue;
                if (dernier != 0 && n - dernier > 1) sb.Append("<li class=\"points\" aria-hidden=\"true\">…</li>");
                sb.Append(LienPage(html, page, n, n.ToString(), true, n == page.Page));
                dernier = n;
            }
            sb.Append(LienPage(html, page, page.Page + 1, "Suivant ›", page.Page < page.NbPages, false));
            sb.Append("</ul>");

            sb.Append("<p class=\"pagination-taille\">Par page : ");
            foreach (int t in Services.Pagination.Tailles)
            {
                var ch = new Dictionary<string, string> { { "taille", t.ToString() }, { "page", null } };
                string href = HttpUtility.HtmlAttributeEncode(Adresse(html, ch));
                sb.Append("<a href=\"" + href + "\"" + (t == page.TaillePage ? " class=\"actif\" aria-current=\"true\"" : "") + ">" + t + "</a> ");
            }
            sb.Append("</p></nav>");
            return MvcHtmlString.Create(sb.ToString());
        }

        private static string LienPage<T>(HtmlHelper html, PageDeListe<T> page, int numero, string texte, bool actif, bool courant)
        {
            if (!actif) return "<li><span class=\"desactive\">" + texte + "</span></li>";
            var ch = new Dictionary<string, string> { { "page", numero.ToString() } };
            string href = HttpUtility.HtmlAttributeEncode(Adresse(html, ch));
            return "<li><a href=\"" + href + "\"" + (courant ? " class=\"courant\" aria-current=\"page\"" : "") + ">" + texte + "</a></li>";
        }
    }
}
