using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Ocupantes;

public partial class OcupanteEdit
{
    private Ocupante? ocupante;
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
        var ocupanteTask = Repository.GetAsync<Ocupante>($"api/ocupantes/{Id}");

        await Task.WhenAll(fichaTask, ocupanteTask);

        var fichaResponse = fichaTask.Result;
        if (!fichaResponse.Error && fichaResponse.Response != null)
        {
            esSoloLectura = ReadOnlyQuery || EstadoFichaHelper.EsSoloLectura(fichaResponse.Response?.Estado?.Nombre);
        }
        else
        {
            esSoloLectura = ReadOnlyQuery;
        }

        var responseHttp = ocupanteTask.Result;
        if (responseHttp.Error)
        {
            if (responseHttp.HttpResponseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=2");
            }
            else
            {
                var messageError = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add(messageError!, Severity.Error);
            }
        }
        else
        {
            ocupante = responseHttp.Response;
        }
    }

    private async Task EditAsync()
    {
        if (esSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        ocupante!.Ficha = null;
        ocupante.Persona = null;
        ocupante.Parentesco = null;

        var responseHttp = await Repository.PutAsync<Ocupante>("api/ocupantes", ocupante);

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return;
        }

        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=2");
        Snackbar.Add("Ocupante guardado exitosamente.", Severity.Success);
    }

    private void Return()
    {
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=2");
    }
}