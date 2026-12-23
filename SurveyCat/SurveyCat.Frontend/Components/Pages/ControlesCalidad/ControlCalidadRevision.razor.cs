using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.DTOs;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;

namespace SurveyCat.Frontend.Components.Pages.ControlesCalidad;

public partial class ControlCalidadRevision
{
    private const string BaseApiUrl = "/api/controles-calidad";

    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IJSRuntime JSRuntime { get; set; } = null!;
    [Inject] private HttpClient Http { get; set; } = null!;

    [Parameter] public long? FichaId { get; set; }

    private List<FichaBandejaCCDto> misFichas = new();
    private DetalleFichaCCDto? detalle;
    private List<Jornada> jornadas = new();
    private List<Diccionario> estadosEncuesta = new();
    private long? fichaSeleccionadaId => detalle?.FichaId;

    private int? filtroJornadaId;
    private int? filtroEstadoId;

    private string nuevaSeccion = "Datos Generales";
    private string? nuevoCampo;
    private string nuevaDescripcion = string.Empty;
    private string? observacionGeneral;
    private List<CrearObservacionCCDto> observacionesBorrador = new();
    private HashSet<long> observacionesEnProceso = new();

    private long? observacionEditandoId;
    private string? editSeccion;
    private string? editCampo;
    private string editDescripcion = string.Empty;

    private bool modalObservacionesAbierto = false;

