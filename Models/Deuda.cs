namespace MiPresupuesto.Api.Models;

public class Deuda
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public string Acreedor { get; set; } = string.Empty;
    public decimal MontoOriginal { get; set; }
    public decimal SaldoPendiente { get; set; }
    public decimal TasaInteresAnual { get; set; } // Porcentaje anual (ej: 28.5)
    public decimal PagoMinimoMensual { get; set; }

    public int? DiaCorte { get; set; }
    public int? DiaLimitePago { get; set; }

    public string TipoDeuda { get; set; } = "TarjetaCredito"; // TarjetaCredito, PrestamoPersonal, Hipotecario, Vehicular, Otro
    public string Estado { get; set; } = "Activa"; // Activa, Liquidada, Pausada
    public string? Notas { get; set; }

    public bool IsDeleted { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
