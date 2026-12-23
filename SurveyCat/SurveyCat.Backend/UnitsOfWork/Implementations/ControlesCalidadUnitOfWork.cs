using SurveyCat.Backend.Repositories.Interfaces;
using SurveyCat.Backend.UnitsOfWork.Interfaces;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.UnitsOfWork.Implementations;

public class ControlesCalidadUnitOfWork : IControlesCalidadUnitOfWork
{
    private readonly IControlesCalidadRepository _ccRepository;

    public ControlesCalidadUnitOfWork(IControlesCalidadRepository ccRepository)
    {
        _ccRepository = ccRepository;
    }

    public Task<IEnumerable<FichaBandejaCCDto>> GetBandejaCoordinadorAsync(
        int? jornadaId,
        int? estadoId,
        string? tecnicoCCId,
        string? codEncuesta,
        int page,
        int pageSize) =>
        _ccRepository.GetBandejaCoordinadorAsync(jornadaId, estadoId, tecnicoCCId, codEncuesta, page, pageSize);

    public Task<IEnumerable<CargaTecnicoCCDto>> GetCargaTecnicosAsync(int? jornadaId) =>
        _ccRepository.GetCargaTecnicosAsync(jornadaId);

    public Task<int> AsignarLoteAsync(AsignarLoteCCRequestDto request, string asignadoPorId) =>
        _ccRepository.AsignarLoteAsync(request, asignadoPorId);

    public Task<IEnumerable<FichaBandejaCCDto>> GetMisFichasAsync(
        string tecnicoCCId,
        int? jornadaId,
        int? estadoId,
        int page,
        int pageSize) =>
        _ccRepository.GetMisFichasAsync(tecnicoCCId, jornadaId, estadoId, page, pageSize);

    public Task<DetalleFichaCCDto?> GetDetalleFichaCCAsync(long fichaId) =>
        _ccRepository.GetDetalleFichaCCAsync(fichaId);

    public Task<ActionResponse<DetalleFichaCCDto>> RegistrarDictamenAsync(RegistrarDictamenCCDto dto, string tecnicoCCId) =>
        _ccRepository.RegistrarDictamenAsync(dto, tecnicoCCId);

    public Task<ActionResponse<int>> ResolverObservacionesAsync(ResolverObservacionesCCDto dto, string usuarioId) =>
        _ccRepository.ResolverObservacionesAsync(dto, usuarioId);

    public Task<ActionResponse<ObservacionCCItemDto>> EditarObservacionAsync(EditarObservacionCCDto dto, string usuarioId) =>
        _ccRepository.EditarObservacionAsync(dto, usuarioId);
}