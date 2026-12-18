using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.EntityFrameworkCore;
using SurveyCat.Backend.Data;
using SurveyCat.Backend.Repositories.Interfaces;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Responses;
using System.IO;
using System.Text.RegularExpressions;

namespace SurveyCat.Backend.Repositories.Implementations;

public class CaseriosRepository : GenericRepository<Caserio>, ICaseriosRepository
{
    private readonly DataContext _context;

    public CaseriosRepository(DataContext context) : base(context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Caserio>> GetComboAsync()
    {
        return await _context.Caserios
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .ToListAsync();
    }

    public async Task<IEnumerable<Caserio>> GetComboAsync(int comarcaId)
    {
        return await _context.Caserios
            .AsNoTracking()
            .Where(c => c.ComarcaId == comarcaId)
            .OrderBy(c => c.Nombre)
            .ToListAsync();
    }

    public override async Task<ActionResponse<IEnumerable<Caserio>>> GetAsync(PaginationDTO pagination)
    {
        var queryable = _context.Caserios
            .AsNoTracking()
            .Include(c => c.TipoUnidad)
            .Where(x => x.ComarcaId == pagination.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Filter))
        {
            var filtro = pagination.Filter.Trim().ToLower();
            queryable = queryable.Where(x => x.Nombre.ToLower().Contains(filtro));
        }

        return new ActionResponse<IEnumerable<Caserio>>
        {
            WasSuccess = true,
            Result = await queryable
                .OrderBy(x => x.Nombre)
                .Paginate(pagination)
                .ToListAsync()
        };
    }

    public override async Task<ActionResponse<int>> GetTotalRecordsAsync(PaginationDTO pagination)
    {
        var queryable = _context.Caserios
            .AsNoTracking()
            .Where(x => x.ComarcaId == pagination.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Filter))
        {
            var filtro = pagination.Filter.Trim().ToLower();
            queryable = queryable.Where(x => x.Nombre.ToLower().Contains(filtro));
        }

        int count = await queryable.CountAsync();
        return new ActionResponse<int>
        {
            WasSuccess = true,
            Result = count
        };
    }
}