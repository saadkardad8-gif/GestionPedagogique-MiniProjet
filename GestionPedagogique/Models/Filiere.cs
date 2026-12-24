using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionPedagogique.Models
{
    /// <summary>Une filière de formation (table FILIERE).</summary>
    [Table("FILIERE")]
    public class Filiere
    {
        [Key]
        public int IdFiliere { get; set; }

        [Display(Name = "Nom de la filière")]
        [Required(ErrorMessage = "Le nom de la filière est obligatoire.")]
        [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
        public string NomFiliere { get; set; }

        // Relation 1–N : une filière regroupe plusieurs étudiants.
        public virtual ICollection<Etudiant> Etudiants { get; set; }
    }
}
