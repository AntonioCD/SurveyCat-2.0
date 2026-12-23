using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveyCat.Backend.UnitsOfWork.Interfaces;
using SurveyCat.Shared.DTOs;

namespace SurveyCat.Backend.Controllers;

[Route("api/controles-calidad")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ControlesCalidadController : ControllerBase
{
    private readonly IControlesCalidadUnitOfWork _ccUnitOfWork;
    private readonly IUsersUnitOfWork _usersUnitOfWork;

    public ControlesCalidadController(
        IControlesCalidadUnitOfWork ccUnitOfWork,
        IUsersUnitOfWork usersUnitOfWork)
    {
        _ccUnitOfWork = ccUnitOfWork;
        _usersUnitOfWork = usersUnitOfWork;
    }

    private async Task<string?> GetCurrentUserIdAsync()
    {
        var userName = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(userName))
            return null;

        var user = await _usersUnitOfWork.GetUserAsync(userName);
        return user?.Id;
    }

    [HttpGet("bandeja-coordinador")]
    public async Task<IActionResult> GetBandejaCoordinadorAsync(
        [FromQuery] int? jornadaId,
        [FromQuery] int? estadoId,
        [FromQuery] string? tecnicoCCId,
        [FromQuery] string? codEncuesta,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _ccUnitOfWork.GetBandejaCoordinadorAsync(
            jornadaId, estadoId, tecnicoCCId, codEncuesta, page, pageSize);
        return Ok(result);
    }

    [HttpGet("carga-tecnicos")]
    public async Task<IActionResult> GetCargaTecnicosAsync([FromQuery] int? jornadaId)
    {
        var result = await _ccUnitOfWork.GetCargaTecnicosAsync(jornadaId);
        return Ok(result);
    }

    [HttpPost("asignar-lote")]
    public async Task<IActionResult> AsignarLoteAsync([FromBody] AsignarLoteCCRequestDto request)
    {
        var userId = await GetCurrentUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var asignadas = await _ccUnitOfWork.AsignarLoteAsync(request, userId);
        return Ok(new { Asignadas = asignadas });
    }

    [HttpGet("mis-fichas")]
    public async Task<IActionResult> GetMisFichasAsync(
        [FromQuery] int? jornadaId,
        [FromQuery] int? estadoId,
        [FromQuery] string? tecnicoCCId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized();

        var targetUserId = string.IsNullOrWhiteSpace(tecnicoCCId) ? currentUserId : tecnicoCCId;
        var result = await _ccUnitOfWork.GetMisFichasAsync(targetUserId, jornadaId, estadoId, page, pageSize);
        return Ok(result);
    }

    [HttpGet("ficha/{fichaId:long}/detalle")]
    public async Task<IActionResult> GetDetalleFichaCCAsync(long fichaId)
    {
        var detalle = await _ccUnitOfWork.GetDetalleFichaCCAsync(fichaId);
        if (detalle == null)
            return NotFound();

        return Ok(detalle);
    }

    [HttpPost("dictamen")]
    public async Task<IActionResult> RegistrarDictamenAsync([FromBody] RegistrarDictamenCCDto dto)
    {
        var userId = await GetCurrentUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var response = await _ccUnitOfWork.RegistrarDictamenAsync(dto, userId);
        if (!response.WasSuccess)
            return BadRequest(response.Message);

        return Ok(response.Result);
    }

    [HttpPost("resolver-observaciones")]
    public async Task<IActionResult> ResolverObservacionesAsync([FromBody] ResolverObservacionesCCDto dto)
    {
        var userId = await GetCurrentUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var response = await _ccUnitOfWork.ResolverObservacionesAsync(dto, userId);
        if (!response.WasSuccess)
            return BadRequest(response.Message);

        return Ok(response.Result);
    }

    [HttpPut("observaciones")] 
    public async Task<IActionResult> EditarObservacionAsync([FromBody] EditarObservacionCCDto dto)
    {
        var userId = await GetCurrentUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var response = await _ccUnitOfWork.EditarObservacionAsync(dto, userId);
        if (!response.WasSuccess)
            return BadRequest(response.Message);

        return Ok(response.Result);
    }
}