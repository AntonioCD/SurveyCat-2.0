using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SurveyCat.Frontend.Components.Pages.EncuestasAutorizadas;

public partial class EncuestaAutorizadaForm
{
    private EditContext editContext = null!;
    private bool loading = true;
    private bool isInitialized = false;
    private bool submitAttempted = false;
    private List<Jornada>? jornadas;
    private List<Departamento>? departamentos;
    private List<Municipio>? municipios;
    private List<BarrioComarca>? barriosComarcas;
    private List<Caserio>? caserios;
    private List<PersonalEncuesta>? personalEncuestas = new();
    private List<PersonalEncuesta>? listaEncuestadores = new();
    private List<PersonalEncuesta>? listaTecnicosCatastrales = new();
    private List<PersonalEncuesta>? listaSupervisores = new();

    private Jornada? selectedJornada;
    private Departamento? selectedDepartamento;
    private Municipio? selectedMunicipio;
    private BarrioComarca? selectedBarrioComarca;
    private Caserio? selectedCaserio;
    private PersonalEncuesta? selectedEncuestador;
    private PersonalEncuesta? selectedTecnicoCatastral;
    private PersonalEncuesta? selectedSupervisor;

    private TipoEncuesta tipoEncuestaSeleccionado = TipoEncuesta.Unificada;
    private string consecutivo = string.Empty;

    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [EditorRequired, Parameter] public EncuestaAutorizada EncuestaAutorizada { get; set; } = null!;
    [EditorRequired, Parameter] public EventCallback OnValidSubmit { get; set; }
    [EditorRequired, Parameter] public EventCallback ReturnAction { get; set; }

    protected override void OnParametersSet()
    {
        if (isInitialized)
            return;

        if (EncuestaAutorizada == null)
        {
            EncuestaAutorizada = new EncuestaAutorizada();
        }

        if (editContext == null || editContext.Model != EncuestaAutorizada)
        {
            editContext = new EditContext(EncuestaAutorizada);
            submitAttempted = false;
        }

        _ = LoadDataAsync();
    }

    private async Task HandleValidSubmitAsync()
    {
        submitAttempted = true;
        if (OnValidSubmit.HasDelegate)
        {
            await OnValidSubmit.InvokeAsync();
        }
    }

    private void HandleInvalidSubmit()
    {
        submitAttempted = true;
    }

    private async Task LoadDataAsync()
    {
        loading = true;
        submitAttempted = false;

        try
        {
            await LoadJornadasAsync();
            await LoadDepartamentosAsync();
            await LoadPersonalEncuestaAsync();

            if (EncuestaAutorizada.Id != 0)
            {
                await LoadRelatedDataForEditAsync();

                selectedJornada = jornadas?.FirstOrDefault(j => j.Id == EncuestaAutorizada.JornadaId) ?? EncuestaAutorizada.Jornada;
                selectedEncuestador = EncuestaAutorizada.Encuestador;
                selectedTecnicoCatastral = EncuestaAutorizada.TecnicoCatastral;
                selectedSupervisor = EncuestaAutorizada.Coordinador;
            }

            HidratarCamposDesdeCodigoExistente();
            RecalcularYGuardarCodigo(notifyFieldChanged: false);
        }
        finally
        {
            loading = false;
            isInitialized = true;
            StateHasChanged();
        }
    }

    private void HidratarCamposDesdeCodigoExistente()
    {
        var codigoActual = EncuestaAutorizada.CodEncuesta?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(EncuestaAutorizada.Piso) ||
            !string.IsNullOrWhiteSpace(EncuestaAutorizada.Apartamento) ||
            codigoActual.Contains("PH", StringComparison.OrdinalIgnoreCase) ||
            codigoActual.Length == 23)
        {
            tipoEncuestaSeleccionado = TipoEncuesta.Horizontal;
        }
        else if (codigoActual.Length == 17)
        {
            tipoEncuestaSeleccionado = TipoEncuesta.Unificada;
        }

        if (codigoActual.Length >= 17)
        {
            consecutivo = codigoActual.Substring(13, 4);
        }

        if (string.IsNullOrWhiteSpace(EncuestaAutorizada.Piso) && codigoActual.Length == 23)
        {
            EncuestaAutorizada.Piso = codigoActual.Substring(19, 2);
        }

