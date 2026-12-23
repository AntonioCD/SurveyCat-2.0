using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;

namespace SurveyCat.Shared.DTOs;

public class FichaBandejaCCDto
{
    public long FichaId { get; set; }
    public string CodEncuesta { get; set; } = null!;
    public int JornadaId { get; set; }
    public string? CodJornada { get; set; }
    public int EstadoId { get; set; }
    public string? EstadoNombre { get; set; }
    public string? TecnicoCCId { get; set; }
    public string? TecnicoCCNombre { get; set; }
    public DateTime? FechaAsignacionCC { get; set; }
    public DateTime? FechaUltimaRevisionCC { get; set; }
    public int ObservacionesPendientes { get; set; }
    public int NumeroRondaActual { get; set; }
}

public class CargaTecnicoCCDto
{
    public string TecnicoCCId { get; set; } = null!;
    public string TecnicoCCNombre { get; set; } = null!;
    public int Asignadas { get; set; }
    public int EnControlCalidad { get; set; }
    public int EnCorreccion { get; set; }
    public int Aprobadas { get; set; }
}

public class AsignarLoteCCRequestDto
{
    public string TecnicoCCId { get; set; } = null!;
    public List<long>? FichaIds { get; set; }
    public int? JornadaId { get; set; }
    public int? EstadoId { get; set; }
    public int? CantidadMaxima { get; set; }
    public bool PasarAEnControlCalidad { get; set; } = false;
}

public class CrearObservacionCCDto
{
    public string? Seccion { get; set; }
    public string? Campo { get; set; }
    public string Descripcion { get; set; } = null!;
}

public class RegistrarDictamenCCDto
{
    public long FichaId { get; set; }
    public ResultadoControlCalidad Resultado { get; set; }
    public string? ObservacionGeneral { get; set; }
    public List<CrearObservacionCCDto>? Observaciones { get; set; }
}

public class ResolverObservacionesCCDto
{
    public long FichaId { get; set; }
    public List<long>? ObservacionIds { get; set; }
    public bool Resuelta { get; set; } = true;
}

public class ObservacionCCItemDto
{
    public long Id { get; set; }
    public long FichaId { get; set; }
    public long? FichaControlCalidadId { get; set; }
    public string? Seccion { get; set; }
    public string? Campo { get; set; }
    public string Descripcion { get; set; } = null!;
    public bool Resuelta { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public string? NotaSubsanacion { get; set; }
    public DateTime? FechaSubsanacion { get; set; }
    public string? SubsanadaPorId { get; set; }
}

public class RondaCCItemDto
{
    public long Id { get; set; }
    public int NumeroRonda { get; set; }
    public string TecnicoCCId { get; set; } = null!;
    public string? TecnicoCCNombre { get; set; }
    public ResultadoControlCalidad Resultado { get; set; }
    public string? ObservacionGeneral { get; set; }
    public DateTime FechaRevision { get; set; }
}

public class DetalleFichaCCDto
{
    public long FichaId { get; set; }
    public Ficha? Ficha { get; set; }
    public string? TecnicoCCId { get; set; }
    public string? TecnicoCCNombre { get; set; }
    public DateTime? FechaAsignacionCC { get; set; }
    public DateTime? FechaUltimaRevisionCC { get; set; }
    public List<RondaCCItemDto> Rondas { get; set; } = new();
    public List<ObservacionCCItemDto> Observaciones { get; set; } = new();
}

public class EditarObservacionCCDto
{
    public long FichaId { get; set; }
    public long ObservacionId { get; set; }
    public string? Seccion { get; set; }
    public string? Campo { get; set; }
    public string Descripcion { get; set; } = string.Empty;
}