    private bool estaFichaAprobada
    {
        get
        {
            if (detalle?.Ficha == null)
                return false;

            var estadoNombre = detalle.Ficha.Estado?.Nombre;
            if (!string.IsNullOrWhiteSpace(estadoNombre) &&
                estadoNombre.Contains("aprob", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var itemBandeja = misFichas.FirstOrDefault(x => x.FichaId == detalle.FichaId);
            if (!string.IsNullOrWhiteSpace(itemBandeja?.EstadoNombre) &&
                itemBandeja.EstadoNombre.Contains("aprob", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var ultimaRonda = detalle.Rondas
                .OrderByDescending(r => r.NumeroRonda)
                .FirstOrDefault();

            return ultimaRonda?.Resultado == ResultadoControlCalidad.Aprobado;
        }
    }

    private readonly DialogOptions modalOptions = new()
    {
        MaxWidth = MaxWidth.Medium,
        FullWidth = true,
        CloseOnEscapeKey = true,
        BackdropClick = false
    };

    private bool cargandoBandeja = true;
    private bool cargandoDetalle = false;
    private bool guardando = false;
    private bool cargando => cargandoBandeja || cargandoDetalle;

    protected override async Task OnInitializedAsync()
    {
        await CargarCatalogosAsync();
        await RecargarTodoAsync();
    }

    private void IniciarEdicionObservacion(ObservacionCCItemDto observacion)
    {
        if (estaFichaAprobada)
        {
            Snackbar.Add("La ficha ya está aprobada; no se pueden editar observaciones.", Severity.Info);
            return;
        }

        observacionEditandoId = observacion.Id;
        editSeccion = string.IsNullOrWhiteSpace(observacion.Seccion) ? "Datos Generales" : observacion.Seccion;
        editCampo = observacion.Campo;
        editDescripcion = observacion.Descripcion;
    }

    private void CancelarEdicionObservacion()
    {
        observacionEditandoId = null;
        editSeccion = null;
        editCampo = null;
        editDescripcion = string.Empty;
    }

    private async Task GuardarEdicionObservacionAsync(ObservacionCCItemDto observacion)
    {
        if (detalle == null || observacion.Id <= 0)
            return;

        if (estaFichaAprobada)
        {
            Snackbar.Add("La ficha ya está aprobada; no se pueden editar observaciones.", Severity.Info);
            return;
        }

        if (string.IsNullOrWhiteSpace(editDescripcion))
        {
            Snackbar.Add("El detalle de la observación no puede estar vacío.", Severity.Warning);
            return;
        }

        observacionesEnProceso.Add(observacion.Id);
        try
        {
            var payload = new EditarObservacionCCDto
            {
                FichaId = detalle.FichaId,
                ObservacionId = observacion.Id,
                Seccion = string.IsNullOrWhiteSpace(editSeccion) ? null : editSeccion.Trim(),
                Campo = string.IsNullOrWhiteSpace(editCampo) ? null : editCampo.Trim(),
                Descripcion = editDescripcion.Trim()
            };

            var response = await Repository.PutAsync<EditarObservacionCCDto, ObservacionCCItemDto>(
                $"{BaseApiUrl}/observaciones",
                payload);

            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "No se pudo actualizar la observación.", Severity.Error);
                return;
            }

            observacion.Seccion = payload.Seccion;
            observacion.Campo = payload.Campo;
            observacion.Descripcion = payload.Descripcion;

            CancelarEdicionObservacion();
            Snackbar.Add("Observación actualizada.", Severity.Success);
        }
        finally
        {
            observacionesEnProceso.Remove(observacion.Id);
        }
    }

    private async Task VerAdjuntoAsync(Adjunto adjunto)
    {
        var apiBaseUrl = Http.BaseAddress?.ToString().TrimEnd('/') ?? string.Empty;
        var rutaLimpia = (adjunto.Ruta ?? string.Empty).TrimStart('/');
        var urlCompleta = string.IsNullOrWhiteSpace(apiBaseUrl) ? $"/{rutaLimpia}" : $"{apiBaseUrl}/{rutaLimpia}";

        var parameters = new DialogParameters
        {
            { "DocumentoUrl", urlCompleta },
            { "NombreArchivo", adjunto.NombreArchivo }
        };

        var options = new DialogOptions
        {
            CloseButton = true,
            MaxWidth = MaxWidth.False,
            FullWidth = true,
            CloseOnEscapeKey = true
        };

        await DialogService.ShowAsync<SurveyCat.Frontend.Components.Pages.Adjuntos.AdjuntoVisor>(
            adjunto.NombreArchivo,
            parameters,
            options);
    }

    private async Task OnFichaSeleccionadaChanged(long? value)
    {
        if (value.HasValue && value.Value > 0)
            await SeleccionarFichaAsync(value.Value);
    }

    private async Task CargarCatalogosAsync()
    {
        var respJornadas = await Repository.GetAsync<List<Jornada>>("/api/jornadas/combo");
        if (!respJornadas.Error && respJornadas.Response != null)
            jornadas = respJornadas.Response;

        var respDic = await Repository.GetAsync<List<Diccionario>>("/api/diccionarios/combo");
        if (!respDic.Error && respDic.Response != null)
        {
            estadosEncuesta = respDic.Response
                .Where(d => d.Activo && d.Catalogo.Equals("EstadoEncuesta", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    private async Task RecargarTodoAsync()
    {
        await CargarMisFichasAsync();

        var objetivoId = FichaId ?? misFichas.FirstOrDefault()?.FichaId;
        if (objetivoId.HasValue)
            await SeleccionarFichaAsync(objetivoId.Value);
        else
            detalle = null;
    }

    private async Task CargarMisFichasAsync()
    {
        cargandoBandeja = true;
        try
        {
            var query = new List<string> { "page=1", "pageSize=100" };
            if (filtroJornadaId.HasValue) query.Add($"jornadaId={filtroJornadaId.Value}");
            if (filtroEstadoId.HasValue) query.Add($"estadoId={filtroEstadoId.Value}");

            var url = $"{BaseApiUrl}/mis-fichas?{string.Join("&", query)}";
            var response = await Repository.GetAsync<List<FichaBandejaCCDto>>(url);
            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "Error al cargar mis fichas.", Severity.Error);
                return;
            }

            misFichas = response.Response ?? new();
        }
        finally
        {
            cargandoBandeja = false;
        }
    }

    private async Task SeleccionarFichaAsync(long fichaId)
    {
        cargandoDetalle = true;
        LimpiarFormularioDictamen();
        try
        {
            var response = await Repository.GetAsync<DetalleFichaCCDto>($"{BaseApiUrl}/ficha/{fichaId}/detalle");
            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "No se pudo cargar el detalle de la ficha.", Severity.Error);
                return;
            }

            detalle = response.Response;
        }
        finally
        {
            cargandoDetalle = false;
        }
    }

    private async Task CargarSiguienteFichaAsync()
    {
        if (misFichas.Count == 0)
        {
            await CargarMisFichasAsync();
        }

        if (misFichas.Count == 0)
        {
            detalle = null;
            Snackbar.Add("No hay más fichas asignadas en la bandeja.", Severity.Info);
            return;
        }

        if (detalle == null)
        {
            await SeleccionarFichaAsync(misFichas[0].FichaId);
            return;
        }

        var idx = misFichas.FindIndex(x => x.FichaId == detalle.FichaId);
        var siguiente = (idx >= 0 && idx + 1 < misFichas.Count)
            ? misFichas[idx + 1]
            : misFichas[0];

        await SeleccionarFichaAsync(siguiente.FichaId);
    }

    private async Task AbrirModalObservaciones()
    {
        if (detalle == null)
            return;

        if (estaFichaAprobada)
            observacionesBorrador.Clear();

        modalObservacionesAbierto = true;
        StateHasChanged();
        await Task.Yield();
        await JSRuntime.InvokeVoidAsync("ccHabilitarArrastreModal", "cc-modal-dictamen-header");
    }

    private void CerrarModalObservaciones()
    {
        modalObservacionesAbierto = false;
    }

    private void AgregarObservacionBorrador()
    {
        if (estaFichaAprobada)
        {
            Snackbar.Add("La ficha ya está aprobada y no admite nuevas observaciones.", Severity.Info);
            return;
        }

        if (string.IsNullOrWhiteSpace(nuevaDescripcion))
        {
            Snackbar.Add("Escribe el detalle de la observación antes de agregar.", Severity.Warning);
            return;
        }

        observacionesBorrador.Add(new CrearObservacionCCDto
        {
            Seccion = string.IsNullOrWhiteSpace(nuevaSeccion) ? null : nuevaSeccion.Trim(),
            Campo = string.IsNullOrWhiteSpace(nuevoCampo) ? null : nuevoCampo.Trim(),
            Descripcion = nuevaDescripcion.Trim()
        });

        nuevoCampo = null;
        nuevaDescripcion = string.Empty;
    }

    private void QuitarObservacionBorrador(int index)
    {
        if (index >= 0 && index < observacionesBorrador.Count)
            observacionesBorrador.RemoveAt(index);
    }

    private async Task AlternarResolucionObservacionAsync(ObservacionCCItemDto observacion)
    {
        if (detalle == null || observacion.Id <= 0)
            return;

        if (estaFichaAprobada)
        {
            Snackbar.Add("La ficha ya está aprobada; no se pueden modificar observaciones.", Severity.Info);
            return;
        }

        var nuevoEstadoResuelta = !observacion.Resuelta;
        observacionesEnProceso.Add(observacion.Id);
        try
        {
            var payload = new ResolverObservacionesCCDto
            {
                FichaId = detalle.FichaId,
                ObservacionIds = new List<long> { observacion.Id },
                Resuelta = nuevoEstadoResuelta
            };

            var response = await Repository.PostAsync<ResolverObservacionesCCDto, int>(
                $"{BaseApiUrl}/resolver-observaciones",
                payload);
            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "No se pudo actualizar el estado de la observación.", Severity.Error);
                return;
            }

            observacion.Resuelta = nuevoEstadoResuelta;
            observacion.FechaResolucion = nuevoEstadoResuelta ? DateTime.UtcNow : null;

            Snackbar.Add(
                nuevoEstadoResuelta ? "Observación marcada como Resuelta." : "Observación devuelta a Pendiente.",
                Severity.Success);
        }
        finally
        {
            observacionesEnProceso.Remove(observacion.Id);
        }
    }

