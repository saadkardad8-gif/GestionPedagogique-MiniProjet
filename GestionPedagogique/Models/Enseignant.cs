using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionPedagogique.Models
{
    /// <summary>Un enseignant du département (table ENSEIGNANT).</summary>
    [Table("ENSEIGNANT")]
    public class Enseignant
    {
        [Key]
        public int IdEnseignant { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(60, ErrorMessage = "Le nom ne peut pas dépasser 60 caractères.")]
        public string Nom { get; set; }

        [Display(Name = "Prénom")]
        [Required(ErrorMessage = "Le prénom est obligatoire.")]
        [StringLength(60, ErrorMessage = "Le prénom ne peut pas dépasser 60 caractères.")]
        public string Prenom { get; set; }

        [Display(Name = "Adresse e-mail")]
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide (exemple : nom@domaine.ma).")]
        [StringLength(150, ErrorMessage = "L'adresse e-mail ne peut pas dépasser 150 caractères.")]
        public string Email { get; set; }

        // Relation 1–N : un enseignant peut être responsable de plusieurs modules.
        public virtual ICollection<Module> Modules { get; set; }

        [NotMapped]
        public string NomComplet
        {
            get { return Prenom + " " + Nom; }
        }

        /// <summary>Initiales affichées dans l'avatar (non stocké en base).</summary>
        [NotMapped]
        public string Initiales
        {
            get
            {
                string p = string.IsNullOrEmpty(Prenom) ? "" : Prenom.Substring(0, 1);
                string n = string.IsNullOrEmpty(Nom) ? "" : Nom.Substring(0, 1);
                return (p + n).ToUpper();
            }
        }
    }
}
