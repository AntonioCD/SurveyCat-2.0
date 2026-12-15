using ExcelDataReader.Log;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore.Metadata;
using MudBlazor;
using SurveyCat.Frontend.Components.Pages.Fichas;
using SurveyCat.Frontend.Components.Pages.Personas;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Constants;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;
using System;
using System.Net.NetworkInformation;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using static MudBlazor.CategoryTypes;
using static MudBlazor.Colors;
using static MudBlazor.Icons.Material;
using static System.Collections.Specialized.BitVector32;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace SurveyCat.Frontend.Components.Pages.Fichas;

public partial class FichaForm
{
    #region Services & Parameters

    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [EditorRequired, Parameter] public Ficha Ficha { get; set; } = null!;
    [EditorRequired, Parameter] public EventCallback OnValidSubmit { get; set; }
    [EditorRequired, Parameter] public EventCallback ReturnAction { get; set; }

    #endregion Services & Parameters

    #region State & Private Fields

    private EditContext editContext = null!;

    private bool loading = true;
    private bool isInitialized = false;
    private bool esInformantePropietario = false;
    private long currentFichaId = 0;
    private int activeTabIndex = 0;

    private List<EncuestaAutorizada>? encuestasAutorizadasDisponibles = new();

    private List<Diccionario>? diccionarios = new();
    private List<Diccionario> listaUnidadMedida = new();
    private List<Diccionario> listaEstado = new();
    private List<Diccionario> listaOrigenTierra = new();
    private List<Diccionario> listaRelacionInformanteParcela = new();
    private List<Diccionario> listaRelacionInformantePropietario = new();
    private List<Diccionario> listaServidumbre = new();

    private List<Departamento>? departamentos = new();
    private List<Municipio>? municipios = new();
    private List<BarrioComarca>? barriosComarcas = new();
    private List<Caserio>? caserios;
    private List<Jornada>? jornadas;

    private List<PersonalEncuesta>? personalEncuestas = new();
    private List<PersonalEncuesta>? listaEncuestadores = new();
    private List<PersonalEncuesta>? listaTecnicosCatastrales = new();
    private List<PersonalEncuesta>? listaSupervisores = new();

    private Persona? informante = new();

    private EncuestaAutorizada? selectedEncuestaAutorizada;
    private Diccionario? selectedUnidadMedida;
    private Diccionario? selectedEstado;
    private Diccionario? selectedOrigenTierra;
    private Diccionario? selectedRelacionInformanteParcela;
    private Diccionario? selectedRelacionInformantePropietario;
    private Diccionario? selectedServidumbreAgua;
    private Diccionario? selectedServidumbrePase;
    private Diccionario? selectedServidumbreOtra;
    private Departamento? selectedDepartamento;
    private Municipio? selectedMunicipio;
    private BarrioComarca? selectedBarrioComarca;
    private Caserio? selectedCaserio;
    private Jornada? selectedJornada;
    private PersonalEncuesta? selectedEncuestador;
    private PersonalEncuesta? selectedTecnicoCatastral;
    private PersonalEncuesta? selectedSupervisor;

    #endregion State & Private Fields

    #region Computed Properties

    private bool TieneInformante => Ficha?.InformanteId.HasValue == true && Ficha.InformanteId.Value > 0;

    private bool EsFichaSoloLectura => EstadoFichaHelper.EsSoloLectura(selectedEstado?.Nombre ?? Ficha?.Estado?.Nombre);

    private bool BloquearCamposAutorizados =>
        EsFichaSoloLectura ||
        (Ficha?.Id == 0 && selectedEncuestaAutorizada != null) ||
        (Ficha?.Id != 0 && !string.IsNullOrWhiteSpace(Ficha?.CodEncuesta));

    private bool PermiteSubUnidad => ResolverPermiteSubUnidad(selectedBarrioComarca) || selectedCaserio != null;

    #endregion Computed Properties

    #region Lifecycle Methods

