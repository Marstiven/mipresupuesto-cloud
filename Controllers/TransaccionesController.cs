using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiPresupuesto.Api.Data;
using MiPresupuesto.Api.DTOs;

namespace MiPresupuesto.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/transacciones")]
public class TransaccionesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public TransaccionesController(ApplicationDbContext db)
    {
        _db = db;
    }

    private Guid? ObtenerUsuarioId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        if (claim == null || !Guid.TryParse(claim.Value, out var usuarioId))
        {
            return null;
        }
        return usuarioId;
    }

    /// <summary>
    /// Retorna el historial paginado y filtrado de transacciones del usuario.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedTransaccionesResponseDto>> GetHistorial(
        [FromQuery] int? mes = null,
        [FromQuery] int? anio = null,
        [FromQuery] string? tipo = null,
        [FromQuery] int? categoriaId = null,
        [FromQuery] string? cuenta = null,
        [FromQuery] string? buscar = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted);

        if (anio.HasValue && mes.HasValue && mes.Value >= 1 && mes.Value <= 12)
        {
            var inicioMes = new DateTime(anio.Value, mes.Value, 1, 0, 0, 0, DateTimeKind.Utc);
            var finMes = inicioMes.AddMonths(1);
            query = query.Where(t => t.Fecha >= inicioMes && t.Fecha < finMes);
        }
        else if (anio.HasValue)
        {
            var inicioAnio = new DateTime(anio.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var finAnio = inicioAnio.AddYears(1);
            query = query.Where(t => t.Fecha >= inicioAnio && t.Fecha < finAnio);
        }
        else if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12)
        {
            query = query.Where(t => t.Fecha.Month == mes.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            var tipoTrim = tipo.Trim();
            query = query.Where(t => t.Tipo == tipoTrim);
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(t => t.CategoriaId == categoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(cuenta))
        {
            var cuentaTrim = cuenta.Trim();
            query = query.Where(t => t.Cuenta == cuentaTrim);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(t => EF.Functions.ILike(t.Descripcion, $"%{termino}%"));
        }

        var totalesPorTipo = await query
            .GroupBy(t => t.Tipo)
            .Select(g => new { Tipo = g.Key, Total = g.Sum(x => x.Monto), Cantidad = g.Count() })
            .ToListAsync();

        var totalRegistros = totalesPorTipo.Sum(x => x.Cantidad);
        var totalIngresos = totalesPorTipo.Where(x => x.Tipo == "Ingreso").Sum(x => x.Total);
        var totalGastos = totalesPorTipo.Where(x => x.Tipo == "Gasto").Sum(x => x.Total);
        var totalPaginas = totalRegistros == 0 ? 0 : (int)Math.Ceiling(totalRegistros / (double)pageSize);

        var items = await query
            .OrderByDescending(t => t.Fecha)
            .ThenByDescending(t => t.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedTransaccionesResponseDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRegistros = totalRegistros,
            TotalPaginas = totalPaginas,
            TotalIngresos = totalIngresos,
            TotalGastos = totalGastos
        });
    }
}
