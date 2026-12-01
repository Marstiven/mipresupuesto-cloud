using System.ComponentModel.DataAnnotations;

namespace MiPresupuesto.Api.DTOs;

public record CrearDeudaDto(
    [Required(ErrorMessage = "El nombre de la deuda es obligatorio.")]
    string Nombre,

    string? Acreedor,

    [Range(0.01, double.MaxValue, ErrorMessage = "El monto original debe ser mayor a cero.")]
    decimal MontoOriginal,

    [Range(0, double.MaxValue, ErrorMessage = "El saldo pendiente no puede ser negativo.")]
    decimal SaldoPendiente,

    [Range(0, 100, ErrorMessage = "La tasa de interés anual debe estar entre 0% y 100%.")]
    decimal TasaInteresAnual,

    [Range(0, double.MaxValue, ErrorMessage = "El pago mínimo mensual no puede ser negativo.")]
    decimal PagoMinimoMensual,

    int? DiaCorte,
    int? DiaLimitePago,

    string? TipoDeuda,
    string? Notas
);

public record ActualizarDeudaDto(
    [Required(ErrorMessage = "El nombre de la deuda es obligatorio.")]
    string Nombre,

    string? Acreedor,

    [Range(0, double.MaxValue, ErrorMessage = "El saldo pendiente no puede ser negativo.")]
    decimal SaldoPendiente,

    [Range(0, 100, ErrorMessage = "La tasa de interés anual debe estar entre 0% y 100%.")]
    decimal TasaInteresAnual,

    [Range(0, double.MaxValue, ErrorMessage = "El pago mínimo mensual no puede ser negativo.")]
    decimal PagoMinimoMensual,

    int? DiaCorte,
    int? DiaLimitePago,

    string? TipoDeuda,
    string? Estado,
    string? Notas
);

public record AbonarDeudaDto(
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto de abono debe ser mayor a cero.")]
    decimal MontoAbono,

    string? Notas
);

public record RegistrarAbonoDeudaDto(
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a cero.")]
    decimal Monto,

    DateTime? Fecha,

    [MaxLength(120, ErrorMessage = "La cuenta no puede superar 120 caracteres.")]
    string? Cuenta,

    string? Nota,

    bool CrearTransaccion = true
);
