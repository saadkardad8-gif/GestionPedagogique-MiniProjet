using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionPedagogique.Models
{
    /// <summary>
    /// Inscription d'un étudiant à un module pour une année universitaire (table INSCRIPTION).
    /// Cette table matérialise la relation N–N entre ETUDIANT et MODULE.
    /// </summary>
    [Table("INSCRIPTION")]
    public class Inscription
    {
        [Key]
        public int IdInscription { get; set; }

        [Display(Name = "Étudiant")]
        [Required(ErrorMessage = "Choisissez un étudiant.")]
        [Index("UX_Inscription", 1, IsUnique = true)] // documentation : l'unicité est créée par le script SQL
        public int IdEtudiant { get; set; }

        [Display(Name = "Module")]
        [Required(ErrorMessage = "Choisissez un module.")]
        [Index("UX_Inscription", 2, IsUnique = true)]
        public int IdModule { get; set; }

        [Display(Name = "Année universitaire")]
        [Required(ErrorMessage = "L'année universitaire est obligatoire.")]
        [StringLength(9)]
        [RegularExpression(@"^\d{4}-\d{4}$", ErrorMessage = "Saisissez l'année sous la forme 2026-2027.")]
        [Index("UX_Inscription", 3, IsUnique = true)]
        public string AnneeUniversitaire { get; set; }

        [ForeignKey("IdEtudiant")]
        public virtual Etudiant Etudiant { get; set; }

        [ForeignKey("IdModule")]
        public virtual Module Module { get; set; }
    }
}
