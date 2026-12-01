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
[Route("api/[controller]")]
public class DeudasController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<DeudasController> _logger;

    public DeudasController(ApplicationDbContext db, ILogger<DeudasController> logger)
    {
        _db = db;
        _logger = logger;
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
    public async Task<IActionResult> GetAll([FromQuery] string? estado = null)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var query = _db.Deudas.Where(d => d.UsuarioId == usuarioId && !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            query = query.Where(d => d.Estado == estado.Trim());
        }

        var deudas = await query.OrderByDescending(d => d.SaldoPendiente).ToListAsync();
        return Ok(deudas);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = await _db.Deudas.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId && !d.IsDeleted);
        if (deuda == null)
        {
            return NotFound(new { mensaje = "Deuda no encontrada." });
        }

        return Ok(deuda);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearDeudaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = new Deuda
        {
            UsuarioId = usuarioId,
            Nombre = dto.Nombre.Trim(),
            Acreedor = dto.Acreedor?.Trim() ?? string.Empty,
            MontoOriginal = dto.MontoOriginal,
            SaldoPendiente = dto.SaldoPendiente,
            TasaInteresAnual = dto.TasaInteresAnual,
            PagoMinimoMensual = dto.PagoMinimoMensual,
            DiaCorte = dto.DiaCorte,
            DiaLimitePago = dto.DiaLimitePago,
            TipoDeuda = string.IsNullOrWhiteSpace(dto.TipoDeuda) ? "TarjetaCredito" : dto.TipoDeuda.Trim(),
            Estado = dto.SaldoPendiente <= 0 ? "Liquidada" : "Activa",
            Notas = dto.Notas?.Trim(),
            UpdatedAt = DateTime.UtcNow
        };

        _db.Deudas.Add(deuda);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = deuda.Id }, deuda);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ActualizarDeudaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = await _db.Deudas.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId && !d.IsDeleted);
        if (deuda == null)
        {
            return NotFound(new { mensaje = "Deuda no encontrada." });
        }

        deuda.Nombre = dto.Nombre.Trim();
        deuda.Acreedor = dto.Acreedor?.Trim() ?? string.Empty;
        deuda.SaldoPendiente = dto.SaldoPendiente;
        deuda.TasaInteresAnual = dto.TasaInteresAnual;
        deuda.PagoMinimoMensual = dto.PagoMinimoMensual;
        deuda.DiaCorte = dto.DiaCorte;
        deuda.DiaLimitePago = dto.DiaLimitePago;
        deuda.TipoDeuda = string.IsNullOrWhiteSpace(dto.TipoDeuda) ? deuda.TipoDeuda : dto.TipoDeuda.Trim();
        deuda.Estado = string.IsNullOrWhiteSpace(dto.Estado) 
            ? (deuda.SaldoPendiente <= 0 ? "Liquidada" : "Activa") 
            : dto.Estado.Trim();
        deuda.Notas = dto.Notas?.Trim();
        deuda.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(deuda);
    }

    [HttpPost("{id:guid}/abonar")]
    public async Task<IActionResult> Abonar(Guid id, [FromBody] AbonarDeudaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = await _db.Deudas.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId && !d.IsDeleted);
        if (deuda == null)
        {
            return NotFound(new { mensaje = "Deuda no encontrada." });
        }

        if (deuda.SaldoPendiente <= 0)
        {
            return BadRequest(new { mensaje = "Esta deuda ya se encuentra liquidada en su totalidad." });
        }

        var nuevoSaldo = Math.Max(0, deuda.SaldoPendiente - dto.MontoAbono);
        deuda.SaldoPendiente = nuevoSaldo;
        if (nuevoSaldo == 0)
        {
            deuda.Estado = "Liquidada";
        }
        deuda.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Abono de {Monto} aplicado a la deuda {DeudaId}. Saldo restante: {Saldo}", dto.MontoAbono, deuda.Id, deuda.SaldoPendiente);

        return Ok(new
        {
            mensaje = nuevoSaldo == 0 ? "¡Felicitaciones! Has liquidado esta deuda por completo." : "Abono aplicado exitosamente.",
            deuda
        });
    }

    /// <summary>
    /// Registra un abono atómico a la deuda y opcionalmente genera la transacción de gasto vinculada.
    /// </summary>
    [HttpPost("{id:guid}/abonos")]
    public async Task<IActionResult> RegistrarAbonoAtomico(Guid id, [FromBody] RegistrarAbonoDeudaDto dto)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = await _db.Deudas.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId && !d.IsDeleted);
        if (deuda == null)
        {
            return NotFound(new { mensaje = "Deuda no encontrada." });
        }

        if (deuda.SaldoPendiente <= 0)
        {
            return BadRequest(new { mensaje = "Esta deuda ya se encuentra liquidada en su totalidad." });
        }

        var ahora = DateTime.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var nuevoSaldo = Math.Max(0, deuda.SaldoPendiente - dto.Monto);
        deuda.SaldoPendiente = nuevoSaldo;
        if (nuevoSaldo == 0)
        {
            deuda.Estado = "Liquidada";
        }
        deuda.UpdatedAt = ahora;

        Guid? transaccionId = null;
        if (dto.CrearTransaccion)
        {
            var fechaTx = dto.Fecha.HasValue
                ? (dto.Fecha.Value.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(dto.Fecha.Value, DateTimeKind.Utc)
                    : dto.Fecha.Value.ToUniversalTime())
                : ahora;

            var nota = string.IsNullOrWhiteSpace(dto.Nota) ? string.Empty : $" - {dto.Nota.Trim()}";
            var cuenta = (dto.Cuenta ?? string.Empty).Trim();
            if (cuenta.Length > 120) cuenta = cuenta[..120];

            var transaccion = new Transaccion
            {
                Id = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Monto = dto.Monto,
                Descripcion = $"Abono a deuda: {deuda.Nombre}{nota}",
                Fecha = fechaTx,
                Tipo = "Gasto",
                CategoriaId = 5, // Préstamos y Tarjetas
                Cuenta = cuenta,
                DeudaId = deuda.Id,
                EsGastoFijo = false,
                IsDeleted = false,
                UpdatedAt = ahora
            };

            _db.Transacciones.Add(transaccion);
            transaccionId = transaccion.Id;
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Abono atómico de {Monto} aplicado a deuda {DeudaId}. Transacción vinculada: {TransaccionId}. Saldo restante: {Saldo}",
            dto.Monto, deuda.Id, transaccionId, deuda.SaldoPendiente);

        return Ok(new
        {
            mensaje = nuevoSaldo == 0 ? "¡Felicitaciones! Has liquidado esta deuda por completo." : "Abono aplicado exitosamente.",
            deuda,
            transaccionId
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var deuda = await _db.Deudas.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId);
        if (deuda == null)
        {
            return NotFound(new { mensaje = "Deuda no encontrada." });
        }

        // Soft-delete para propagación offline
        deuda.IsDeleted = true;
        deuda.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Deuda eliminada exitosamente." });
    }
}
