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
[Route("api/pagos-recurrentes")]
public class PagosRecurrentesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PagosRecurrentesController(ApplicationDbContext db)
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
    public async Task<IActionResult> GetAll([FromQuery] bool? activo = null)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var query = _db.PagosRecurrentes
            .AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId && !p.IsDeleted);

        if (activo.HasValue)
        {
            query = query.Where(p => p.Activo == activo.Value);
        }

        var pagos = await query.OrderBy(p => p.DiaDelMes).ToListAsync();
        return Ok(pagos);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var pago = await _db.PagosRecurrentes
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId && !p.IsDeleted);

        if (pago == null)
        {
            return NotFound(new { mensaje = "Pago recurrente no encontrado." });
        }

        return Ok(pago);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearPagoRecurrenteDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var pago = new PagoRecurrente
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Concepto = dto.Concepto.Trim(),
            Monto = dto.Monto,
            DiaDelMes = dto.DiaDelMes,
            CategoriaId = dto.CategoriaId,
            Activo = dto.Activo,
            IsDeleted = false,
            UpdatedAt = DateTime.UtcNow
        };

        _db.PagosRecurrentes.Add(pago);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = pago.Id }, pago);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ActualizarPagoRecurrenteDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var pago = await _db.PagosRecurrentes
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId && !p.IsDeleted);

        if (pago == null)
        {
            return NotFound(new { mensaje = "Pago recurrente no encontrado." });
        }

        pago.Concepto = dto.Concepto.Trim();
        pago.Monto = dto.Monto;
        pago.DiaDelMes = dto.DiaDelMes;
        pago.CategoriaId = dto.CategoriaId;
        pago.Activo = dto.Activo;
        pago.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(pago);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var pago = await _db.PagosRecurrentes
            .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);

        if (pago == null)
        {
            return NotFound(new { mensaje = "Pago recurrente no encontrado." });
        }

        pago.IsDeleted = true;
        pago.Activo = false;
        pago.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Pago recurrente eliminado exitosamente." });
    }
}