    protected override async Task OnParametersSetAsync()
    {
        var uri = new Uri(NavigationManager.Uri);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        if (int.TryParse(query.Get("tab"), out int tabIndex))
        {
            activeTabIndex = tabIndex;
        }

        if (Ficha == null)
        {
            Ficha = new Ficha();
        }

        if (editContext == null || editContext.Model != Ficha)
        {
            editContext = new EditContext(Ficha);
        }

        if (!isInitialized || (Ficha.Id != 0 && Ficha.Id != currentFichaId))
        {
            currentFichaId = Ficha.Id;
            await LoadDataAsync();
        }
    }

    #endregion Lifecycle Methods

    #region Data Loading Methods

    private async Task LoadDataAsync()
    {
        loading = true;

        try
        {
            var tareaDiccionarios = LoadDiccionariosAsync();
            var tareaPersonal = LoadPersonalEncuestaAsync();
            var tareaDepartamentos = LoadDepartamentosAsync();
            var tareaEncuestas = LoadEncuestasAutorizadasDisponiblesAsync();
            var tareaJornadas = LoadJornadasAsync();

            await Task.WhenAll(tareaDiccionarios, tareaPersonal, tareaDepartamentos, tareaEncuestas, tareaJornadas);

            if (Ficha.Id != 0)
            {
                await LoadRelatedDataForEditAsync();

                selectedJornada = jornadas?.FirstOrDefault(j => j.Id == Ficha.JornadaId) ?? Ficha.Jornada;
                selectedEncuestador = Ficha.Encuestador;
                selectedTecnicoCatastral = Ficha.TecnicoCatastral;
                selectedSupervisor = Ficha.Coordinador;
                selectedUnidadMedida = Ficha.UnidadMedida;
                selectedOrigenTierra = Ficha.OrigenTierra;
                selectedServidumbreAgua = Ficha.ServidumbreAgua;
                selectedServidumbrePase = Ficha.ServidumbrePase;
                selectedServidumbreOtra = Ficha.ServidumbreOtra;
                selectedEstado = Ficha.Estado ?? listaEstado.FirstOrDefault(e => e.Id == Ficha.EstadoId);
                selectedRelacionInformanteParcela = Ficha.RelacionInformanteParcela;
                selectedRelacionInformantePropietario = Ficha.RelacionInformantePropietario;

                if (Ficha.Informante != null)
                {
                    informante = Ficha.Informante;
                }
                else if (Ficha.InformanteId > 0)
                {
                    informante = await GetPersonaDetails(Ficha.InformanteId.Value);
                }

                if (!string.IsNullOrWhiteSpace(Ficha.CodEncuesta) && Ficha.CodEncuesta.Length >= 17)
                {
                    Ficha.Consecutivo = Ficha.CodEncuesta.Substring(13, 4);
                }
            }
            else
            {
                Ficha.EstadoId = listaEstado
                    .Where(e => e.Nombre.Contains("Digitación"))
                    .Select(e => e.Id)
                    .FirstOrDefault();
            }
        }
        finally
        {
            loading = false;
            isInitialized = true;
            StateHasChanged();
        }
    }

