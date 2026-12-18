using Microsoft.EntityFrameworkCore;
using SurveyCat.Backend.Data;
using SurveyCat.Shared.Responses;

namespace SurveyCat.Backend.Helpers;

public class ControlesCalidadHelper : IControlesCalidadHelper
{
    private readonly DataContext _context;

    public ControlesCalidadHelper(DataContext context)
    {
        _context = context;
    }

    public async Task<EstadosCCIds> ObtenerEstadosAsync()
    {
        var estados = await _context.Diccionarios
            .AsNoTracking()
            .Where(d => d.Activo && d.Catalogo == "EstadoEncuesta")
            .Select(d => new { d.Id, d.Nombre })
            .ToListAsync();

        int enviado = estados.FirstOrDefault(x => x.Nombre.Equals("Enviado", StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
        int enCc = estados.FirstOrDefault(x => x.Nombre.Equals("En Control de Calidad", StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
        int enCorr = estados.FirstOrDefault(x => x.Nombre.Equals("En Corrección", StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
        int aprobado = estados.FirstOrDefault(x => x.Nombre.Equals("Aprobado", StringComparison.OrdinalIgnoreCase))?.Id ?? 0;

        if (enviado == 0 || enCc == 0 || enCorr == 0 || aprobado == 0)
        {
            throw new InvalidOperationException("No se encontraron todos los estados requeridos de Control de Calidad en Diccionario (EstadoEncuesta).");
        }

        return new EstadosCCIds
        {
            Enviado = enviado,
            EnControlCalidad = enCc,
            EnCorreccion = enCorr,
            Aprobado = aprobado
        };
    }

    public bool PermiteReenvio(int estadoActualId, EstadosCCIds estados)
    {
        // Mientras siga en "Enviado" (sin haber pasado a En Control de Calidad ni Aprobado) puede reenviar
        return estadoActualId == estados.Enviado;
    }

    public async Task<ActionResponse<bool>> ValidarReenvioAsync(int estadoActualId)
    {
        var estados = await ObtenerEstadosAsync();

        if (estadoActualId == estados.EnControlCalidad)
        {
            return new ActionResponse<bool>
            {
                WasSuccess = false,
                Message = "La ficha se encuentra En Control de Calidad y no admite reenvíos mientras está en revisión."
            };
        }

        if (estadoActualId == estados.Aprobado)
        {
            return new ActionResponse<bool>
            {
                WasSuccess = false,
                Message = "La ficha ya fue Aprobada por Control de Calidad y está bloqueada contra reenvíos."
            };
        }

        return new ActionResponse<bool> { WasSuccess = true, Result = true };
    }
}