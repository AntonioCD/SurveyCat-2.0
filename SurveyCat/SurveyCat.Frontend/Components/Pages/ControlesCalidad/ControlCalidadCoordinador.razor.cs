using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Constants;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;

namespace SurveyCat.Frontend.Components.Pages.ControlesCalidad;

public partial class ControlCalidadCoordinador
{
    private const string BaseApiUrl = "/api/controles-calidad";

    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private List<FichaBandejaCCDto> fichas = new();
    private HashSet<FichaBandejaCCDto> seleccionadas = new();
    private List<CargaTecnicoCCDto> cargaTecnicos = new();
    private List<Jornada> jornadas = new();
    private List<Diccionario> estadosEncuesta = new();
    private List<UsuarioComboDTO> tecnicosCC = new();

    private int? filtroJornadaId;
    private int? filtroEstadoId;
    private string? filtroTecnicoCCId;
    private string? filtroCodEncuesta;

    private string tecnicoDestinoId = string.Empty;
    private int? cantidadLote = 25;
    private readonly bool pasarAEnControlCalidad = true;

    private int pagina = 1;
    private const int pageSize = 25;
    private bool cargando = true;
    private bool asignando = false;

    private int seleccionadasAsignablesCount => seleccionadas.Count(x => !EstaAprobada(x));

    protected override async Task OnInitializedAsync()
    {
        await CargarCatalogosAsync();
        await RecargarTodoAsync();
    }

    private static string ObtenerNombreTecnico(UsuarioComboDTO tec)
    {
        return string.IsNullOrWhiteSpace(tec.NombreCompleto) ? tec.Id : tec.NombreCompleto;
    }

    private static bool EstaAprobada(FichaBandejaCCDto item)
    {
        return !string.IsNullOrWhiteSpace(item.EstadoNombre) &&
               item.EstadoNombre.Contains("aprob", StringComparison.OrdinalIgnoreCase);
    }