    private async Task LoadRelatedDataForEditAsync()
    {
        try
        {
            if (Ficha.MunicipioId > 0)
            {
                var municipioResponse = await Repository.GetAsync<Municipio>($"/api/municipios/{Ficha.MunicipioId}");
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
                            selectedMunicipio = municipios?.FirstOrDefault(m => m.Id == Ficha.MunicipioId);

                            if (selectedMunicipio != null)
                            {
                                await LoadBarriosComarcasAsync(selectedMunicipio.Id);

                                if (Ficha.BarrioComarcaId.HasValue && Ficha.BarrioComarcaId.Value > 0)
                                {
                                    selectedBarrioComarca = barriosComarcas?.FirstOrDefault(b => b.Id == Ficha.BarrioComarcaId.Value);

                                    if (selectedBarrioComarca != null)
                                    {
                                        await LoadCaseriosAsync(selectedBarrioComarca.Id);

                                        if (Ficha.CaserioId.HasValue && Ficha.CaserioId.Value > 0)
                                        {
                                            selectedCaserio = caserios?.FirstOrDefault(c => c.Id == Ficha.CaserioId.Value);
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

    private string FormatJornada(Jornada? jornada)
    {
        if (jornada == null)
            return string.Empty;

        if (!string.IsNullOrEmpty(jornada.CodJornada) && !string.IsNullOrEmpty(jornada.Nombre))
        {
            return $"{jornada.CodJornada} - {jornada.Nombre}";
        }

        return jornada.Nombre ?? jornada.CodJornada ?? string.Empty;
    }

    private static string? FormatUnidadSuperior(BarrioComarca? unidad)
    {
        if (unidad == null)
            return null;

        return string.IsNullOrWhiteSpace(unidad.TipoUnidad?.Nombre)
            ? unidad.Nombre
            : $"{unidad.Nombre} ({unidad.TipoUnidad!.Nombre})";
    }

    private static string? FormatSubUnidad(Caserio? subUnidad)
    {
        if (subUnidad == null)
            return null;

        return string.IsNullOrWhiteSpace(subUnidad.TipoUnidad?.Nombre)
            ? subUnidad.Nombre
            : $"{subUnidad.Nombre} ({subUnidad.TipoUnidad!.Nombre})";
    }

    private static bool ResolverPermiteSubUnidad(BarrioComarca? unidadSuperior)
    {
        if (unidadSuperior == null)
            return false;

        var tipo = unidadSuperior.TipoUnidad;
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

        // Por defecto, si es un "Barrio" simple en nivel superior no suele tener caseríos;
        // comarcas, microrregiones u otros tipos sí pueden tener sub-unidades.
        if (nombre.Equals("Barrio", StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    private async Task LoadEncuestasAutorizadasDisponiblesAsync()
    {
        var responseHttp = await Repository.GetAsync<List<EncuestaAutorizada>>("/api/encuestasAutorizadas/disponibles");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }
        encuestasAutorizadasDisponibles = responseHttp.Response;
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

    private async Task LoadDiccionariosAsync()
    {
        var responseHttp = await Repository.GetAsync<List<Diccionario>>("/api/diccionarios/combo");
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }

        diccionarios = responseHttp.Response;
        if (diccionarios != null)
        {
            listaUnidadMedida = diccionarios.Where(x => x.Catalogo == Catalogos.UnidadMedida).ToList();
            listaEstado = diccionarios.Where(x => x.Catalogo == Catalogos.EstadoEncuesta).ToList();
            listaOrigenTierra = diccionarios.Where(x => x.Catalogo == Catalogos.OrigenTierra).ToList();
            listaRelacionInformanteParcela = diccionarios.Where(x => x.Catalogo == Catalogos.RelacionInformanteParcela).ToList();
            listaRelacionInformantePropietario = diccionarios.Where(x => x.Catalogo == Catalogos.RelacionInformantePropietario).ToList();
            listaServidumbre = diccionarios.Where(x => x.Catalogo == Catalogos.Servidumbre).ToList();
        }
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

    #endregion Data Loading Methods

    #region Selection Handlers

    private async Task EncuestaAutorizadaChanged(EncuestaAutorizada encuestaAutorizada)
    {
        if (encuestaAutorizada == null || EsFichaSoloLectura) return;

        selectedEncuestaAutorizada = encuestaAutorizada;

        selectedJornada = jornadas?.FirstOrDefault(j => j.Id == encuestaAutorizada.JornadaId)
                          ?? encuestaAutorizada.Jornada;
        if (selectedJornada != null) Ficha.JornadaId = selectedJornada.Id;

        selectedDepartamento = encuestaAutorizada.Municipio?.Departamento;

        selectedMunicipio = encuestaAutorizada.Municipio;
        if (selectedMunicipio != null) Ficha.MunicipioId = selectedMunicipio.Id;

        selectedBarrioComarca = encuestaAutorizada.BarrioComarca;
        if (selectedBarrioComarca != null)
        {
            Ficha.BarrioComarcaId = selectedBarrioComarca.Id;
            await LoadCaseriosAsync(selectedBarrioComarca.Id);
        }

        selectedCaserio = encuestaAutorizada.Caserio;
        if (selectedCaserio != null) Ficha.CaserioId = selectedCaserio.Id;

        selectedEncuestador = encuestaAutorizada.Encuestador;
        if (selectedEncuestador != null) Ficha.EncuestadorId = selectedEncuestador.Id;

        selectedTecnicoCatastral = encuestaAutorizada.TecnicoCatastral;
        if (selectedTecnicoCatastral != null) Ficha.TecnicoCatastralId = selectedTecnicoCatastral.Id;

        selectedSupervisor = encuestaAutorizada.Coordinador;
        if (selectedSupervisor != null) Ficha.CoordinadorId = selectedSupervisor.Id;

        Ficha.TipoSector = encuestaAutorizada.TipoSector;
        Ficha.CodEncuesta = encuestaAutorizada.CodEncuesta;
        Ficha.TipoEncuesta = ResolverTipoEncuestaPorCodigo(encuestaAutorizada.CodEncuesta);

        var codigo = encuestaAutorizada.CodEncuesta?.Trim() ?? string.Empty;
        Ficha.Piso = !string.IsNullOrWhiteSpace(encuestaAutorizada.Piso)
            ? encuestaAutorizada.Piso.Trim()
            : (codigo.Length == 23 ? codigo.Substring(19, 2) : null);

        Ficha.Apartamento = !string.IsNullOrWhiteSpace(encuestaAutorizada.Apartamento)
            ? encuestaAutorizada.Apartamento.Trim()
            : (codigo.Length == 23 ? codigo.Substring(21, 2) : null);

        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.JornadaId));
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.MunicipioId));
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.CodEncuesta));
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.TipoEncuesta));

        StateHasChanged();
    }

    private void JornadaChanged(Jornada jornada)
    {
        if (EsFichaSoloLectura) return;
        selectedJornada = jornada;
        Ficha.JornadaId = jornada?.Id ?? 0;
    }

    private void EncuestadorChanged(PersonalEncuesta encuestador)
    {
        if (EsFichaSoloLectura) return;
        selectedEncuestador = encuestador;
        Ficha.EncuestadorId = encuestador?.Id ?? 0;
    }

    private void TecnicoCatastralChanged(PersonalEncuesta tecnicoCatastral)
    {
        if (EsFichaSoloLectura) return;
        selectedTecnicoCatastral = tecnicoCatastral;
        Ficha.TecnicoCatastralId = tecnicoCatastral?.Id ?? 0;
    }

    private void SupervisorChanged(PersonalEncuesta supervisor)
    {
        if (EsFichaSoloLectura) return;
        selectedSupervisor = supervisor;
        Ficha.CoordinadorId = supervisor?.Id ?? 0;
    }

    private void UnidadMedidaChanged(Diccionario? unidadMedida)
    {
        if (EsFichaSoloLectura) return;
        selectedUnidadMedida = unidadMedida;
        Ficha.UnidadMedidaId = unidadMedida?.Id ?? 0;
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.UnidadMedidaId));
    }