        if (string.IsNullOrWhiteSpace(EncuestaAutorizada.Apartamento) && codigoActual.Length == 23)
        {
            EncuestaAutorizada.Apartamento = codigoActual.Substring(21, 2);
        }
    }

    private bool EsParcelaUnificada() => tipoEncuestaSeleccionado == TipoEncuesta.Unificada;

    private bool EsPropiedadHorizontal() => tipoEncuestaSeleccionado == TipoEncuesta.Horizontal;

    private int GetLongitudEsperada() => EsPropiedadHorizontal() ? 23 : 17;

    private string GetAyudaFormatoCodigo()
    {
        if (EsPropiedadHorizontal())
            return "Se arma automáticamente (23 caracteres): [URB|RUR (3)] + [Municipio (4)] + [Brigada (3)] + [Técnico (3)] + [Consecutivo (4)] + PH + [Piso (2)] + [Apartamento (2)].";

        if (EsParcelaUnificada())
            return "Se arma automáticamente (17 caracteres): [URB|RUR (3)] + [Municipio (4)] + [Brigada (3)] + [Técnico (3)] + [Consecutivo (4)].";

        return "Seleccione el tipo de parcela y complete los datos para generar el código automáticamente.";
    }

    private static string PrefijoSector(TipoSector tipoSector)
    {
        var label = tipoSector.ToString().ToUpperInvariant();
        return ((int)tipoSector == 1 || label.Contains("URB")) ? "URB" : "RUR";
    }

    private static string NormalizarDigitos(string? raw, int longitud)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var soloDigitos = Regex.Replace(raw, @"[^0-9]", string.Empty);
        return soloDigitos.Length == longitud ? soloDigitos : string.Empty;
    }

    private void RecalcularYGuardarCodigo(bool notifyFieldChanged = true)
    {
        var esUnificada = EsParcelaUnificada();
        var esHorizontal = EsPropiedadHorizontal();

        if (!esUnificada && !esHorizontal)
        {
            EncuestaAutorizada.CodEncuesta = string.Empty;
            EncuestaAutorizada.Piso = null;
            EncuestaAutorizada.Apartamento = null;
            if (notifyFieldChanged)
            {
                editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => EncuestaAutorizada.CodEncuesta));
            }
            return;
        }

        if (!esHorizontal)
        {
            EncuestaAutorizada.Piso = null;
            EncuestaAutorizada.Apartamento = null;
        }

        var sectorCode = PrefijoSector(EncuestaAutorizada.TipoSector);
        var muniCode = NormalizarDigitos(selectedMunicipio?.CodMuni, 4);
        var brigadaCode = NormalizarDigitos(selectedTecnicoCatastral?.Brigada, 3);
        var tecnicoCode = NormalizarDigitos(selectedTecnicoCatastral?.Codigo, 3);
        var consecutivoCode = NormalizarDigitos(consecutivo, 4);

        var baseValida =
            !string.IsNullOrEmpty(sectorCode) &&
            !string.IsNullOrEmpty(muniCode) &&
            !string.IsNullOrEmpty(brigadaCode) &&
            !string.IsNullOrEmpty(tecnicoCode) &&
            !string.IsNullOrEmpty(consecutivoCode);

        string nuevoCodigo = string.Empty;

        if (baseValida)
        {
            var codigoBase = $"{sectorCode}{muniCode}{brigadaCode}{tecnicoCode}{consecutivoCode}";

            if (esUnificada)
            {
                nuevoCodigo = codigoBase;
            }
            else if (esHorizontal)
            {
                var pisoCode = NormalizarDigitos(EncuestaAutorizada.Piso, 2);
                var aptoCode = NormalizarDigitos(EncuestaAutorizada.Apartamento, 2);

                if (!string.IsNullOrEmpty(pisoCode) && !string.IsNullOrEmpty(aptoCode))
                {
                    nuevoCodigo = $"{codigoBase}PH{pisoCode}{aptoCode}";
                }
            }
        }

        EncuestaAutorizada.CodEncuesta = nuevoCodigo;
        if (notifyFieldChanged)
        {
            editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => EncuestaAutorizada.CodEncuesta));
        }
    }

    private void TipoSectorChanged(TipoSector tipoSector)
    {
        EncuestaAutorizada.TipoSector = tipoSector;
        if (submitAttempted)
        {
            editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => EncuestaAutorizada.TipoSector));
        }
        RecalcularYGuardarCodigo();
    }

    private void TipoEncuestaChanged(TipoEncuesta tipoEncuesta)
    {
        tipoEncuestaSeleccionado = tipoEncuesta;

        if (!EsPropiedadHorizontal())
        {
            EncuestaAutorizada.Piso = null;
            EncuestaAutorizada.Apartamento = null;
        }

        RecalcularYGuardarCodigo();
    }

    private void ConsecutivoChanged(string? valor)
    {
        var digitos = Regex.Replace(valor ?? string.Empty, @"[^0-9]", string.Empty);
        consecutivo = digitos.Length <= 4 ? digitos : digitos[..4];
        RecalcularYGuardarCodigo();
    }

    private void PisoChanged(string? valor)
    {
        var digitos = Regex.Replace(valor ?? string.Empty, @"[^0-9]", string.Empty);
        var limpio = digitos.Length <= 2 ? digitos : digitos[..2];
        EncuestaAutorizada.Piso = string.IsNullOrEmpty(limpio) ? null : limpio;
        if (submitAttempted)
        {
            editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => EncuestaAutorizada.Piso));
        }
        RecalcularYGuardarCodigo();
    }

    private void ApartamentoChanged(string? valor)
    {
        var digitos = Regex.Replace(valor ?? string.Empty, @"[^0-9]", string.Empty);
        var limpio = digitos.Length <= 2 ? digitos : digitos[..2];
        EncuestaAutorizada.Apartamento = string.IsNullOrEmpty(limpio) ? null : limpio;
        if (submitAttempted)
        {
            editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => EncuestaAutorizada.Apartamento));
        }
        RecalcularYGuardarCodigo();
    }

    private async Task LoadRelatedDataForEditAsync()
    {
        try
        {
            if (EncuestaAutorizada.MunicipioId > 0)
            {
                var municipioResponse = await Repository.GetAsync<Municipio>($"/api/municipios/{EncuestaAutorizada.MunicipioId}");
                if (!municipioResponse.Error && municipioResponse.Response != null)
                {
                    var municipio = municipioResponse.Response;

                    if (municipio.DepartamentoId > 0)
                    {
                        var deptoResponse = await Repository.GetAsync<Departamento>($"/api/departamentos/{municipio.DepartamentoId}");
                        if (!deptoResponse.Error && deptoResponse.Response != null)
                        {
                            selectedDepartamento = deptoResponse.Response;
                            await LoadMunicipiosAsync(selectedDepartamento.Id);
                            selectedMunicipio = municipios?.FirstOrDefault(m => m.Id == EncuestaAutorizada.MunicipioId);

                            if (selectedMunicipio != null)
                            {
                                if (EncuestaAutorizada.BarrioComarcaId.HasValue && EncuestaAutorizada.BarrioComarcaId.Value > 0)
                                {
                                    await LoadBarriosComarcasAsync(selectedMunicipio.Id);
                                    selectedBarrioComarca = barriosComarcas?.FirstOrDefault(b => b.Id == EncuestaAutorizada.BarrioComarcaId.Value);

                                    if (selectedBarrioComarca != null)
                                    {
                                        if (EncuestaAutorizada.CaserioId.HasValue && EncuestaAutorizada.CaserioId.Value > 0)
                                        {
                                            await LoadCaseriosAsync(selectedBarrioComarca.Id);
                                            selectedCaserio = caserios?.FirstOrDefault(c => c.Id == EncuestaAutorizada.CaserioId.Value);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error al cargar datos relacionados: {ex.Message}", Severity.Error);
        }
    }

    private async Task LoadJornadasAsync()
    {
        var responseHttp = await Repository.GetAsync<List<Jornada>>("/api/jornadas/combo");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        jornadas = responseHttp.Response;
    }

    private async Task LoadDepartamentosAsync()
    {
        var responseHttp = await Repository.GetAsync<List<Departamento>>("/api/departamentos/combo");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        departamentos = responseHttp.Response;
    }

    private async Task LoadMunicipiosAsync(int departamentoId)
    {
        var responseHttp = await Repository.GetAsync<List<Municipio>>($"/api/municipios/combo/{departamentoId}");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        municipios = responseHttp.Response;
    }

    private async Task LoadBarriosComarcasAsync(int municipioId)
    {
        var responseHttp = await Repository.GetAsync<List<BarrioComarca>>($"/api/barriosComarcas/combo/{municipioId}");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        barriosComarcas = responseHttp.Response;
    }

    private async Task LoadCaseriosAsync(int comarcaId)
    {
        var responseHttp = await Repository.GetAsync<List<Caserio>>($"/api/caserios/combo/{comarcaId}");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        caserios = responseHttp.Response;
    }

    private async Task LoadPersonalEncuestaAsync()
    {
        var responseHttp = await Repository.GetAsync<List<PersonalEncuesta>>("/api/personalEncuestas/combo");

        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }

        personalEncuestas = responseHttp.Response;

        if (personalEncuestas != null)
        {
            listaEncuestadores = personalEncuestas.Where(x => x.TipoRol == TipoRol.Encuestador).ToList();
            listaTecnicosCatastrales = personalEncuestas.Where(x => x.TipoRol == TipoRol.TécnicoCatastral).ToList();
            listaSupervisores = personalEncuestas.Where(x => x.TipoRol == TipoRol.Supervisor).ToList();
        }
    }

    private void JornadaChanged(Jornada jornada)
    {
        selectedJornada = jornada;
        EncuestaAutorizada.JornadaId = jornada?.Id ?? 0;
    }

    private async Task DepartamentoChangedAsync(Departamento departamento)
    {
        if (departamento == null)
            return;

        selectedDepartamento = departamento;
        selectedMunicipio = null;
        selectedBarrioComarca = null;
        selectedCaserio = null;
        municipios = null;
        barriosComarcas = null;
        caserios = null;

        EncuestaAutorizada.MunicipioId = 0;
        EncuestaAutorizada.BarrioComarcaId = null;
        EncuestaAutorizada.CaserioId = null;

        await LoadMunicipiosAsync(departamento.Id);
        RecalcularYGuardarCodigo();
    }

    private async Task MunicipioChangedAsync(Municipio municipio)
    {
        if (municipio == null)
            return;

        selectedMunicipio = municipio;
        EncuestaAutorizada.MunicipioId = municipio.Id;
        selectedBarrioComarca = null;
        selectedCaserio = null;
        barriosComarcas = null;
        caserios = null;

        EncuestaAutorizada.BarrioComarcaId = null;
        EncuestaAutorizada.CaserioId = null;

        await LoadBarriosComarcasAsync(municipio.Id);
        RecalcularYGuardarCodigo();
    }

    private static bool PermiteSubUnidadSuperior(BarrioComarca? unidad)
    {
        if (unidad == null)
            return false;

        var tipo = unidad.TipoUnidad;
        if (tipo == null)
            return true;

        var codigo = tipo.Codigo ?? string.Empty;
        var descripcion = tipo.Descripcion ?? string.Empty;
        var nombre = tipo.Nombre ?? string.Empty;

        if (codigo.Contains("NO_HIJOS", StringComparison.OrdinalIgnoreCase) ||
            descripcion.Contains("NO_HIJOS", StringComparison.OrdinalIgnoreCase) ||
            codigo.Contains("SIN_HIJOS", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (codigo.Contains("PERMITE_HIJOS", StringComparison.OrdinalIgnoreCase) ||
            descripcion.Contains("PERMITE_HIJOS", StringComparison.OrdinalIgnoreCase) ||
            codigo.Contains("SUP", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (nombre.Equals("Barrio", StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    private async Task BarrioComarcaChangedAsync(BarrioComarca barrioComarca)
    {
        selectedCaserio = null;
        caserios = null;
        EncuestaAutorizada.CaserioId = null;

        if (barrioComarca == null)
        {
            selectedBarrioComarca = null;
            EncuestaAutorizada.BarrioComarcaId = null;
            return;
        }

        selectedBarrioComarca = barrioComarca;
        EncuestaAutorizada.BarrioComarcaId = barrioComarca.Id;

        if (PermiteSubUnidadSuperior(barrioComarca))
        {
            await LoadCaseriosAsync(barrioComarca.Id);
        }
    }

    private void CaserioChanged(Caserio caserio)
    {
        if (caserio == null)
            return;

        selectedCaserio = caserio;
        EncuestaAutorizada.CaserioId = caserio.Id;
    }

    private void EncuestadorChanged(PersonalEncuesta encuestador)
    {
        selectedEncuestador = encuestador;
        EncuestaAutorizada.EncuestadorId = encuestador?.Id ?? 0;
    }

    private void TecnicoCatastralChanged(PersonalEncuesta tecnicoCatastral)
    {
        selectedTecnicoCatastral = tecnicoCatastral;
        EncuestaAutorizada.TecnicoCatastralId = tecnicoCatastral?.Id ?? 0;
        RecalcularYGuardarCodigo();
    }

    private void SupervisorChanged(PersonalEncuesta supervisor)
    {
        selectedSupervisor = supervisor;
        EncuestaAutorizada.CoordinadorId = supervisor?.Id ?? 0;
    }

    private async Task<IEnumerable<Jornada>> SearchJornada(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return jornadas!;

        return jornadas!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) || c.CodJornada.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Departamento>> SearchDepartamento(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return departamentos!;

        return departamentos!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Municipio>> SearchMunicipio(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return municipios!;

        return municipios!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<BarrioComarca>> SearchBarrioComarca(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return barriosComarcas!;

        return barriosComarcas!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Caserio>> SearchCaserio(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return caserios!;

        return caserios!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchEncuestador(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return listaEncuestadores!;

        return listaEncuestadores!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchTecnicoCatastral(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return listaTecnicosCatastrales!;

        return listaTecnicosCatastrales!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchSupervisor(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
            return listaSupervisores!;

        return listaSupervisores!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }
}