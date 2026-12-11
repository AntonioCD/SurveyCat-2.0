using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Colindantes;

public partial class ColindanteEdit
{
    private Colindante? colindante;
    private bool esSoloLectura;

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [Parameter] public int Id { get; set; }
    [Parameter] public int FichaId { get; set; }
    [SupplyParameterFromQuery(Name = "readOnly")] public bool ReadOnlyQuery { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var fichaTask = Repository.GetAsync<Ficha>($"api/fichas/{FichaId}");
        var colindanteTask = Repository.GetAsync<Colindante>($"api/colindantes/{Id}");

        await Task.WhenAll(fichaTask, colindanteTask);

        var fichaResponse = fichaTask.Result;
        if (!fichaResponse.Error && fichaResponse.Response != null)
        {
            esSoloLectura = ReadOnlyQuery || EstadoFichaHelper.EsSoloLectura(fichaResponse.Response.Estado?.Nombre);
        }
        else
        {
            esSoloLectura = ReadOnlyQuery;
        }

        var responseHttp = colindanteTask.Result;
        if (responseHttp.Error)
        {
            if (responseHttp.HttpResponseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=3");
            }
            else
            {
                var messageError = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add(messageError!, Severity.Error);
            }
        }
        else
        {
            colindante = responseHttp.Response;
        }
    }

    private async Task EditAsync()
    {
        if (esSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        colindante!.Ficha = null;
        colindante.Persona = null;
        colindante.PuntoCardinal = null;
        colindante.Conflicto = null;
        colindante.ViaGestion = null;

        var responseHttp = await Repository.PutAsync<Colindante>("api/colindantes", colindante);

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return;
        }

        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=3");
        Snackbar.Add("Colindante guardado exitosamente.", Severity.Success);
    }

    private void Return()
    {
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=3");
    }
}