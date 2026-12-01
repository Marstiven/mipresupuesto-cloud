using System.ComponentModel.DataAnnotations;

namespace MiPresupuesto.Api.Models;

public class CuentaFinanciera
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }

    [MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Tipo { get; set; } = "Corriente"; // Corriente, Efectivo, Ahorro, TarjetaCredito

    public decimal SaldoInicial { get; set; }

    [MaxLength(20)]
    public string Icono { get; set; } = "💳";

    public bool IsDeleted { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
