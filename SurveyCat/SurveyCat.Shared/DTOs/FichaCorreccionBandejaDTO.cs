using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SurveyCat.Shared.DTOs;

public class FichaCorreccionBandejaDTO
{
    public long FichaId { get; set; }
    public string CodEncuesta { get; set; } = string.Empty;
    public int EstadoId { get; set; }
    public string? EstadoNombre { get; set; }
    public int NumeroRondaCc { get; set; }
    public int PendientesCc { get; set; }
    public DateTime? FechaUltimaRevisionCc { get; set; }
}
