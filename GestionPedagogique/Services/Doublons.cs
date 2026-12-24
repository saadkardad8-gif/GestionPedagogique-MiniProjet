using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GestionPedagogique.Models;

namespace GestionPedagogique.Services
{
    /// <summary>
    /// Détection des doublons probables à la création : même nom écrit autrement (accents, majuscules, faute de frappe).
    /// Ce n'est qu'un avertissement : l'utilisateur peut confirmer qu'il ne s'agit pas d'un doublon.
    /// </summary>
    public static class Doublons
    {
        /// <summary>Minuscules, sans accents, sans espaces ni ponctuation : « Cybersécurité » devient « cybersecurite ».</summary>
        public static string Normaliser(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return "";
            string decompose = texte.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in decompose)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>Distance de Levenshtein : nombre minimal de lettres à ajouter, retirer ou remplacer pour passer de a à b.</summary>
        public static int Distance(string a, string b)
        {
            int[] precedent = new int[b.Length + 1];
            int[] courant = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) precedent[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                courant[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int cout = a[i - 1] == b[j - 1] ? 0 : 1;
                    courant[j] = Math.Min(Math.Min(courant[j - 1] + 1, precedent[j] + 1), precedent[j - 1] + cout);
                }
                int[] temp = precedent; precedent = courant; courant = temp;
            }
            return precedent[b.Length];
        }

        /// <summary>Deux noms de filière se ressemblent-ils trop ? (identiques une fois normalisés, ou à 2 lettres près.)</summary>
        public static bool NomsSimilaires(string a, string b)
        {
            string na = Normaliser(a), nb = Normaliser(b);
            if (na.Length == 0 || nb.Length == 0) return false;
            if (na == nb) return true;
            if (Math.Min(na.Length, nb.Length) < 6) return false;
            return Distance(na, nb) <= 2;
        }

        /// <summary>Filières existantes dont le nom ressemble à celui qu'on saisit.</summary>
        public static List<string> FilieresSimilaires(string nom, IEnumerable<Filiere> existantes)
        {
            return existantes.Where(f => NomsSimilaires(nom, f.NomFiliere)).Select(f => f.NomFiliere).ToList();
        }

        /// <summary>Étudiants qui ont le même nom et le même prénom (dans un sens ou dans l'autre, accents et majuscules ignorés).</summary>
        public static List<string> EtudiantsSimilaires(Etudiant nouveau, IEnumerable<Etudiant> existants)
        {
            string a = Normaliser(nouveau.Nom), b = Normaliser(nouveau.Prenom);
            var trouves = new List<string>();
            foreach (Etudiant e in existants)
            {
                string x = Normaliser(e.Nom), y = Normaliser(e.Prenom);
                if ((x == a && y == b) || (x == b && y == a))
                {
                    trouves.Add(e.NomComplet + " (" + e.Email + ")");
                }
            }
            return trouves;
        }
    }
}
