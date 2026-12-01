using System.ComponentModel.DataAnnotations;

namespace MiPresupuesto.Api.DTOs;

public record CrearPagoRecurrenteDto(
    [Required(ErrorMessage = "El concepto del pago recurrente es obligatorio.")]
    string Concepto,

    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a cero.")]
    decimal Monto,

    [Range(1, 31, ErrorMessage = "El día del mes debe estar entre 1 y 31.")]
    int DiaDelMes,

    [Range(1, int.MaxValue, ErrorMessage = "La categoría es obligatoria.")]
    int CategoriaId,

    bool Activo = true
);

public record ActualizarPagoRecurrenteDto(
    [Required(ErrorMessage = "El concepto del pago recurrente es obligatorio.")]
    string Concepto,

    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a cero.")]
    decimal Monto,

    [Range(1, 31, ErrorMessage = "El día del mes debe estar entre 1 y 31.")]
    int DiaDelMes,

    [Range(1, int.MaxValue, ErrorMessage = "La categoría es obligatoria.")]
    int CategoriaId,

    bool Activo = true
);