    private async Task CargarCatalogosAsync()
    {
        var respJornadas = await Repository.GetAsync<List<Jornada>>("/api/jornadas/combo");
        if (respJornadas.Error)
            Snackbar.Add(await respJornadas.GetErrorMessageAsync() ?? "Error al cargar jornadas.", Severity.Warning);
        else if (respJornadas.Response != null)
            jornadas = respJornadas.Response;

        var respDic = await Repository.GetAsync<List<Diccionario>>("/api/diccionarios/combo");
        if (respDic.Error)
            Snackbar.Add(await respDic.GetErrorMessageAsync() ?? "Error al cargar estados.", Severity.Warning);
        else if (respDic.Response != null)
        {
            estadosEncuesta = respDic.Response
                .Where(d => d.Activo && d.Catalogo.Equals(Catalogos.EstadoEncuesta, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var respUsuarios = await Repository.GetAsync<List<UsuarioComboDTO>>("/api/accounts/combo");
        if (respUsuarios.Error)
        {
            Snackbar.Add(await respUsuarios.GetErrorMessageAsync() ?? "Error al cargar técnicos de CC.", Severity.Warning);
            tecnicosCC = new();
        }
        else if (respUsuarios.Response != null)
        {
            tecnicosCC = respUsuarios.Response
                .Where(u => u.TipoRol == TipoRol.TecnicoCC || u.TipoRol == TipoRol.CoordinadorCC)
                .ToList();
        }
    }

    private async Task RecargarTodoAsync()
    {
        cargando = true;
        seleccionadas.Clear();
        try
        {
            await CargarBandejaAsync();
            await CargarCargaTecnicosAsync();
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task CargarBandejaAsync()
    {
        var query = new List<string>
        {
            $"page={pagina}",
            $"pageSize={pageSize}"
        };

        if (filtroJornadaId.HasValue) query.Add($"jornadaId={filtroJornadaId.Value}");
        if (filtroEstadoId.HasValue) query.Add($"estadoId={filtroEstadoId.Value}");
        if (!string.IsNullOrWhiteSpace(filtroTecnicoCCId)) query.Add($"tecnicoCCId={Uri.EscapeDataString(filtroTecnicoCCId)}");
        if (!string.IsNullOrWhiteSpace(filtroCodEncuesta)) query.Add($"codEncuesta={Uri.EscapeDataString(filtroCodEncuesta.Trim())}");

        var url = $"{BaseApiUrl}/bandeja-coordinador?{string.Join("&", query)}";
        var response = await Repository.GetAsync<List<FichaBandejaCCDto>>(url);
        if (response.Error)
        {
            Snackbar.Add(await response.GetErrorMessageAsync() ?? "Error al cargar la bandeja.", Severity.Error);
            fichas = new();
            seleccionadas.Clear();
            return;
        }

        fichas = response.Response ?? new();
        seleccionadas = seleccionadas
            .Where(s => !EstaAprobada(s) && fichas.Any(f => f.FichaId == s.FichaId))
            .ToHashSet();
    }

    private async Task CargarCargaTecnicosAsync()
    {
        var url = filtroJornadaId.HasValue
            ? $"{BaseApiUrl}/carga-tecnicos?jornadaId={filtroJornadaId.Value}"
            : $"{BaseApiUrl}/carga-tecnicos";

        var response = await Repository.GetAsync<List<CargaTecnicoCCDto>>(url);
        if (response.Error)
        {
            Snackbar.Add(await response.GetErrorMessageAsync() ?? "Error al cargar la carga de técnicos.", Severity.Warning);
            cargaTecnicos = new();
            return;
        }

        cargaTecnicos = response.Response ?? new();
    }

    private async Task OnJornadaChanged(int? value)
    {
        filtroJornadaId = value;
        pagina = 1;
        await RecargarTodoAsync();
    }

    private async Task OnEstadoChanged(int? value)
    {
        filtroEstadoId = value;
        pagina = 1;
        cargando = true;
        try
        {
            await CargarBandejaAsync();
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task OnTecnicoFiltroChanged(string? value)
    {
        filtroTecnicoCCId = value;
        pagina = 1;
        cargando = true;
        try
        {
            await CargarBandejaAsync();
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task OnCodigoEncuestaChanged(string? value)
    {
        filtroCodEncuesta = value;
        pagina = 1;
        cargando = true;
        try
        {
            await CargarBandejaAsync();
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task AsignarLoteAsync()
    {
        var fichasAsignables = seleccionadas.Where(x => !EstaAprobada(x)).ToList();

        if (fichasAsignables.Count == 0)
        {
            Snackbar.Add("Seleccione al menos una encuesta que no esté aprobada.", Severity.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(tecnicoDestinoId))
        {
            Snackbar.Add("Seleccione un técnico de CC.", Severity.Warning);
            return;
        }

        asignando = true;
        try
        {
            var request = new AsignarLoteCCRequestDto
            {
                TecnicoCCId = tecnicoDestinoId,
                FichaIds = fichasAsignables.Select(x => x.FichaId).ToList(),
                JornadaId = filtroJornadaId,
                EstadoId = filtroEstadoId,
                CantidadMaxima = fichasAsignables.Count,
                PasarAEnControlCalidad = pasarAEnControlCalidad
            };

            var response = await Repository.PostAsync($"{BaseApiUrl}/asignar-lote", request);
            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "No se pudo asignar el lote.", Severity.Error);
                return;
            }

            Snackbar.Add("Asignación de lote realizada correctamente.", Severity.Success);
            await RecargarTodoAsync();
        }
        finally
        {
            asignando = false;
        }
    }

    private async Task PaginaAnteriorAsync()
    {
        if (pagina > 1)
        {
            pagina--;
            cargando = true;
            try
            {
                await CargarBandejaAsync();
            }
            finally
            {
                cargando = false;
            }
        }
    }

    private async Task PaginaSiguienteAsync()
    {
        pagina++;
        cargando = true;
        try
        {
            await CargarBandejaAsync();
        }
        finally
        {
            cargando = false;
        }
    }
}