using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Propietarios;

public partial class PropietarioEdit
{
    private Propietario? propietario;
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
        var propietarioTask = Repository.GetAsync<Propietario>($"api/propietarios/{Id}");

        await Task.WhenAll(fichaTask, propietarioTask);

        var fichaResponse = fichaTask.Result;
        if (!fichaResponse.Error && fichaResponse.Response != null)
        {
            esSoloLectura = ReadOnlyQuery || EstadoFichaHelper.EsSoloLectura(fichaResponse.Response?.Estado?.Nombre);
        }
        else
        {
            esSoloLectura = ReadOnlyQuery;
        }

        var responseHttp = propietarioTask.Result;
        if (responseHttp.Error)
        {
            if (responseHttp.HttpResponseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                NavigationManager.NavigateTo("propietarios");
            }
            else
            {
                var messageError = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add(messageError!, Severity.Error);
            }
        }
        else
        {
            propietario = responseHttp.Response;
        }
    }

    private async Task EditAsync()
    {
        if (esSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        propietario!.Ficha = null;
        propietario.Persona = null;
        propietario!.Documento = null;
        propietario.UnidadMedida = null;

        var responseHttp = await Repository.PutAsync("api/propietarios", propietario);

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return;
        }

        Return();
        Snackbar.Add("Registro guardado.", Severity.Success);
    }

    private void Return()
    {
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=1");
    }
}