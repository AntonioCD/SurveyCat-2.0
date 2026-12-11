using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Components.Shared;
using SurveyCat.Frontend.Helpers;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.DocumentosAnexos;

public partial class DocumentoAnexoEdit
{
    private DocumentoAnexo? documentoAnexo;
    private bool esSoloLectura;

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [Parameter] public long Id { get; set; }
    [Parameter] public int FichaId { get; set; }
    [Parameter] public string CodEncuesta { get; set; } = string.Empty;
    [SupplyParameterFromQuery(Name = "readOnly")] public bool ReadOnlyQuery { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var fichaTask = Repository.GetAsync<Ficha>($"api/fichas/{FichaId}");
        var documentoTask = Repository.GetAsync<DocumentoAnexo>($"api/documentosAnexos/{Id}");

        await Task.WhenAll(fichaTask, documentoTask);

        var fichaResponse = fichaTask.Result;
        if (!fichaResponse.Error && fichaResponse.Response != null)
        {
            esSoloLectura = ReadOnlyQuery || EstadoFichaHelper.EsSoloLectura(fichaResponse.Response.Estado?.Nombre);
        }
        else
        {
            esSoloLectura = ReadOnlyQuery;
        }

        var responseHttp = documentoTask.Result;
        if (responseHttp.Error)
        {
            if (responseHttp.HttpResponseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=4");
            }
            else
            {
                var messageError = await responseHttp.GetErrorMessageAsync();
                Snackbar.Add(messageError!, Severity.Error);
            }
        }
        else
        {
            documentoAnexo = responseHttp.Response;
        }
    }

    private async Task EditAsync()
    {
        if (esSoloLectura)
        {
            Snackbar.Add("La ficha se encuentra en estado de solo lectura y no puede modificarse.", Severity.Warning);
            return;
        }

        if (documentoAnexo == null) return;

        documentoAnexo.Ficha = null;
        documentoAnexo.Documento = null;

        var responseHttp = await Repository.PutAsync<DocumentoAnexo>("api/documentosAnexos", documentoAnexo);

        if (responseHttp.Error)
        {
            var messageError = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(messageError!, Severity.Error);
            return;
        }

        Snackbar.Add("Documento Anexo guardado exitosamente.", Severity.Success);
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=4");
    }

    private void Return()
    {
        NavigationManager.NavigateTo($"/fichas/edit/{FichaId}?tab=4");
    }
}