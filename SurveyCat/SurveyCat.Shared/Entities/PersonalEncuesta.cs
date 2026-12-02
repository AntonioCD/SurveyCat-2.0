using SurveyCat.Shared.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SurveyCat.Shared.Entities
{
    public class PersonalEncuesta
    {
        public int Id { get; set; }

        [Display(Name = "Persona")]
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione una Persona.")]
        public long PersonaId { get; set; }

        public Persona? Persona { get; set; }

        [Display(Name = "Usuario")]
        [MaxLength(450, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string? UserId { get; set; }

        public User? User { get; set; }

        [Display(Name = "Código")]
        [Required(ErrorMessage = "El campo {0} es obligatorio.")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "El campo {0} debe tener exactamente {1} dígitos.")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "El campo {0} solo debe contener números (3 dígitos).")]
        public string Codigo { get; set; } = null!;

        [Display(Name = "Brigada")]
        [Required(ErrorMessage = "El campo {0} es obligatorio.")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "El campo {0} debe tener exactamente {1} dígitos.")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "El campo {0} solo debe contener números (3 dígitos).")]
        public string Brigada { get; set; } = null!;

        [Display(Name = "Rol")]
        [Range(0, int.MaxValue, ErrorMessage = "Seleccione el Tipo de Rol.")]
        public TipoRol TipoRol { get; set; }

        public ICollection<Ficha>? FichasEncuestador { get; set; }
        public ICollection<Ficha>? FichasCoordinador { get; set; }
        public ICollection<Ficha>? FichasTecnicoCatastral { get; set; }
    }
}