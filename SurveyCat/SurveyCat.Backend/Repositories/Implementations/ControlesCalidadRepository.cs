using Microsoft.EntityFrameworkCore;
using SurveyCat.Backend.Data;
using SurveyCat.Backend.Helpers;
using SurveyCat.Backend.Repositories.Interfaces;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;
using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.Repositories.Implementations;

public class ControlesCalidadRepository : IControlesCalidadRepository
{
    private readonly DataContext _context;
    private readonly IControlesCalidadHelper _ccHelper;

    public ControlesCalidadRepository(DataContext context, IControlesCalidadHelper ccHelper)
    {
        _context = context;
        _ccHelper = ccHelper;
    }

    public async Task<IEnumerable<FichaBandejaCCDto>> GetBandejaCoordinadorAsync(
        int? jornadaId,
        int? estadoId,
        string? tecnicoCCId,
        string? codEncuesta,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 200);

        var query = _context.Fichas
            .AsNoTracking()
            .AsQueryable();

        if (jornadaId.HasValue && jornadaId.Value > 0)
            query = query.Where(f => f.JornadaId == jornadaId.Value);

        if (estadoId.HasValue && estadoId.Value > 0)
            query = query.Where(f => f.EstadoId == estadoId.Value);

        if (!string.IsNullOrWhiteSpace(tecnicoCCId))
        {
            if (tecnicoCCId.Equals("sin-asignar", StringComparison.OrdinalIgnoreCase))
                query = query.Where(f => f.TecnicoControlCalidadId == null);
            else
                query = query.Where(f => f.TecnicoControlCalidadId == tecnicoCCId);
        }

        if (!string.IsNullOrWhiteSpace(codEncuesta))
        {
            var term = codEncuesta.Trim();
            query = query.Where(f => f.CodEncuesta.Contains(term));
        }

