using ExcelDataReader;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;
using SurveyCat.Shared.Enums;
using System;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Model;

namespace SurveyCat.Frontend.Components.Pages.EncuestasAutorizadas;

public partial class EncuestasAutorizadasListUpload
{
    private bool loading = true;
    private bool procesandoArchivo = false;
    private double progress = 0;
    private List<Jornada>? jornadas;
    private List<Departamento>? departamentos;
    private List<Municipio>? municipios;
    private List<BarrioComarca>? barriosComarcas;
    private List<Caserio>? caserios;
    private List<PersonalEncuesta>? personalEncuestas = new();
    private List<PersonalEncuesta>? listaEncuestadores = new();
    private List<PersonalEncuesta>? listaTecnicosCatastrales = new();
    private List<PersonalEncuesta>? listaSupervisores = new();

    private TipoSector tipoSectorSeleccionado;
    private Jornada? selectedJornada;
    private Departamento? selectedDepartamento;
    private Municipio? selectedMunicipio;
    private BarrioComarca? selectedBarrioComarca;
    private Caserio? selectedCaserio;
    private PersonalEncuesta? selectedEncuestador;
    private PersonalEncuesta? selectedTecnicoCatastral;
    private PersonalEncuesta? selectedSupervisor;

    private User? user;
    private string usuarioId = "SD";
    private IBrowserFile? selectedFile;

    private bool mostrarVistaPrevia = false;
    private List<VistaPreviaEncuesta> vistaPrevia = new();
    private List<string> codigosCargados = new();
    private string errorArchivo = string.Empty;

    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [CascadingParameter] private IMudDialogInstance? MudDialog { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadUserAsync();
        await LoadJornadasAsync();
        await LoadDepartamentosAsync();
        await LoadPersonalEncuestaAsync();
        loading = false;
        StateHasChanged();
    }