    private void EstadoChanged(Diccionario estado)
    {
        if (estado == null) return;
        selectedEstado = estado;
        Ficha.EstadoId = estado.Id;
    }

    private void OrigenTierraChanged(Diccionario? origenTierra)
    {
        if (EsFichaSoloLectura) return;
        selectedOrigenTierra = origenTierra;
        Ficha.OrigenTierraId = origenTierra?.Id;
    }

    private void ServidumbreAguaChanged(Diccionario? servidumbreAgua)
    {
        if (EsFichaSoloLectura) return;
        selectedServidumbreAgua = servidumbreAgua;
        Ficha.ServidumbreAguaId = servidumbreAgua?.Id;
    }

    private void ServidumbrePaseChanged(Diccionario? servidumbrePase)
    {
        if (EsFichaSoloLectura) return;
        selectedServidumbrePase = servidumbrePase;
        Ficha.ServidumbrePaseId = servidumbrePase?.Id;
    }

    private void ServidumbreOtraChanged(Diccionario? servidumbreOtra)
    {
        if (EsFichaSoloLectura) return;
        selectedServidumbreOtra = servidumbreOtra;
        Ficha.ServidumbreOtraId = servidumbreOtra?.Id;
    }

    private async Task DepartamentoChangedAsync(Departamento departamento)
    {
        if (departamento == null || EsFichaSoloLectura) return;

        selectedDepartamento = departamento;
        selectedMunicipio = null;
        selectedBarrioComarca = null;
        selectedCaserio = null;

        municipios = null;
        barriosComarcas = null;
        caserios = null;

        Ficha.MunicipioId = 0;
        Ficha.SectorId = 0;
        Ficha.BarrioComarcaId = null;
        Ficha.CaserioId = null;

        await LoadMunicipiosAsync(departamento.Id);
    }