    private async Task EmitirDictamenAsync(ResultadoControlCalidad resultado)
    {
        if (detalle == null)
            return;

        if (estaFichaAprobada)
        {
            Snackbar.Add("La ficha ya está aprobada y no admite un nuevo dictamen.", Severity.Info);
            return;
        }

        if (!string.IsNullOrWhiteSpace(nuevaDescripcion) && observacionesBorrador.Count == 0)
        {
            AgregarObservacionBorrador();
        }

        if (resultado == ResultadoControlCalidad.Observado &&
            observacionesBorrador.Count == 0 &&
            string.IsNullOrWhiteSpace(observacionGeneral))
        {
            Snackbar.Add("Debes agregar al menos una observación o una observación general para observar la ficha.", Severity.Warning);
            return;
        }

        if (resultado == ResultadoControlCalidad.Aprobado)
        {
            var pendientesCount = detalle.Observaciones.Count(o => !o.Resuelta);
            if (pendientesCount > 0)
            {
                Snackbar.Add($"No se puede aprobar la ficha: aún hay {pendientesCount} observación(es) en estado Pendiente.", Severity.Warning);
                return;
            }

            if (observacionesBorrador.Count > 0)
            {
                Snackbar.Add("No se puede aprobar la ficha mientras existan observaciones borrador sin dictaminar.", Severity.Warning);
                return;
            }
        }

        guardando = true;
        try
        {
            var dto = new RegistrarDictamenCCDto
            {
                FichaId = detalle.FichaId,
                Resultado = resultado,
                ObservacionGeneral = observacionGeneral,
                Observaciones = observacionesBorrador.Count > 0 ? observacionesBorrador.ToList() : null
            };

            var response = await Repository.PostAsync<RegistrarDictamenCCDto, DetalleFichaCCDto>($"{BaseApiUrl}/dictamen", dto);
            if (response.Error)
            {
                Snackbar.Add(await response.GetErrorMessageAsync() ?? "No se pudo registrar el dictamen.", Severity.Error);
                return;
            }

            Snackbar.Add(
                resultado == ResultadoControlCalidad.Aprobado
                    ? $"Ficha {detalle.Ficha!.CodEncuesta} aprobada."
                    : $"Ficha {detalle.Ficha!.CodEncuesta} enviada a corrección.",
                resultado == ResultadoControlCalidad.Aprobado ? Severity.Success : Severity.Warning);

            CerrarModalObservaciones();
            await CargarMisFichasAsync();
            await CargarSiguienteFichaAsync();
        }
        finally
        {
            guardando = false;
        }
    }

    private async Task OnJornadaChanged(int? value)
    {
        filtroJornadaId = value;
        await CargarMisFichasAsync();
    }

    private async Task OnEstadoChanged(int? value)
    {
        filtroEstadoId = value;
        await CargarMisFichasAsync();
    }

    private void LimpiarFormularioDictamen()
    {
        observacionesBorrador.Clear();
        observacionGeneral = null;
        nuevoCampo = null;
        nuevaDescripcion = string.Empty;
    }
}