using Microsoft.AspNetCore.Components;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.DTOs;

namespace SurveyCat.Frontend.Components.Pages.ControlesCalidad;

public partial class ObservacionesCCPanel
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [Parameter, EditorRequired] public long FichaId { get; set; }
    [Parameter] public bool PuedeResolver { get; set; } = true;
    [Parameter] public EventCallback OnObservacionesResueltas { get; set; }

    private DetalleFichaCCDto? detalle;
    private bool cargando = true;
    private bool resolviendo = false;

    protected override async Task OnParametersSetAsync()
    {
        if (FichaId > 0)
            await CargarAsync();
    }

    public async Task CargarAsync()
    {
        cargando = true;
        try
        {
            var resp = await Repository.GetAsync<DetalleFichaCCDto>($"/api/controles-calidad/ficha/{FichaId}/detalle");
            if (!resp.Error)
                detalle = resp.Response;
        }
        finally
        {
            cargando = false;
        }
    }

    private async Task MarcarTodasResueltasAsync()
    {
        if (detalle == null)
            return;

        var pendientesIds = detalle.Observaciones
            .Where(o => !o.Resuelta)
            .Select(o => o.Id)
            .ToList();

        if (pendientesIds.Count == 0)
            return;

        resolviendo = true;
        try
        {
            var dto = new ResolverObservacionesCCDto
            {
                FichaId = FichaId,
                ObservacionIds = pendientesIds
            };

            var resp = await Repository.PostAsync("/api/controles-calidad/resolver-observaciones", dto);
            if (resp.Error)
            {
                Snackbar.Add(await resp.GetErrorMessageAsync() ?? "No se pudieron marcar las observaciones como resueltas.", Severity.Error);
                return;
            }

            Snackbar.Add("Observaciones marcadas como corregidas.", Severity.Success);
            await CargarAsync();

            if (OnObservacionesResueltas.HasDelegate)
                await OnObservacionesResueltas.InvokeAsync();
        }
        finally
        {
            resolviendo = false;
        }
    }
}