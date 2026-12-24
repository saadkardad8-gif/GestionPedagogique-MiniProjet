using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionPedagogique.Models
{
    /// <summary>Un module pris en charge par un enseignant responsable (table MODULE).</summary>
    [Table("MODULE")]
    public class Module
    {
        [Key]
        public int IdModule { get; set; }

        [Display(Name = "Intitulé")]
        [Required(ErrorMessage = "L'intitulé du module est obligatoire.")]
        [StringLength(150, ErrorMessage = "L'intitulé ne peut pas dépasser 150 caractères.")]
        public string Intitule { get; set; }

        // Règle 5 : le volume horaire doit être strictement positif.
        [Display(Name = "Volume horaire (heures)")]
        [Required(ErrorMessage = "Le volume horaire est obligatoire.")]
        [Range(1, 500, ErrorMessage = "Le volume horaire doit être un nombre d'heures entre 1 et 500.")]
        public int VolumeHoraire { get; set; }

        // Règle 2 : un module est associé à un enseignant responsable.
        [Display(Name = "Enseignant responsable")]
        [Required(ErrorMessage = "Choisissez un enseignant responsable.")]
        public int IdEnseignant { get; set; }

        [ForeignKey("IdEnseignant")]
        public virtual Enseignant Enseignant { get; set; }

        public virtual ICollection<Inscription> Inscriptions { get; set; }
    }
}