    private async Task LoadUserAsync()
    {
        try
        {
            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            var authUser = authState.User;

            if (authUser.Identity is { IsAuthenticated: true })
            {
                var userName = authUser.Identity?.Name
                               ?? authUser.FindFirst(ClaimTypes.Name)?.Value;

                if (!string.IsNullOrEmpty(userName))
                {
                    var responseHttp = await Repository.GetAsync<User>($"/api/accounts");
                    if (responseHttp.Error)
                    {
                        if (responseHttp.HttpResponseMessage.StatusCode == HttpStatusCode.NotFound)
                        {
                            Snackbar.Add("Usuario no encontrado", Severity.Error);
                            return;
                        }
                        var messageError = await responseHttp.GetErrorMessageAsync();
                        Snackbar.Add(messageError!, Severity.Error);
                        return;
                    }

                    user = responseHttp.Response;
                    usuarioId = user!.Id;
                }
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error al cargar usuario: {ex.Message}", Severity.Error);
        }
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

    private bool IsFormValid()
    {
        return (int)tipoSectorSeleccionado > 0 &&
               selectedJornada != null &&
               selectedDepartamento != null &&
               selectedMunicipio != null &&
               selectedTecnicoCatastral != null &&
               selectedSupervisor != null &&
               codigosCargados.Any();
    }

    private bool PuedeCargarRegistros()
    {
        return !procesandoArchivo &&
               IsFormValid() &&
               codigosCargados.Any() &&
               mostrarVistaPrevia &&
               vistaPrevia.Count == codigosCargados.Count &&
               vistaPrevia.All(x => x.EsValido);
    }

    private static string PrefijoSector(TipoSector tipoSector)
    {
        var label = tipoSector.ToString().ToUpperInvariant();
        return ((int)tipoSector == 1 || label.Contains("URB")) ? "URB" : "RUR";
    }

    private static string SoloDigitos(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        return Regex.Replace(raw, @"[^0-9]", string.Empty);
    }

    private (bool EsValido, string Mensaje) ValidarCodigoContraFormulario(string codigoRaw)
    {
        var codigo = codigoRaw?.Trim().ToUpperInvariant() ?? string.Empty;

        if (codigo.Length != 17 && codigo.Length != 23)
        {
            return (false, $"Longitud inválida ({codigo.Length}): debe tener 17 o 23 caracteres.");
        }

        var sectorEsperado = PrefijoSector(tipoSectorSeleccionado);
        var sectorCodigo = codigo[..3];
        if (!string.Equals(sectorCodigo, sectorEsperado, StringComparison.OrdinalIgnoreCase))
        {
            return (false, $"Sector no coincide (código: {sectorCodigo}, seleccionado: {sectorEsperado}).");
        }

        var muniEsperado = SoloDigitos(selectedMunicipio?.CodMuni);
        if (string.IsNullOrEmpty(muniEsperado) || muniEsperado.Length != 4)
        {
            return (false, "El municipio seleccionado no tiene un CodMuni válido de 4 dígitos.");
        }

        var muniCodigo = codigo.Substring(3, 4);
        if (!string.Equals(muniCodigo, muniEsperado, StringComparison.Ordinal))
        {
            return (false, $"Municipio no coincide (código: {muniCodigo}, esperado: {muniEsperado} de {selectedMunicipio!.Nombre}).");
        }

        var brigadaEsperada = SoloDigitos(selectedTecnicoCatastral?.Brigada);
        var tecnicoEsperado = SoloDigitos(selectedTecnicoCatastral?.Codigo);
        if (string.IsNullOrEmpty(brigadaEsperada) || string.IsNullOrEmpty(tecnicoEsperado))
        {
            return (false, "El técnico catastral seleccionado no tiene Brigada o Código configurados.");
        }

        var brigadaCodigo = codigo.Substring(7, 3);
        var tecnicoCodigo = codigo.Substring(10, 3);
        if (!string.Equals(brigadaCodigo, brigadaEsperada, StringComparison.Ordinal) ||
            !string.Equals(tecnicoCodigo, tecnicoEsperado, StringComparison.Ordinal))
        {
            return (false, $"Técnico/Brigada no coincide (código: {brigadaCodigo}-{tecnicoCodigo}, esperado: {brigadaEsperada}-{tecnicoEsperado}).");
        }

        var consecutivoCodigo = codigo.Substring(13, 4);
        if (!Regex.IsMatch(consecutivoCodigo, @"^\d{4}$"))
        {
            return (false, $"Consecutivo inválido ({consecutivoCodigo}): debe tener 4 dígitos.");
        }

        if (codigo.Length == 23)
        {
            var marcadorPh = codigo.Substring(17, 2);
            var pisoCodigo = codigo.Substring(19, 2);
            var aptoCodigo = codigo.Substring(21, 2);

            if (!string.Equals(marcadorPh, "PH", StringComparison.Ordinal) ||
                !Regex.IsMatch(pisoCodigo, @"^\d{2}$") ||
                !Regex.IsMatch(aptoCodigo, @"^\d{2}$"))
            {
                return (false, "Formato de Propiedad Horizontal inválido (se espera PH + 2 dígitos piso + 2 dígitos apto).");
            }
        }

        return (true, "Ok");
    }

    private async Task OnFileSelected(InputFileChangeEventArgs e)
    {
        selectedFile = e.File;
        errorArchivo = string.Empty;
        codigosCargados.Clear();
        vistaPrevia.Clear();
        mostrarVistaPrevia = false;

        if (selectedFile != null)
        {
            await ProcesarArchivoAsync();
        }

        StateHasChanged();
    }

    private async Task ProcesarArchivoAsync()
    {
        if (selectedFile == null)
        {
            Snackbar.Add("No hay archivo seleccionado", Severity.Warning);
            return;
        }

        procesandoArchivo = true;
        progress = 0;
        StateHasChanged();

        try
        {
            errorArchivo = string.Empty;
            codigosCargados.Clear();
            vistaPrevia.Clear();
            mostrarVistaPrevia = false;

            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            using (var stream = new MemoryStream())
            {
                await selectedFile.OpenReadStream(maxAllowedSize: 10485760).CopyToAsync(stream);
                stream.Position = 0;

                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    var result = reader.AsDataSet();
                    var table = result.Tables[0];

                    if (table == null || table.Rows.Count == 0)
                    {
                        errorArchivo = "El archivo Excel está vacío";
                        return;
                    }

                    int columnaCodigo = -1;
                    for (int col = 0; col < table.Columns.Count; col++)
                    {
                        var header = table.Columns[col].ColumnName?.Trim() ?? "";

                        if (!string.IsNullOrEmpty(header) &&
                            (header.Contains("encuesta", StringComparison.OrdinalIgnoreCase) ||
                             header.Contains("código", StringComparison.OrdinalIgnoreCase) ||
                             header.Contains("codigo", StringComparison.OrdinalIgnoreCase) ||
                             header.Contains("cód", StringComparison.OrdinalIgnoreCase) ||
                             header.Contains("cod", StringComparison.OrdinalIgnoreCase)))
                        {
                            columnaCodigo = col;
                            break;
                        }
                    }

                    if (columnaCodigo == -1 && table.Columns.Count > 0)
                    {
                        columnaCodigo = 0;
                    }

                    if (columnaCodigo == -1)
                    {
                        errorArchivo = "No se encontró una columna con códigos de encuesta en el archivo";
                        return;
                    }

                    var codigos = new List<string>();
                    for (int row = 0; row < table.Rows.Count; row++)
                    {
                        var codigo = table.Rows[row][columnaCodigo]?.ToString()?.Trim();

                        if (row == 0 && (string.IsNullOrEmpty(codigo) ||
                            codigo.Contains("encuesta", StringComparison.OrdinalIgnoreCase) ||
                            codigo.Contains("código", StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        if (!string.IsNullOrEmpty(codigo))
                        {
                            codigos.Add(codigo.ToUpperInvariant());
                        }
                    }

                    if (!codigos.Any())
                    {
                        errorArchivo = "No se encontraron códigos en el archivo";
                        return;
                    }

                    codigosCargados = codigos;
                    progress = 100;
                    Snackbar.Add($"Se cargaron {codigosCargados.Count} códigos. Genere o revise la vista previa para validar.", Severity.Info);

                    if (IsFormValid())
                    {
                        GenerarVistaPrevia();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            errorArchivo = $"Error al procesar el archivo: {ex.Message}";
            Snackbar.Add(errorArchivo, Severity.Error);
        }
        finally
        {
            procesandoArchivo = false;
            StateHasChanged();
        }
    }

    private void GenerarVistaPrevia()
    {
        if (!IsFormValid()) return;

        vistaPrevia.Clear();
        var index = 0;

        foreach (var codigo in codigosCargados)
        {
            index++;
            var validacion = ValidarCodigoContraFormulario(codigo);

            vistaPrevia.Add(new VistaPreviaEncuesta
            {
                Index = index,
                CodEncuesta = codigo,
                TipoSector = tipoSectorSeleccionado.ToString(),
                DepartamentoNombre = selectedDepartamento!.Nombre,
                MunicipioNombre = selectedMunicipio!.Nombre,
                BarrioComarcaNombre = selectedBarrioComarca?.Nombre ?? "SD",
                CaserioNombre = selectedCaserio?.Nombre ?? "SD",
                EsValido = validacion.EsValido,
                MensajeValidacion = validacion.Mensaje
            });
        }

        mostrarVistaPrevia = true;
        StateHasChanged();
    }

    private async Task GenerarMasivo()
    {
        if (!PuedeCargarRegistros() || string.IsNullOrEmpty(usuarioId))
        {
            Snackbar.Add("Complete todos los campos requeridos (incluyendo Jefe de Campo) y valide que todos los códigos estén en 'Ok'.", Severity.Warning);
            return;
        }

        try
        {
            var encuestas = new List<EncuestaAutorizada>();
            var tipoSector = tipoSectorSeleccionado;
            var fechaCarga = DateTime.Now;

            foreach (var codigo in codigosCargados)
            {
                var limpio = codigo.Trim().ToUpperInvariant();
                var encuesta = new EncuestaAutorizada
                {
                    CodEncuesta = limpio,
                    TipoSector = tipoSector,
                    JornadaId = selectedJornada!.Id,
                    MunicipioId = selectedMunicipio!.Id,
                    BarrioComarcaId = selectedBarrioComarca?.Id,
                    CaserioId = selectedCaserio?.Id,
                    Piso = limpio.Length == 23 ? limpio.Substring(19, 2) : null,
                    Apartamento = limpio.Length == 23 ? limpio.Substring(21, 2) : null,
                    EncuestadorId = selectedEncuestador?.Id,
                    TecnicoCatastralId = selectedTecnicoCatastral?.Id,
                    CoordinadorId = selectedSupervisor?.Id,
                    UsuarioCargaId = usuarioId,
                    Observacion = $"Carga masiva - {fechaCarga:dd/MM/yyyy HH:mm}"
                };
                encuestas.Add(encuesta);
            }

            var responseHttp = await Repository.PostAsync<object>("/api/encuestasAutorizadas/bulk", encuestas);

            if (responseHttp.Error)
            {
                var message = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add($"Error: {message}", Severity.Error);
                return;
            }

            MudDialog?.Close(DialogResult.Ok(true));
            Snackbar.Add($"Se cargaron {encuestas.Count} encuestas autorizadas exitosamente", Severity.Success);
            NavigationManager.NavigateTo("/encuestasAutorizadas");
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error al cargar las encuestas: {ex.Message}", Severity.Error);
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

    private void JornadaChanged(Jornada jornada)
    {
        selectedJornada = jornada;
    }

    private void TipoSectorChanged(TipoSector tipoSector)
    {
        tipoSectorSeleccionado = tipoSector;
        LimpiarVistaPrevia();
    }

    private async Task DepartamentoChangedAsync(Departamento departamento)
    {
        if (departamento == null) return;

        selectedDepartamento = departamento;
        selectedMunicipio = null;
        selectedBarrioComarca = null;
        selectedCaserio = null;
        municipios = null;
        barriosComarcas = null;
        caserios = null;
        LimpiarVistaPrevia();

        await LoadMunicipiosAsync(departamento.Id);
    }

    private async Task MunicipioChangedAsync(Municipio municipio)
    {
        if (municipio == null) return;

        selectedMunicipio = municipio;
        selectedBarrioComarca = null;
        selectedCaserio = null;
        barriosComarcas = null;
        caserios = null;
        LimpiarVistaPrevia();

        await LoadBarriosComarcasAsync(municipio.Id);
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
        LimpiarVistaPrevia();

        if (barrioComarca == null)
        {
            selectedBarrioComarca = null;
            return;
        }

        selectedBarrioComarca = barrioComarca;

        if (PermiteSubUnidadSuperior(barrioComarca))
        {
            await LoadCaseriosAsync(barrioComarca.Id);
        }
    }

    private void CaserioChanged(Caserio caserio)
    {
        selectedCaserio = caserio;
        LimpiarVistaPrevia();
    }

    private void EncuestadorChanged(PersonalEncuesta encuestador)
    {
        selectedEncuestador = encuestador;
    }

    private void TecnicoCatastralChanged(PersonalEncuesta tecnicoCatastral)
    {
        selectedTecnicoCatastral = tecnicoCatastral;
        LimpiarVistaPrevia();
    }

    private void SupervisorChanged(PersonalEncuesta supervisor)
    {
        selectedSupervisor = supervisor;
        LimpiarVistaPrevia();
    }

    private void LimpiarVistaPrevia()
    {
        mostrarVistaPrevia = false;
        vistaPrevia.Clear();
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

    private void Cancelar()
    {
        MudDialog?.Cancel();
    }
}

public class VistaPreviaEncuesta
{
    public int Index { get; set; }
    public string CodEncuesta { get; set; } = string.Empty;
    public string TipoSector { get; set; } = string.Empty;
    public string DepartamentoNombre { get; set; } = string.Empty;
    public string MunicipioNombre { get; set; } = string.Empty;
    public string BarrioComarcaNombre { get; set; } = string.Empty;
    public string? CaserioNombre { get; set; }
    public bool EsValido { get; set; }
    public string MensajeValidacion { get; set; } = string.Empty;
}