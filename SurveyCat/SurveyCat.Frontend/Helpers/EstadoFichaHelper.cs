namespace SurveyCat.Frontend.Helpers;

public static class EstadoFichaHelper
{
    private static readonly string[] EstadosEditables =
    [
        "Digitaci",   // Digitación
        "Enviad",     // Enviado
        "Correcci"    // En corrección
    ];

    private static readonly string[] EstadosBloqueados =
    [
        "Digitado",
        "Aprobad",    // Aprobado / Aprobada
        "Archivad",   // Archivado / Archivada
        "Calidad",    // Control de calidad / En calidad
        "Revisi",     // En revisión / Revisado
        "Finaliz",    // Finalizado
        "Cerrad"      // Cerrado
    ];

    public static bool EsSoloLectura(string? nombreEstado)
    {
        if (string.IsNullOrWhiteSpace(nombreEstado))
            return false;

        var estado = nombreEstado.Trim();

        if (EstadosEditables.Any(prefijo =>
                estado.Contains(prefijo, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (EstadosBloqueados.Any(prefijo =>
                estado.Contains(prefijo, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }
}
