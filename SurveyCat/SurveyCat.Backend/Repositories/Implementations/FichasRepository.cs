using Microsoft.EntityFrameworkCore;
using SurveyCat.Backend.Data;
using SurveyCat.Backend.Repositories.Interfaces;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.Repositories.Implementations;

public class FichasRepository : GenericRepository<Ficha>, IFichasRepository
{
    private readonly DataContext _context;

    public FichasRepository(DataContext context) : base(context)
    {
        _context = context;
    }

    public override async Task<ActionResponse<IEnumerable<Ficha>>> GetAsync(PaginationDTO pagination)
    {
        var queryable = _context.Fichas
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Filter))
        {
            var filtro = pagination.Filter.Trim();
            queryable = queryable.Where(x => EF.Functions.Like(x.CodEncuesta, $"%{filtro}%"));
        }

        if (pagination.Id > 0)
        {
            queryable = queryable.Where(x => x.JornadaId == pagination.Id);
        }

        var items = await queryable
            .OrderBy(x => x.CodEncuesta)
            .Paginate(pagination)
            .Select(f => new Ficha
            {
                Id = f.Id,
                CodEncuesta = f.CodEncuesta,
                JornadaId = f.JornadaId,
                Jornada = f.Jornada == null ? null : new Jornada
                {
                    Id = f.Jornada.Id,
                    CodJornada = f.Jornada.CodJornada,
                    Nombre = f.Jornada.Nombre
                },
                MunicipioId = f.MunicipioId,
                Municipio = f.Municipio == null ? null : new Municipio
                {
                    Id = f.Municipio.Id,
                    Nombre = f.Municipio.Nombre
                },
                SectorId = f.SectorId,
                Sector = f.Sector == null ? null : new Sector
                {
                    Id = f.Sector.Id,
                    NumeroSector = f.Sector.NumeroSector
                },
                EstadoId = f.EstadoId,
                Estado = f.Estado == null ? null : new Diccionario
                {
                    Id = f.Estado.Id,
                    Nombre = f.Estado.Nombre
                },
                PropietariosNumber = f.Propietarios!.Count,
                OcupantesNumber = f.Ocupantes!.Count,
                ConflictosNumber = f.Conflictos!.Count,
                DocumentosAnexosNumber = f.DocumentosAnexos!.Count
            })
            .ToListAsync();

        return new ActionResponse<IEnumerable<Ficha>>
        {
            WasSuccess = true,
            Result = items
        };
    }

    public override async Task<ActionResponse<int>> GetTotalRecordsAsync(PaginationDTO pagination)
    {
        var queryable = _context.Fichas
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Filter))
        {
            var filtro = pagination.Filter.Trim();
            queryable = queryable.Where(x => EF.Functions.Like(x.CodEncuesta, $"%{filtro}%"));
        }

        if (pagination.Id > 0)
        {
            queryable = queryable.Where(x => x.JornadaId == pagination.Id);
        }

        int count = await queryable.CountAsync();
        return new ActionResponse<int>
        {
            WasSuccess = true,
            Result = count
        };
    }

    public async Task<ActionResponse<Ficha>> GetAsync(long id)
    {
        var ficha = await _context.Fichas
             .AsNoTracking()
             .Include(f => f.Jornada)
             .Include(f => f.Municipio).ThenInclude(m => m!.Departamento)
             .Include(f => f.Sector)
             .Include(m => m.BarrioComarca)
             .Include(c => c.Caserio!)
             .Include(f => f.Informante)
             .Include(f => f.Encuestador!)
             .ThenInclude(e => e.Persona)
             .Include(f => f.Coordinador!)
             .ThenInclude(c => c.Persona)
             .Include(f => f.TecnicoCatastral!)
             .ThenInclude(t => t.Persona)
             .Include(f => f.Estado)
             .Include(f => f.UnidadMedida)
             .Include(f => f.OrigenTierra)
             .Include(f => f.RelacionInformanteParcela)
             .Include(f => f.RelacionInformantePropietario)
             .Include(f => f.ServidumbreAgua)
             .Include(f => f.ServidumbrePase)
             .Include(f => f.ServidumbreOtra)
             .Include(f => f.Propietarios)
             .Include(f => f.Ocupantes)
             .Include(f => f.Conflictos!)
             .ThenInclude(c => c.TipoConflicto)
             .Include(f => f.DocumentosAnexos)
             .AsSplitQuery()
             .FirstOrDefaultAsync(m => m.Id == id);

        if (ficha == null)
        {
            return new ActionResponse<Ficha>
            {
                WasSuccess = false,
                Message = "Ficha no existe"
            };
        }

        return new ActionResponse<Ficha>
        {
            WasSuccess = true,
            Result = ficha
        };
    }

    public async Task<ActionResponse<Ficha>> DeleteByLongAsync(long id)
    {
        var ficha = await _context.Fichas
            .FirstOrDefaultAsync(m => m.Id == id);

        if (ficha == null)
        {
            return new ActionResponse<Ficha>
            {
                WasSuccess = false,
                Message = "Ficha no encontrada"
            };
        }

        try
        {
            _context.Fichas.Remove(ficha);
            await _context.SaveChangesAsync();

            return new ActionResponse<Ficha>
            {
                WasSuccess = true,
            };
        }
        catch
        {
            return new ActionResponse<Ficha>
            {
                WasSuccess = false,
                Message = "No se puede borrar, porque tiene registros relacionados"
            };
        }
    }
}