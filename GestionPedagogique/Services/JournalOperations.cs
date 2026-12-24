using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using GestionPedagogique.Models;

namespace GestionPedagogique.Services
{
    /// <summary>
    /// Prépare puis écrit dans le journal les opérations d'un SaveChanges : le DbContext appelle Preparer() avant
    /// d'enregistrer (pour connaître les anciennes valeurs) et Ecrire() après (pour connaître les identifiants créés).
    /// </summary>
    public static class JournalOperations
    {
        public class Operation
        {
            public object Entite { get; set; }
            public string Action { get; set; }
            public string Type { get; set; }
            public string Details { get; set; }
        }

        private static string TypeDe(object e)
        {
            if (e is Filiere) return "Filière";
            if (e is Etudiant) return "Étudiant";
            if (e is Enseignant) return "Enseignant";
            if (e is Module) return "Module";
            if (e is Inscription) return "Inscription";
            return null;
        }

        private static string NomCle(string type)
        {
            switch (type)
            {
                case "Filière": return "IdFiliere";
                case "Étudiant": return "IdEtudiant";
                case "Enseignant": return "IdEnseignant";
                case "Module": return "IdModule";
                default: return "IdInscription";
            }
        }

        private static string Intitule(string propriete)
        {
            switch (propriete)
            {
                case "NomFiliere": return "Nom";
                case "Prenom": return "Prénom";
                case "Email": return "E-mail";
                case "IdFiliere": return "Filière";
                case "IdEnseignant": return "Enseignant";
                case "IdEtudiant": return "Étudiant";
                case "IdModule": return "Module";
                case "VolumeHoraire": return "Volume horaire";
                case "AnneeUniversitaire": return "Année";
                default: return propriete;
            }
        }

        // Valeur lisible : une clé étrangère est remplacée par le nom de la fiche qu'elle désigne.
        private static string Valeur(DepartementContext ctx, string propriete, object valeur)
        {
            if (valeur == null) return "";
            if (valeur is int)
            {
                int id = (int)valeur;
                string nom = null;
                switch (propriete)
                {
                    case "IdFiliere":
                        nom = ctx.Filieres.AsNoTracking().Where(f => f.IdFiliere == id).Select(f => f.NomFiliere).FirstOrDefault();
                        break;
                    case "IdEnseignant":
                        nom = ctx.Enseignants.AsNoTracking().Where(x => x.IdEnseignant == id).Select(x => x.Prenom + " " + x.Nom).FirstOrDefault();
                        break;
                    case "IdEtudiant":
                        nom = ctx.Etudiants.AsNoTracking().Where(x => x.IdEtudiant == id).Select(x => x.Prenom + " " + x.Nom).FirstOrDefault();
                        break;
                    case "IdModule":
                        nom = ctx.Modules.AsNoTracking().Where(x => x.IdModule == id).Select(x => x.Intitule).FirstOrDefault();
                        break;
                }
                bool estCle = propriete == "IdFiliere" || propriete == "IdEnseignant" || propriete == "IdEtudiant" || propriete == "IdModule";
                if (!estCle) return id.ToString();
                return nom ?? ("n°" + id);
            }
            return Convert.ToString(valeur);
        }

        private static string Resume(DepartementContext ctx, DbPropertyValues valeurs, string cle)
        {
            var parties = new List<string>();
            foreach (string nom in valeurs.PropertyNames)
            {
                if (nom == cle) continue;
                parties.Add(Intitule(nom) + " : " + Valeur(ctx, nom, valeurs[nom]));
            }
            return string.Join(" ; ", parties);
        }

        /// <summary>À appeler avant base.SaveChanges() : liste les fiches ajoutées, modifiées et supprimées.</summary>
        public static List<Operation> Preparer(DepartementContext ctx)
        {
            var operations = new List<Operation>();
            List<DbEntityEntry> entrees = ctx.ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
                .ToList();

            foreach (DbEntityEntry e in entrees)
            {
                string type = TypeDe(e.Entity);
                if (type == null) continue;
                string cle = NomCle(type);
                var op = new Operation { Entite = e.Entity, Type = type };

                if (e.State == EntityState.Added)
                {
                    op.Action = "Création";
                    op.Details = Resume(ctx, e.CurrentValues, cle);
                }
                else if (e.State == EntityState.Deleted)
                {
                    op.Action = "Suppression";
                    op.Details = Resume(ctx, e.OriginalValues, cle);
                }
                else
                {
                    op.Action = "Modification";
                    // Une fiche rattachée puis marquée « modifiée » n'a pas d'anciennes valeurs en mémoire : on relit la base.
                    DbPropertyValues avant = e.GetDatabaseValues();
                    var changements = new List<string>();
                    if (avant != null)
                    {
                        foreach (string nom in e.CurrentValues.PropertyNames)
                        {
                            if (nom == cle) continue;
                            object ancien = avant[nom], nouveau = e.CurrentValues[nom];
                            if (!object.Equals(ancien, nouveau))
                            {
                                changements.Add(Intitule(nom) + " : " + Valeur(ctx, nom, ancien) + " → " + Valeur(ctx, nom, nouveau));
                            }
                        }
                    }
                    if (changements.Count == 0) continue; // rien n'a vraiment changé : rien à noter
                    op.Details = string.Join(" ; ", changements);
                }
                operations.Add(op);
            }
            return operations;
        }

        private static int Entier(object entite, string propriete)
        {
            object v = entite.GetType().GetProperty(propriete).GetValue(entite, null);
            return v is int ? (int)v : 0;
        }

        /// <summary>À appeler après base.SaveChanges() : écrit chaque opération dans le fichier journal.</summary>
        public static void Ecrire(DepartementContext ctx, List<Operation> operations)
        {
            foreach (Operation op in operations)
            {
                object x = op.Entite;
                int id = Entier(x, NomCle(op.Type));
                int idEtudiant = 0;
                string libelle;

                if (x is Filiere) libelle = ((Filiere)x).NomFiliere;
                else if (x is Etudiant) { Etudiant e = (Etudiant)x; libelle = e.Prenom + " " + e.Nom; idEtudiant = e.IdEtudiant; }
                else if (x is Enseignant) { Enseignant e = (Enseignant)x; libelle = e.Prenom + " " + e.Nom; }
                else if (x is Module) libelle = ((Module)x).Intitule;
                else
                {
                    Inscription i = (Inscription)x;
                    idEtudiant = i.IdEtudiant;
                    libelle = Valeur(ctx, "IdEtudiant", i.IdEtudiant) + " → " + Valeur(ctx, "IdModule", i.IdModule) + " (" + i.AnneeUniversitaire + ")";
                }
                Journal.Operation(op.Action, op.Type, id, libelle, op.Details, idEtudiant);
            }
        }
    }
}
