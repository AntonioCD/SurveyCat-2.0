using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Conflictos;

public partial class ConflictoEdit
{
    private Conflicto? conflicto;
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
        var conflictoTask = Repository.GetAsync<Conflicto>($"api/conflictos/{Id}");

        await Task.WhenAll(fichaTask, conflictoTask);

        var fichaResponse = fichaTask.Result;
        if (!fichaResponse.Error && fichaResponse.Response != null)
        {
            esSoloLectura = ReadOnlyQuery || EstadoFichaHelper.EsSoloLectura(fichaResponse.Response.Estado?.Nombre);
        }
        else
        {
            esSoloLectura = ReadOnlyQuery;
        }

        var responseHttp = conflictoTask.Result;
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
            conflicto = responseHttp.Response;
        }
    }

    private async Task EditAsync()
    {
        if (esSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        if (conflicto == null) return;

        conflicto.Ficha = null;
        conflicto.TipoConflicto = null;
        conflicto.ViaGestion = null;

        var responseHttp = await Repository.PutAsync<Conflicto>("/api/conflictos", conflicto);

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return;
        }

        Snackbar.Add("Conflicto actualizado exitosamente.", Severity.Success);
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=3");
    }

    private void Return()
    {
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=3");
    }
}