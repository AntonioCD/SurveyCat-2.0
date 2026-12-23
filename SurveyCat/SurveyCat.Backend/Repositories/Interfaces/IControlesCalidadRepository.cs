using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.Repositories.Interfaces;

public interface IControlesCalidadRepository
{
    Task<IEnumerable<FichaBandejaCCDto>> GetBandejaCoordinadorAsync(
        int? jornadaId,
        int? estadoId,
        string? tecnicoCCId,
        string? codEncuesta,
        int page,
        int pageSize);

    Task<IEnumerable<CargaTecnicoCCDto>> GetCargaTecnicosAsync(int? jornadaId);

    Task<int> AsignarLoteAsync(AsignarLoteCCRequestDto request, string asignadoPorId);

    Task<IEnumerable<FichaBandejaCCDto>> GetMisFichasAsync(
        string tecnicoCCId,
        int? jornadaId,
        int? estadoId,
        int page,
        int pageSize);

    Task<DetalleFichaCCDto?> GetDetalleFichaCCAsync(long fichaId);

    Task<ActionResponse<DetalleFichaCCDto>> RegistrarDictamenAsync(RegistrarDictamenCCDto dto, string tecnicoCCId);

    Task<ActionResponse<int>> ResolverObservacionesAsync(ResolverObservacionesCCDto dto, string usuarioId);

    Task<ActionResponse<ObservacionCCItemDto>> EditarObservacionAsync(EditarObservacionCCDto dto, string usuarioId);
}