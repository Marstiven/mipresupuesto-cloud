using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiPresupuesto.Api.Data;
using MiPresupuesto.Api.DTOs;
using MiPresupuesto.Api.Models;

namespace MiPresupuesto.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public CuentasController(ApplicationDbContext db)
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

    [HttpGet]
    public async Task<ActionResult<List<CuentaFinancieraResponseDto>>> GetAll()
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var cuentas = await _db.CuentasFinancieras
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && !c.IsDeleted)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        // Calcular ingresos y gastos por nombre de cuenta en una sola consulta agrupada (evita N+1)
        var movimientosPorCuenta = await _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted && t.Cuenta != "")
            .GroupBy(t => new { t.Cuenta, t.Tipo })
            .Select(g => new { g.Key.Cuenta, g.Key.Tipo, Total = g.Sum(x => x.Monto) })
            .ToListAsync();

        var resultado = cuentas.Select(c =>
        {
            var ingresos = movimientosPorCuenta
                .Where(m => string.Equals(m.Cuenta.Trim(), c.Nombre.Trim(), StringComparison.OrdinalIgnoreCase) && m.Tipo == "Ingreso")
                .Sum(m => m.Total);

            var gastos = movimientosPorCuenta
                .Where(m => string.Equals(m.Cuenta.Trim(), c.Nombre.Trim(), StringComparison.OrdinalIgnoreCase) && m.Tipo == "Gasto")
                .Sum(m => m.Total);

            return MapearCuentaConSaldo(c, ingresos, gastos);
        }).ToList();

        return Ok(resultado);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CuentaFinancieraResponseDto>> GetById(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var cuenta = await _db.CuentasFinancieras
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId && !c.IsDeleted);

        if (cuenta == null)
        {
            return NotFound(new { mensaje = "Cuenta no encontrada." });
        }

        var nombreNormalizado = cuenta.Nombre.Trim().ToLowerInvariant();
        var movimientos = await _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted && t.Cuenta.ToLower() == nombreNormalizado)
            .GroupBy(t => t.Tipo)
            .Select(g => new { Tipo = g.Key, Total = g.Sum(x => x.Monto) })
            .ToListAsync();

        var ingresos = movimientos.Where(m => m.Tipo == "Ingreso").Sum(m => m.Total);
        var gastos = movimientos.Where(m => m.Tipo == "Gasto").Sum(m => m.Total);

        return Ok(MapearCuentaConSaldo(cuenta, ingresos, gastos));
    }

    [HttpPost]
    public async Task<ActionResult<CuentaFinancieraResponseDto>> Create([FromBody] CrearCuentaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var cuenta = new CuentaFinanciera
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nombre = dto.Nombre.Trim(),
            Tipo = string.IsNullOrWhiteSpace(dto.Tipo) ? "Corriente" : dto.Tipo.Trim(),
            SaldoInicial = dto.SaldoInicial,
            Icono = string.IsNullOrWhiteSpace(dto.Icono) ? "💳" : dto.Icono.Trim(),
            IsDeleted = false,
            UpdatedAt = DateTime.UtcNow
        };

        _db.CuentasFinancieras.Add(cuenta);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = cuenta.Id }, MapearCuentaConSaldo(cuenta, 0, 0));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CuentaFinancieraResponseDto>> Update(Guid id, [FromBody] ActualizarCuentaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var cuenta = await _db.CuentasFinancieras
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId && !c.IsDeleted);

        if (cuenta == null)
        {
            return NotFound(new { mensaje = "Cuenta no encontrada." });
        }

        cuenta.Nombre = dto.Nombre.Trim();
        cuenta.Tipo = string.IsNullOrWhiteSpace(dto.Tipo) ? cuenta.Tipo : dto.Tipo.Trim();
        cuenta.SaldoInicial = dto.SaldoInicial;
        cuenta.Icono = string.IsNullOrWhiteSpace(dto.Icono) ? cuenta.Icono : dto.Icono.Trim();
        cuenta.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var nombreNormalizado = cuenta.Nombre.Trim().ToLowerInvariant();
        var movimientos = await _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted && t.Cuenta.ToLower() == nombreNormalizado)
            .GroupBy(t => t.Tipo)
            .Select(g => new { Tipo = g.Key, Total = g.Sum(x => x.Monto) })
            .ToListAsync();

        var ingresos = movimientos.Where(m => m.Tipo == "Ingreso").Sum(m => m.Total);
        var gastos = movimientos.Where(m => m.Tipo == "Gasto").Sum(m => m.Total);

        return Ok(MapearCuentaConSaldo(cuenta, ingresos, gastos));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var cuenta = await _db.CuentasFinancieras
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId);

        if (cuenta == null)
        {
            return NotFound(new { mensaje = "Cuenta no encontrada." });
        }

        cuenta.IsDeleted = true;
        cuenta.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Cuenta eliminada exitosamente." });
    }

    private static CuentaFinancieraResponseDto MapearCuentaConSaldo(CuentaFinanciera c, decimal ingresos, decimal gastos)
    {
        return new CuentaFinancieraResponseDto
        {
            Id = c.Id,
            UsuarioId = c.UsuarioId,
            Nombre = c.Nombre,
            Tipo = c.Tipo,
            SaldoInicial = c.SaldoInicial,
            TotalIngresos = ingresos,
            TotalGastos = gastos,
            SaldoActual = c.SaldoInicial + ingresos - gastos,
            Icono = c.Icono,
            UpdatedAt = c.UpdatedAt
        };
    }
}
