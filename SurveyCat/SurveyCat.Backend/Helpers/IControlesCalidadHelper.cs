using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.Helpers;

public class EstadosCCIds
{
    public int Enviado { get; init; }
    public int EnControlCalidad { get; init; }
    public int EnCorreccion { get; init; }
    public int Aprobado { get; init; }
}

public interface IControlesCalidadHelper
{
    Task<EstadosCCIds> ObtenerEstadosAsync();

    bool PermiteReenvio(int estadoActualId, EstadosCCIds estados);

    Task<ActionResponse<bool>> ValidarReenvioAsync(int estadoActualId);
}