using System.ComponentModel.DataAnnotations;

namespace MiPresupuesto.Api.DTOs;

public record CrearCuentaDto(
    [Required(ErrorMessage = "El nombre de la cuenta es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar 120 caracteres.")]
    string Nombre,

    [MaxLength(50)]
    string? Tipo,

    decimal SaldoInicial,

    [MaxLength(20)]
    string? Icono
);

public record ActualizarCuentaDto(
    [Required(ErrorMessage = "El nombre de la cuenta es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar 120 caracteres.")]
    string Nombre,

    [MaxLength(50)]
    string? Tipo,

    decimal SaldoInicial,

    [MaxLength(20)]
    string? Icono
);

public class CuentaFinancieraResponseDto
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Corriente";
    public decimal SaldoInicial { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalGastos { get; set; }
    public decimal SaldoActual { get; set; }
    public string Icono { get; set; } = "💳";
    public DateTime UpdatedAt { get; set; }
}
