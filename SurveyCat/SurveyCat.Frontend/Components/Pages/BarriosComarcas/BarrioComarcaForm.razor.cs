using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.BarriosComarcas;

public partial class BarrioComarcaForm
{
    private EditContext editContext = null!;
    private bool loading = true;
    private List<Diccionario> listaTipoUnidad = new();
    private Diccionario? selectedTipoUnidad;

    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [EditorRequired, Parameter] public BarrioComarca BarrioComarca { get; set; } = null!;
    [EditorRequired, Parameter] public EventCallback OnValidSubmit { get; set; }
    [EditorRequired, Parameter] public EventCallback ReturnAction { get; set; }

    protected override async Task OnInitializedAsync()
    {
        editContext = new(BarrioComarca);
        await LoadTiposUnidadAsync();

        if (BarrioComarca.TipoUnidadId.HasValue)
        {
            selectedTipoUnidad = listaTipoUnidad.FirstOrDefault(x => x.Id == BarrioComarca.TipoUnidadId.Value)
                                 ?? BarrioComarca.TipoUnidad;
        }
    }

    private async Task LoadTiposUnidadAsync()
    {
        loading = true;
        try
        {
            var responseHttp = await Repository.GetAsync<List<Diccionario>>("/api/diccionarios/combo");
            if (responseHttp.Error)
            {
                var message = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add(message!, Severity.Error);
                return;
            }

            if (responseHttp.Response != null)
            {
                listaTipoUnidad = responseHttp.Response
                    .Where(x => x.Activo &&
                                (x.Catalogo.Equals("TipoUnidadTerritorial", StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }
        }
        finally
        {
            loading = false;
        }
    }

    private void TipoUnidadChanged(Diccionario? tipoUnidad)
    {
        selectedTipoUnidad = tipoUnidad;
        BarrioComarca.TipoUnidadId = tipoUnidad?.Id;
        BarrioComarca.TipoUnidad = null;
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => BarrioComarca.TipoUnidadId));
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => selectedTipoUnidad));
    }

    private async Task HandleValidSubmitAsync()
    {
        if (selectedTipoUnidad == null || !BarrioComarca.TipoUnidadId.HasValue || BarrioComarca.TipoUnidadId.Value <= 0)
        {
            Snackbar.Add("Debe seleccionar un Tipo de Unidad.", Severity.Warning);
            return;
        }

        if (OnValidSubmit.HasDelegate)
        {
            await OnValidSubmit.InvokeAsync();
        }
    }

    private async Task<IEnumerable<Diccionario>> SearchTipoUnidad(string searchText, CancellationToken token)
    {
        await Task.Delay(5, token);
        if (string.IsNullOrWhiteSpace(searchText))
            return listaTipoUnidad;

        return listaTipoUnidad
            .Where(x => x.Nombre.Contains(searchText, StringComparison.InvariantCultureIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(x.Codigo) && x.Codigo.Contains(searchText, StringComparison.InvariantCultureIgnoreCase)))
            .ToList();
    }
}