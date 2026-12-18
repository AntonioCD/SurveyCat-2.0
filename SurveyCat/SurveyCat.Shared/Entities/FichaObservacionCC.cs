using System.ComponentModel.DataAnnotations;

namespace SurveyCat.Shared.Entities
{
    public class FichaObservacionCC
    {
        public long Id { get; set; }

        public long FichaId { get; set; }
        public Ficha? Ficha { get; set; }

        public long? FichaControlCalidadId { get; set; }
        public FichaControlCalidad? FichaControlCalidad { get; set; }

        [MaxLength(100, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string? Seccion { get; set; }

        [MaxLength(100, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string? Campo { get; set; }

        [Required(ErrorMessage = "El campo {0} es obligatorio.")]
        [MaxLength(1000, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string Descripcion { get; set; } = null!;

        public bool Resuelta { get; set; } = false;

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime? FechaResolucion { get; set; }

        public string? ResueltaPorId { get; set; }

        [MaxLength(1000, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string? NotaSubsanacion { get; set; }

        public DateTime? FechaSubsanacion { get; set; }

        public string? SubsanadaPorId { get; set; }
    }
}