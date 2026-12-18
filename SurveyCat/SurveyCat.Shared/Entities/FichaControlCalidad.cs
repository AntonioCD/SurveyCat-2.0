using System.ComponentModel.DataAnnotations;
using SurveyCat.Shared.Enums;

namespace SurveyCat.Shared.Entities
{
    public class FichaControlCalidad
    {
        public long Id { get; set; }

        public long FichaId { get; set; }
        public Ficha? Ficha { get; set; }

        public int NumeroRonda { get; set; } = 1;

        [Required]
        public string TecnicoCCId { get; set; } = null!;

        public User? TecnicoCC { get; set; }

        public ResultadoControlCalidad Resultado { get; set; }

        [MaxLength(1000, ErrorMessage = "El campo {0} no puede tener mas de {1} caracteres.")]
        public string? ObservacionGeneral { get; set; }

        public DateTime FechaRevision { get; set; } = DateTime.UtcNow;

        public ICollection<FichaObservacionCC>? Observaciones { get; set; }
    }
}