using MiPresupuesto.Api.Models;

namespace MiPresupuesto.Api.DTOs;

public class PagedTransaccionesResponseDto
{
    public List<Transaccion> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRegistros { get; set; }
    public int TotalPaginas { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalGastos { get; set; }
}