    private async Task MunicipioChangedAsync(Municipio municipio)
    {
        if (municipio == null || EsFichaSoloLectura) return;

        selectedMunicipio = municipio;
        Ficha.MunicipioId = municipio.Id;

        selectedBarrioComarca = null;
        selectedCaserio = null;

        barriosComarcas = null;
        caserios = null;

        Ficha.BarrioComarcaId = null;
        Ficha.CaserioId = null;

        await LoadBarriosComarcasAsync(municipio.Id);
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Ficha.MunicipioId));

        StateHasChanged();
    }

    private async Task BarrioComarcaChangedAsync(BarrioComarca barrioComarca)
    {
        if (barrioComarca == null || EsFichaSoloLectura) return;

        selectedBarrioComarca = barrioComarca;
        Ficha.BarrioComarcaId = barrioComarca.Id;

        selectedCaserio = null;
        caserios = null;
        Ficha.CaserioId = null;

        if (ResolverPermiteSubUnidad(barrioComarca))
        {
            await LoadCaseriosAsync(barrioComarca.Id);
        }

        StateHasChanged();
    }

    private void CaserioChanged(Caserio? caserio)
    {
        if (EsFichaSoloLectura) return;
        selectedCaserio = caserio;
        Ficha.CaserioId = caserio?.Id;
    }

    private void RelacionInformanteParcelaChanged(Diccionario? relacionInformanteParcela)
    {
        if (EsFichaSoloLectura) return;
        selectedRelacionInformanteParcela = relacionInformanteParcela;
        Ficha.RelacionInformanteParcelaId = relacionInformanteParcela?.Id;
    }

    private void RelacionInformantePropietarioChanged(Diccionario? relacionInformantePropietario)
    {
        if (EsFichaSoloLectura) return;
        selectedRelacionInformantePropietario = relacionInformantePropietario;
        Ficha.RelacionInformantePropietarioId = relacionInformantePropietario?.Id;

        if (Ficha.Id == 0 && relacionInformantePropietario != null && !string.IsNullOrWhiteSpace(relacionInformantePropietario.Nombre))
        {
            var nombreLower = relacionInformantePropietario.Nombre.ToLower();
            if (nombreLower.Contains("mismo") || nombreLower.Equals("propietario"))
            {
                esInformantePropietario = true;
            }
        }
    }

    #endregion Selection Handlers

    #region Search / Autocomplete Methods

    private static TipoEncuesta ResolverTipoEncuestaPorCodigo(string? codEncuesta)
    {
        if (!string.IsNullOrWhiteSpace(codEncuesta) &&
            codEncuesta.Contains("PH", StringComparison.OrdinalIgnoreCase))
        {
            return TipoEncuesta.Horizontal;
        }

        return TipoEncuesta.Unificada;
    }

    private static string? LimpiarDigitos(string? valor, int maxLongitud)
    {
        if (string.IsNullOrEmpty(valor))
            return null;

        var digitos = new string(valor.Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(digitos))
            return null;

        return digitos.Length <= maxLongitud ? digitos : digitos[..maxLongitud];
    }

    private async Task<IEnumerable<EncuestaAutorizada>> SearchEncuestaAutorizada(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (encuestasAutorizadasDisponibles == null || !encuestasAutorizadasDisponibles.Any())
            return new List<EncuestaAutorizada>();

        if (string.IsNullOrWhiteSpace(searchText))
            return encuestasAutorizadasDisponibles.Take(10);

        return encuestasAutorizadasDisponibles
            .Where(e => e.CodEncuesta.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ||
                       (e.Municipio?.Nombre?.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ?? false) ||
                       (e.BarrioComarca?.Nombre?.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ?? false))
            .Take(10)
            .ToList();
    }

    private async Task<IEnumerable<Jornada>> SearchJornada(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return jornadas!;

        return jornadas!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) || c.CodJornada.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchEncuestador(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaEncuestadores!;

        return listaEncuestadores!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchTecnicoCatastral(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaTecnicosCatastrales!;

        return listaTecnicosCatastrales!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<PersonalEncuesta>> SearchSupervisor(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaSupervisores!;

        return listaSupervisores!
            .Where(c => c.Persona!.NombreCompleto.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchUnidadMedida(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaUnidadMedida!;

        return listaUnidadMedida!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchEstado(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaEstado!;

        return listaEstado!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchOrigenTierra(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaOrigenTierra!;

        return listaOrigenTierra!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchRelacionInformanteParcela(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaRelacionInformanteParcela!;

        return listaRelacionInformanteParcela!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchRelacionInformantePropietario(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaRelacionInformantePropietario!;

        return listaRelacionInformantePropietario!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchServidumbreAgua(string searchText, CancellationToken token) => await SearchServidumbreInternal(searchText, token);

    private async Task<IEnumerable<Diccionario>> SearchServidumbrePase(string searchText, CancellationToken token) => await SearchServidumbreInternal(searchText, token);

    private async Task<IEnumerable<Diccionario>> SearchServidumbreOtra(string searchText, CancellationToken token) => await SearchServidumbreInternal(searchText, token);

    private async Task<IEnumerable<Diccionario>> SearchServidumbreInternal(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText)) return listaServidumbre!;

        return listaServidumbre!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Departamento>> SearchDepartamento(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (departamentos == null || !departamentos.Any()) return new List<Departamento>();
        if (string.IsNullOrWhiteSpace(searchText)) return departamentos!;

        return departamentos!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Municipio>> SearchMunicipio(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (municipios == null || !municipios.Any()) return new List<Municipio>();
        if (string.IsNullOrWhiteSpace(searchText)) return municipios!;

        return municipios!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<BarrioComarca>> SearchBarrioComarca(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (barriosComarcas == null || !barriosComarcas.Any()) return new List<BarrioComarca>();
        if (string.IsNullOrWhiteSpace(searchText)) return barriosComarcas!;

        return barriosComarcas!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(c.TipoUnidad?.Nombre) &&
                         c.TipoUnidad!.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase)))
            .ToList();
    }

    private async Task<IEnumerable<Caserio>> SearchCaserio(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (caserios == null || !caserios.Any()) return new List<Caserio>();
        if (string.IsNullOrWhiteSpace(searchText)) return caserios!;

        return caserios!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(c.TipoUnidad?.Nombre) &&
                         c.TipoUnidad!.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase)))
            .ToList();
    }

    #endregion Search / Autocomplete Methods

    #region Form Submit & Modal Actions

    private async Task HandleValidSubmitInternal()
    {
        if (EsFichaSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en un estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        bool esNuevaFicha = Ficha.Id == 0;

        await OnValidSubmit.InvokeAsync();

        if (esNuevaFicha && esInformantePropietario && Ficha.Id > 0 && Ficha.InformanteId > 0)
        {
            await AgregarInformanteComoPropietarioAsync();
            esInformantePropietario = false;
        }

        if (esNuevaFicha && Ficha.Id > 0)
        {
            NavigationManager.NavigateTo($"/fichas/edit/{Ficha.Id}?tab=1");
        }
    }

    private async Task ShowModalPersonaSearchAsync()
    {
        if (EsFichaSoloLectura) return;

        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            CloseButton = true,
            NoHeader = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };

        var parameters = new DialogParameters<PersonaSearch>
        {
            { x => x.SoloNaturales, true }
        };

        var dialog = await DialogService.ShowAsync<PersonaSearch>("Buscar Persona", parameters, options);
        var result = await dialog.Result;

        if (!result.Canceled && result.Data is Persona personaSeleccionada)
        {
            var informanteResult = await GetPersonaDetails(personaSeleccionada.Id);

            if (informanteResult != null)
            {
                informante = informanteResult;
                Ficha.InformanteId = informante.Id;

                selectedRelacionInformanteParcela = null;
                selectedRelacionInformantePropietario = null;
                Ficha.RelacionInformanteParcelaId = null;
                Ficha.RelacionInformantePropietarioId = null;
                esInformantePropietario = false;

                Snackbar.Add("Datos del entrevistado cargados con éxito.", Severity.Success);
            }
            else
            {
                Snackbar.Add("No se pudieron cargar los datos del entrevistado.", Severity.Warning);
            }

            StateHasChanged();
        }
    }

    private void QuitarInformante()
    {
        if (EsFichaSoloLectura) return;

        informante = null;
        Ficha.Informante = null;
        Ficha.InformanteId = null;

        selectedRelacionInformanteParcela = null;
        selectedRelacionInformantePropietario = null;
        Ficha.RelacionInformanteParcelaId = null;
        Ficha.RelacionInformantePropietarioId = null;
        esInformantePropietario = false;

        Snackbar.Add("Se quitó la persona seleccionada como informante.", Severity.Info);
        StateHasChanged();
    }

    private async Task MarcarComoDigitadoAsync()
    {
        if (EsFichaSoloLectura) return;

        var estadoDigitado = listaEstado.FirstOrDefault(e =>
            e.Nombre.Equals("Digitado", StringComparison.OrdinalIgnoreCase) ||
            e.Nombre.Contains("Digitado", StringComparison.OrdinalIgnoreCase));

        if (estadoDigitado == null)
        {
            Snackbar.Add("No se encontró el estado 'Digitado' en el catálogo de estados.", Severity.Error);
            return;
        }

        bool? confirm = await DialogService.ShowMessageBox(
            "Confirmar Finalización de Digitación",
            "¿Está seguro de marcar esta encuesta como 'Digitado'? Esto indicará que ha completado la captura de datos requeridos.",
            yesText: "Sí, marcar como Digitado",
            cancelText: "Cancelar");

        if (confirm == true)
        {
            loading = true;
            try
            {
                Ficha.EstadoId = estadoDigitado.Id;
                Ficha.Estado = estadoDigitado;
                selectedEstado = estadoDigitado;

                await OnValidSubmit.InvokeAsync();

                Snackbar.Add("Estado de la encuesta actualizado a 'Digitado' con éxito.", Severity.Success);
            }
            catch (Exception ex)
            {
                Snackbar.Add($"Error al actualizar el estado: {ex.Message}", Severity.Error);
            }
            finally
            {
                loading = false;
                StateHasChanged();
            }
        }
    }

    #endregion Form Submit & Modal Actions

    #region Private Helpers

    private async Task AgregarInformanteComoPropietarioAsync()
    {
        try
        {
            var nuevoPropietario = new Propietario
            {
                FichaId = Ficha.Id,
                PersonaId = Ficha.InformanteId!.Value,
                TipoDerecho = TipoDerecho.Propietario
            };

            var responseHttp = await Repository.PostAsync("/api/propietarios", nuevoPropietario);

            if (responseHttp.Error)
            {
                var error = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add($"Ficha guardada, pero no se pudo asociar como propietario: {error}", Severity.Warning);
            }
            else
            {
                Snackbar.Add("Informante agregado automáticamente como propietario.", Severity.Success);
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error al registrar propietario: {ex.Message}", Severity.Error);
        }
    }

    private async Task<Persona?> GetPersonaDetails(long personaId)
    {
        var responseHttp = await Repository.GetAsync<Persona>($"api/personas/{personaId}");

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return null;
        }

        if (responseHttp.Response == null)
        {
            Snackbar.Add("No se encontraron los detalles de la persona.", Severity.Warning);
            return null;
        }

        return responseHttp.Response;
    }

    private Color GetColorEstado(string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado)) return Color.Default;

        if (estado.Contains("Digitado", StringComparison.OrdinalIgnoreCase))
            return Color.Success;
        if (estado.Contains("Digitación", StringComparison.OrdinalIgnoreCase))
            return Color.Info;
        if (estado.Contains("Aprobad", StringComparison.OrdinalIgnoreCase))
            return Color.Primary;
        if (estado.Contains("Rechazad", StringComparison.OrdinalIgnoreCase))
            return Color.Error;

        return Color.Secondary;
    }

    #endregion Private Helpers
}