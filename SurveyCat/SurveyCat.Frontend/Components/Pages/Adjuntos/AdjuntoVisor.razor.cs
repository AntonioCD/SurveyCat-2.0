using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace SurveyCat.Frontend.Components.Pages.Adjuntos;

public partial class AdjuntoVisor
{
    [CascadingParameter] IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter] public string DocumentoUrl { get; set; } = string.Empty;
    [Parameter] public string NombreArchivo { get; set; } = string.Empty;

    private string containerId = $"viewer-{Guid.NewGuid().ToString("N")}";
    private double zoomScale = 1.0;

    private async Task ZoomIn()
    {
        if (zoomScale < 3.5)
        {
            zoomScale = Math.Round(zoomScale + 0.25, 2);
            await ScrollToTopAsync();
        }
    }

    private async Task ZoomOut()
    {
        if (zoomScale > 0.5)
        {
            zoomScale = Math.Round(zoomScale - 0.25, 2);
            await ScrollToTopAsync();
        }
    }

    private async Task ResetZoom()
    {
        zoomScale = 1.0;
        await ScrollToTopAsync();
    }

    private async Task ScrollToTopAsync()
    {
        await JSRuntime.InvokeVoidAsync("eval", $"let el = document.getElementById('{containerId}'); if(el) {{ el.scrollTop = 0; el.scrollLeft = 0; }}");
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !DocumentoUrl.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            await JSRuntime.InvokeVoidAsync("inicializarArrastre", containerId);
            await ScrollToTopAsync();
        }
    }

    private async Task ToggleFullscreen()
    {
        await JSRuntime.InvokeVoidAsync("eval", $@"
            let el = document.getElementById('{containerId}');
            if(el) {{
                if(!document.fullscreenElement) {{
                    el.requestFullscreen().then(() => {{ el.scrollTop = 0; el.scrollLeft = 0; }}).catch(() => {{}});
                }} else {{
                    document.exitFullscreen().then(() => {{ el.scrollTop = 0; el.scrollLeft = 0; }}).catch(() => {{}});
                }}
            }}
        ");
    }

    private void Cerrar() => MudDialog.Close();
}