        return await query
            .OrderByDescending(f => f.FechaAsignacionCC ?? f.FechaUltimaRevisionCC ?? DateTime.MinValue)
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FichaBandejaCCDto
            {
                FichaId = f.Id,
                CodEncuesta = f.CodEncuesta,
                JornadaId = f.JornadaId,
                CodJornada = f.Jornada != null ? f.Jornada.CodJornada : null,
                EstadoId = f.EstadoId,
                EstadoNombre = f.Estado != null ? f.Estado.Nombre : null,
                TecnicoCCId = f.TecnicoControlCalidadId,
                TecnicoCCNombre = f.TecnicoControlCalidad != null
                    ? (f.TecnicoControlCalidad.PersonalEncuesta!.Persona!.NombreCompleto ?? f.TecnicoControlCalidad.UserName)
                    : null,
                FechaAsignacionCC = f.FechaAsignacionCC,
                FechaUltimaRevisionCC = f.FechaUltimaRevisionCC,
                ObservacionesPendientes = f.ObservacionesControlCalidad != null
                    ? f.ObservacionesControlCalidad.Count(o => !o.Resuelta)
                    : 0,
                NumeroRondaActual = f.RevisionesControlCalidad != null && f.RevisionesControlCalidad.Any()
                    ? f.RevisionesControlCalidad.Max(r => r.NumeroRonda)
                    : 0
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<CargaTecnicoCCDto>> GetCargaTecnicosAsync(int? jornadaId)
    {
        var estados = await _ccHelper.ObtenerEstadosAsync();

        var query = _context.Fichas
            .AsNoTracking()
            .Where(f => f.TecnicoControlCalidadId != null);

        if (jornadaId.HasValue && jornadaId.Value > 0)
            query = query.Where(f => f.JornadaId == jornadaId.Value);

        var agrupado = await query
            .GroupBy(f => new
            {
                f.TecnicoControlCalidadId,
                Nombre = f.TecnicoControlCalidad != null
                    ? (f.TecnicoControlCalidad.PersonalEncuesta!.Persona!.NombreCompleto ?? f.TecnicoControlCalidad.UserName ?? f.TecnicoControlCalidadId!)
                    : f.TecnicoControlCalidadId!
            })
            .Select(g => new CargaTecnicoCCDto
            {
                TecnicoCCId = g.Key.TecnicoControlCalidadId!,
                TecnicoCCNombre = g.Key.Nombre,
                Asignadas = g.Count(x => x.EstadoId == estados.Enviado),
                EnControlCalidad = g.Count(x => x.EstadoId == estados.EnControlCalidad),
                EnCorreccion = g.Count(x => x.EstadoId == estados.EnCorreccion),
                Aprobadas = g.Count(x => x.EstadoId == estados.Aprobado)
            })
            .OrderBy(x => x.TecnicoCCNombre)
            .ToListAsync();

        return agrupado;
    }

    public async Task<int> AsignarLoteAsync(AsignarLoteCCRequestDto request, string asignadoPorId)
    {
        if (string.IsNullOrWhiteSpace(request.TecnicoCCId))
            return 0;

        var estados = await _ccHelper.ObtenerEstadosAsync();
        var ahora = DateTime.UtcNow;

        IQueryable<Ficha> query = _context.Fichas
            .Where(f => f.EstadoId != estados.Aprobado);

        if (request.FichaIds is { Count: > 0 })
        {
            var idsValidos = request.FichaIds.Distinct().ToList();
            query = query.Where(f => idsValidos.Contains(f.Id));
        }
        else
        {
            if (request.JornadaId.HasValue && request.JornadaId.Value > 0)
                query = query.Where(f => f.JornadaId == request.JornadaId.Value);

            if (request.EstadoId.HasValue && request.EstadoId.Value > 0)
            {
                if (request.EstadoId.Value == estados.Aprobado)
                    return 0;

                query = query.Where(f => f.EstadoId == request.EstadoId.Value);
            }
            else
            {
                query = query.Where(f => f.EstadoId == estados.Enviado && f.TecnicoControlCalidadId == null);
            }

            if (request.CantidadMaxima.HasValue && request.CantidadMaxima.Value > 0)
                query = query.OrderBy(f => f.Id).Take(request.CantidadMaxima.Value);
        }

        var fichas = await query.ToListAsync();
        var actualizadas = 0;

        foreach (var ficha in fichas)
        {
            if (ficha.EstadoId == estados.Aprobado)
                continue;

            ficha.TecnicoControlCalidadId = request.TecnicoCCId;
            ficha.AsignadoPorId = asignadoPorId;
            ficha.FechaAsignacionCC = ahora;

            if (request.PasarAEnControlCalidad)
                ficha.EstadoId = estados.EnControlCalidad;

            actualizadas++;
        }

        if (actualizadas == 0)
            return 0;

        await _context.SaveChangesAsync();
        return actualizadas;
    }

    public async Task<IEnumerable<FichaBandejaCCDto>> GetMisFichasAsync(
        string tecnicoCCId,
        int? jornadaId,
        int? estadoId,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 200);

        var query = _context.Fichas
            .AsNoTracking()
            .Where(f => f.TecnicoControlCalidadId == tecnicoCCId);

        if (jornadaId.HasValue && jornadaId.Value > 0)
            query = query.Where(f => f.JornadaId == jornadaId.Value);

        if (estadoId.HasValue && estadoId.Value > 0)
            query = query.Where(f => f.EstadoId == estadoId.Value);

        return await query
            .OrderByDescending(f => f.FechaAsignacionCC ?? DateTime.MinValue)
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FichaBandejaCCDto
            {
                FichaId = f.Id,
                CodEncuesta = f.CodEncuesta,
                JornadaId = f.JornadaId,
                CodJornada = f.Jornada != null ? f.Jornada.CodJornada : null,
                EstadoId = f.EstadoId,
                EstadoNombre = f.Estado != null ? f.Estado.Nombre : null,
                TecnicoCCId = f.TecnicoControlCalidadId,
                TecnicoCCNombre = f.TecnicoControlCalidad != null
                    ? (f.TecnicoControlCalidad.PersonalEncuesta!.Persona!.NombreCompleto ?? f.TecnicoControlCalidad.UserName)
                    : null,
                FechaAsignacionCC = f.FechaAsignacionCC,
                FechaUltimaRevisionCC = f.FechaUltimaRevisionCC,
                ObservacionesPendientes = f.ObservacionesControlCalidad != null
                    ? f.ObservacionesControlCalidad.Count(o => !o.Resuelta)
                    : 0,
                NumeroRondaActual = f.RevisionesControlCalidad != null && f.RevisionesControlCalidad.Any()
                    ? f.RevisionesControlCalidad.Max(r => r.NumeroRonda)
                    : 0
            })
            .ToListAsync();
    }

    public async Task<DetalleFichaCCDto?> GetDetalleFichaCCAsync(long fichaId)
    {
        var ficha = await _context.Fichas
            .AsNoTracking()
            .AsSplitQuery()
            .Include(f => f.Jornada)
            .Include(f => f.Estado)
            .Include(f => f.Municipio!).ThenInclude(m => m.Departamento)
            .Include(f => f.BarrioComarca)
            .Include(f => f.Caserio)
            .Include(f => f.UnidadMedida)
            .Include(f => f.OrigenTierra)
            .Include(f => f.ServidumbreAgua)
            .Include(f => f.ServidumbrePase)
            .Include(f => f.ServidumbreOtra)
            .Include(f => f.Informante)
            .Include(f => f.RelacionInformanteParcela)
            .Include(f => f.RelacionInformantePropietario)
            .Include(f => f.Encuestador!).ThenInclude(p => p.Persona)
            .Include(f => f.TecnicoCatastral!).ThenInclude(p => p.Persona)
            .Include(f => f.Coordinador!).ThenInclude(p => p.Persona)
            .Include(f => f.TecnicoControlCalidad!).ThenInclude(p => p.PersonalEncuesta!).ThenInclude(pe => pe.Persona)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.Municipio!).ThenInclude(mu => mu.Departamento)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.BarrioComarca)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.Caserio)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.EstadoCivil)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.Profesion)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Persona!).ThenInclude(pe => pe.TipoPersonaJuridica)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.Documento)
            .Include(f => f.Propietarios!).ThenInclude(pr => pr.UnidadMedida)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Persona!).ThenInclude(pe => pe.Municipio!).ThenInclude(mu => mu.Departamento)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Persona!).ThenInclude(pe => pe.BarrioComarca)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Persona!).ThenInclude(pe => pe.Caserio)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Persona!).ThenInclude(pe => pe.EstadoCivil)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Persona!).ThenInclude(pe => pe.Profesion)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.TipoOcupante)
            .Include(f => f.Ocupantes!).ThenInclude(o => o.Parentesco)
            .Include(f => f.Conflictos!).ThenInclude(c => c.TipoConflicto)
            .Include(f => f.Conflictos!).ThenInclude(c => c.ViaGestion)
            .Include(f => f.DocumentosAnexos!).ThenInclude(d => d.Documento)
            .Include(f => f.DocumentosAnexos!).ThenInclude(d => d.Adjuntos)
            .Include(f => f.RevisionesControlCalidad!).ThenInclude(r => r.TecnicoCC!).ThenInclude(u => u.PersonalEncuesta!).ThenInclude(pe => pe.Persona)
            .Include(f => f.ObservacionesControlCalidad)
            .FirstOrDefaultAsync(f => f.Id == fichaId);

        if (ficha == null)
            return null;

        return new DetalleFichaCCDto
        {
            FichaId = ficha.Id,
            Ficha = ficha,
            TecnicoCCId = ficha.TecnicoControlCalidadId,
            TecnicoCCNombre = ficha.TecnicoControlCalidad != null
                ? (ficha.TecnicoControlCalidad.PersonalEncuesta?.Persona?.NombreCompleto ?? ficha.TecnicoControlCalidad.UserName)
                : null,
            FechaAsignacionCC = ficha.FechaAsignacionCC,
            FechaUltimaRevisionCC = ficha.FechaUltimaRevisionCC,
            Rondas = ficha.RevisionesControlCalidad != null
                ? ficha.RevisionesControlCalidad
                    .OrderByDescending(r => r.NumeroRonda)
                    .Select(r => new RondaCCItemDto
                    {
                        Id = r.Id,
                        NumeroRonda = r.NumeroRonda,
                        TecnicoCCId = r.TecnicoCCId,
                        TecnicoCCNombre = r.TecnicoCC != null
                            ? (r.TecnicoCC.PersonalEncuesta?.Persona?.NombreCompleto ?? r.TecnicoCC.UserName)
                            : null,
                        Resultado = r.Resultado,
                        ObservacionGeneral = r.ObservacionGeneral,
                        FechaRevision = r.FechaRevision
                    })
                    .ToList()
                : new List<RondaCCItemDto>(),
            Observaciones = ficha.ObservacionesControlCalidad != null
                ? ficha.ObservacionesControlCalidad
                    .OrderBy(o => o.Resuelta)
                    .ThenByDescending(o => o.FechaCreacion)
                    .Select(o => new ObservacionCCItemDto
                    {
                        Id = o.Id,
                        FichaId = o.FichaId,
                        FichaControlCalidadId = o.FichaControlCalidadId,
                        Seccion = o.Seccion,
                        Campo = o.Campo,
                        Descripcion = o.Descripcion,
                        NotaSubsanacion = o.NotaSubsanacion,
                        FechaSubsanacion = o.FechaSubsanacion,
                        Resuelta = o.Resuelta,
                        FechaCreacion = o.FechaCreacion,
                        FechaResolucion = o.FechaResolucion
                    })
                    .ToList()
                : new List<ObservacionCCItemDto>()
        };
    }

    public async Task<ActionResponse<DetalleFichaCCDto>> RegistrarDictamenAsync(RegistrarDictamenCCDto dto, string tecnicoCCId)
    {
        var ficha = await _context.Fichas
            .Include(f => f.ObservacionesControlCalidad)
            .FirstOrDefaultAsync(f => f.Id == dto.FichaId);

        if (ficha == null)
        {
            return new ActionResponse<DetalleFichaCCDto>
            {
                WasSuccess = false,
                Message = "La ficha indicada no existe."
            };
        }

        var observacionesValidas = (dto.Observaciones ?? new List<CrearObservacionCCDto>())
            .Where(o => !string.IsNullOrWhiteSpace(o.Descripcion))
            .ToList();

        if (dto.Resultado == ResultadoControlCalidad.Observado &&
            observacionesValidas.Count == 0 &&
            string.IsNullOrWhiteSpace(dto.ObservacionGeneral))
        {
            return new ActionResponse<DetalleFichaCCDto>
            {
                WasSuccess = false,
                Message = "Para observar una ficha debes registrar al menos una observación o una observación general."
            };
        }

        if (dto.Resultado == ResultadoControlCalidad.Aprobado)
        {
            var pendientesCount = ficha.ObservacionesControlCalidad?.Count(o => !o.Resuelta) ?? 0;
            if (pendientesCount > 0)
            {
                return new ActionResponse<DetalleFichaCCDto>
                {
                    WasSuccess = false,
                    Message = $"No se puede aprobar la ficha: aún hay {pendientesCount} observación(es) pendientes de resolver."
                };
            }
        }

        var estados = await _ccHelper.ObtenerEstadosAsync();
        var ahora = DateTime.UtcNow;

        var ultimaRonda = await _context.FichasControlCalidad
            .Where(r => r.FichaId == ficha.Id)
            .MaxAsync(r => (int?)r.NumeroRonda) ?? 0;

        var ronda = new FichaControlCalidad
        {
            FichaId = ficha.Id,
            NumeroRonda = ultimaRonda + 1,
            TecnicoCCId = tecnicoCCId,
            Resultado = dto.Resultado,
            ObservacionGeneral = dto.ObservacionGeneral?.Trim(),
            FechaRevision = ahora
        };

        _context.FichasControlCalidad.Add(ronda);
        await _context.SaveChangesAsync();

        if (dto.Resultado == ResultadoControlCalidad.Observado)
        {
            foreach (var obs in observacionesValidas)
            {
                _context.FichasObservacionesCC.Add(new FichaObservacionCC
                {
                    FichaId = ficha.Id,
                    FichaControlCalidadId = ronda.Id,
                    Seccion = obs.Seccion?.Trim(),
                    Campo = obs.Campo?.Trim(),
                    Descripcion = obs.Descripcion.Trim(),
                    Resuelta = false,
                    FechaCreacion = ahora
                });
            }

            ficha.EstadoId = estados.EnCorreccion;
        }
        else if (dto.Resultado == ResultadoControlCalidad.Aprobado)
        {
            ficha.EstadoId = estados.Aprobado;
        }

        ficha.TecnicoControlCalidadId ??= tecnicoCCId;
        ficha.FechaUltimaRevisionCC = ahora;

        await _context.SaveChangesAsync();

        var detalleActualizado = await GetDetalleFichaCCAsync(ficha.Id);
        return new ActionResponse<DetalleFichaCCDto>
        {
            WasSuccess = true,
            Result = detalleActualizado
        };
    }

    public async Task<ActionResponse<int>> ResolverObservacionesAsync(ResolverObservacionesCCDto dto, string usuarioId)
    {
        var query = _context.FichasObservacionesCC
            .Where(o => o.FichaId == dto.FichaId);

        if (dto.ObservacionIds is { Count: > 0 })
            query = query.Where(o => dto.ObservacionIds.Contains(o.Id));
        else
            query = query.Where(o => !o.Resuelta);

        var objetivos = await query.ToListAsync();
        var ahora = DateTime.UtcNow;

        foreach (var obs in objetivos)
        {
            obs.Resuelta = dto.Resuelta;
            if (dto.Resuelta)
            {
                obs.FechaResolucion = ahora;
                obs.ResueltaPorId = usuarioId;
            }
            else
            {
                obs.FechaResolucion = null;
                obs.ResueltaPorId = null;
            }
        }

        await _context.SaveChangesAsync();

        return new ActionResponse<int>
        {
            WasSuccess = true,
            Result = objetivos.Count
        };
    }

    public async Task<ActionResponse<ObservacionCCItemDto>> EditarObservacionAsync(EditarObservacionCCDto dto, string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(dto.Descripcion))
        {
            return new ActionResponse<ObservacionCCItemDto>
            {
                WasSuccess = false,
                Message = "El detalle de la observación es obligatorio."
            };
        }

        var estados = await _ccHelper.ObtenerEstadosAsync();

        var obs = await _context.FichasObservacionesCC
            .Include(o => o.Ficha)
            .FirstOrDefaultAsync(o => o.Id == dto.ObservacionId && o.FichaId == dto.FichaId);

        if (obs == null)
        {
            return new ActionResponse<ObservacionCCItemDto>
            {
                WasSuccess = false,
                Message = "La observación indicada no existe para esta ficha."
            };
        }

        if (obs.Ficha?.EstadoId == estados.Aprobado)
        {
            return new ActionResponse<ObservacionCCItemDto>
            {
                WasSuccess = false,
                Message = "La ficha ya está aprobada y no permite editar observaciones."
            };
        }

        obs.Seccion = string.IsNullOrWhiteSpace(dto.Seccion) ? null : dto.Seccion.Trim();
        obs.Campo = string.IsNullOrWhiteSpace(dto.Campo) ? null : dto.Campo.Trim();
        obs.Descripcion = dto.Descripcion.Trim();

        await _context.SaveChangesAsync();

        return new ActionResponse<ObservacionCCItemDto>
        {
            WasSuccess = true,
            Result = new ObservacionCCItemDto
            {
                Id = obs.Id,
                FichaId = obs.FichaId,
                FichaControlCalidadId = obs.FichaControlCalidadId,
                Seccion = obs.Seccion,
                Campo = obs.Campo,
                Descripcion = obs.Descripcion,
                Resuelta = obs.Resuelta,
                FechaCreacion = obs.FechaCreacion,
                FechaResolucion = obs.FechaResolucion,
                NotaSubsanacion = obs.NotaSubsanacion,
                FechaSubsanacion = obs.FechaSubsanacion,
                SubsanadaPorId = obs.SubsanadaPorId
            }
        };
    }
}