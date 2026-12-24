using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.ModelConfiguration.Conventions;
using GestionPedagogique.Services;

namespace GestionPedagogique.Models
{
    /// <summary>
    /// Le DbContext est le « pont » entre les classes C# et la base SQL Server.
    /// Chaque DbSet représente une table sur laquelle on peut faire des requêtes LINQ.
    /// </summary>
    public class DepartementContext : DbContext
    {
        // "DepartementContext" = nom de la chaîne de connexion dans Web.config.
        public DepartementContext() : base("name=DepartementContext")
        {
            // La base est créée par Database/01_creation_base.sql :
            // on demande à EF de ne jamais la créer ni la modifier lui-même.
            Database.SetInitializer<DepartementContext>(null);
        }

        public DbSet<Filiere> Filieres { get; set; }
        public DbSet<Etudiant> Etudiants { get; set; }
        public DbSet<Enseignant> Enseignants { get; set; }
        public DbSet<Module> Modules { get; set; }
        public DbSet<Inscription> Inscriptions { get; set; }

        /// <summary>
        /// Chaque enregistrement passe ici : on note dans le journal (fichier App_Data\journal.log) ce qui a été créé,
        /// modifié ou supprimé, puis on invalide les notifications calculées. Le journal ne doit jamais bloquer l'enregistrement.
        /// </summary>
        public override int SaveChanges()
        {
            List<JournalOperations.Operation> operations = null;
            try { operations = JournalOperations.Preparer(this); }
            catch { operations = null; }

            int resultat = base.SaveChanges();

            try { if (operations != null) JournalOperations.Ecrire(this, operations); }
            catch { }
            Notifications.Invalider();
            return resultat;
        }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            // Pas de suppression en cascade : supprimer une filière ne doit jamais
            // supprimer ses étudiants en silence (règle 7 : pas de données orphelines).
            modelBuilder.Conventions.Remove<OneToManyCascadeDeleteConvention>();
            base.OnModelCreating(modelBuilder);
        }
    }
}
