using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using SurveyCat.Frontend.Components.Pages.Personas;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Constants;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Propietarios;

public partial class PropietarioForm
{
    private EditContext editContext = null!;
    private List<Diccionario>? diccionarios;
    private List<Diccionario> listaUnidadMedida = new();
    private List<Diccionario> listaDocumento = new();
    private Persona? persona = new();

    private Diccionario? selectedUnidadMedida;
    private Diccionario? selectedDocumento;

    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;

    [EditorRequired, Parameter] public Propietario Propietario { get; set; } = null!;
    [EditorRequired, Parameter] public EventCallback OnValidSubmit { get; set; }
    [EditorRequired, Parameter] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool ReadOnly { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (Propietario == null)
        {
            Propietario = new Propietario();
        }

        if (editContext == null || editContext.Model != Propietario)
        {
            editContext = new EditContext(Propietario);
        }

        await LoadDiccionariosAsync();

        if (Propietario.Id != 0)
        {
            selectedUnidadMedida = listaUnidadMedida.FirstOrDefault(x => x.Id == Propietario.UnidadMedidaId);
            selectedDocumento = listaDocumento.FirstOrDefault(x => x.Id == Propietario.DocumentoId);

            if (persona == null || persona.Id != Propietario.PersonaId)
            {
                persona = await GetPersonaDetails(Propietario.PersonaId);
            }
        }
        else
        {
            selectedUnidadMedida = null;
            selectedDocumento = null;
        }
    }

    private async Task HandleValidSubmitInternal()
    {
        if (ReadOnly)
        {
            Snackbar.Add("El propietario se encuentra en un estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        await OnValidSubmit.InvokeAsync();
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
            listaDocumento = diccionarios.Where(x => x.Catalogo == Catalogos.Documento).ToList();
        }
    }

    private void OnPresentaDocumentoChanged()
    {
        if (ReadOnly) return;

        if (!Propietario.PresentaDocumento)
        {
            selectedDocumento = null;
            Propietario.DocumentoId = null;
            Propietario.AutorDocumento = null;
            Propietario.FechaDocumento = null;
            Propietario.AreaTitulada = null;
            selectedUnidadMedida = null;
            Propietario.UnidadMedidaId = null;

            Propietario.Finca = null;
            Propietario.Tomo = null;
            Propietario.Folio = null;
            Propietario.Asiento = null;
            Propietario.FechaAdquisicion = null;
            Propietario.FechaRegistro = null;
        }
    }

    private void UnidadMedidaChanged(Diccionario? unidadMedida)
    {
        if (ReadOnly) return;
        selectedUnidadMedida = unidadMedida;
        Propietario.UnidadMedidaId = unidadMedida?.Id;
    }

    private void DocumentoChanged(Diccionario? documento)
    {
        if (ReadOnly) return;
        selectedDocumento = documento;
        Propietario.DocumentoId = documento?.Id;
    }

    private async Task<IEnumerable<Diccionario>> SearchUnidadMedida(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return listaUnidadMedida!;
        }

        return listaUnidadMedida!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task<IEnumerable<Diccionario>> SearchDocumento(string searchText, CancellationToken token)
    {
        await Task.Delay(5);
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return listaDocumento!;
        }

        return listaDocumento!
            .Where(c => c.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private async Task ShowModalPersonaSearchAsync()
    {
        if (ReadOnly) return;

        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            CloseButton = true,
            NoHeader = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };

        var dialog = await DialogService.ShowAsync<PersonaSearch>("Buscar Persona", options);
        var result = await dialog.Result;

        if (!result.Canceled && result.Data is Persona personaSeleccionada)
        {
            var personaResult = await GetPersonaDetails(personaSeleccionada.Id);

            if (personaResult != null)
            {
                persona = personaResult;
                Propietario.PersonaId = persona.Id;

                Snackbar.Add("Datos de la persona cargados con éxito.", Severity.Success);
            }
            else
            {
                Snackbar.Add("No se pudieron cargar los datos de la persona.", Severity.Warning);
            }

            StateHasChanged();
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
}