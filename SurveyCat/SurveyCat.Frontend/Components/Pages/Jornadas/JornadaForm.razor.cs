using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SurveyCat.Shared.Entities;

namespace SurveyCat.Frontend.Components.Pages.Jornadas;

public partial class JornadaForm
{
    private EditContext editContext = null!;

    [EditorRequired, Parameter] public Jornada Jornada { get; set; } = null!;
    [EditorRequired, Parameter] public EventCallback OnValidSubmit { get; set; }
    [EditorRequired, Parameter] public EventCallback ReturnAction { get; set; }

    protected override void OnInitialized()
    {
        editContext = new(Jornada);
    }

    private void OnCodJornadaAfterChanged()
    {
        if (!string.IsNullOrEmpty(Jornada.CodJornada))
        {
            Jornada.CodJornada = Jornada.CodJornada.Trim().ToUpperInvariant();
        }
    }

    private void SugerirCodigoJornada()
    {
        var fechaBase = Jornada.FechaInicio ?? DateTime.Today;
        Jornada.CodJornada = $"J{fechaBase.Month:00}-{fechaBase.Year:0000}";
        editContext?.NotifyFieldChanged(FieldIdentifier.Create(() => Jornada.CodJornada));
    }
}