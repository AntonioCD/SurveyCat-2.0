namespace SurveyCat.Frontend.Helpers;

public static class FichaEstadoHelper
{
    public static bool EsSoloLectura(string? nombreEstado)
    {
        if (string.IsNullOrWhiteSpace(nombreEstado))
            return false;

        var estado = nombreEstado.Trim();

        // Estados iniciales / editables: Digitación, Enviado, En corrección
        if (estado.Contains("Digitaci", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Enviad", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Correcci", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Estados bloqueados: Digitado, Control de Calidad, Aprobado, Archivado o posteriores
        if (estado.Contains("Digitado", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Aprobad", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Archivad", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Calidad", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Revisi", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Finaliz", StringComparison.OrdinalIgnoreCase) ||
            estado.Contains("Cerrad", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }
}