using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPresupuesto.Api.DTOs;
using MiPresupuesto.Api.Services;

namespace MiPresupuesto.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AsistenteController : ControllerBase
{
    private readonly IAsistenteEconomicoService _asistenteService;

    public AsistenteController(IAsistenteEconomicoService asistenteService)
    {
        _asistenteService = asistenteService;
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
    /// Retorna el diagnóstico de salud financiera, ratio de endeudamiento DTI y semáforo de riesgo.
    /// </summary>
    [HttpGet("diagnostico")]
    public async Task<IActionResult> GetDiagnostico()
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var diagnostico = await _asistenteService.ObtenerDiagnosticoAsync(usuarioId);
        return Ok(diagnostico);
    }

    /// <summary>
    /// Simula las rutas de amortización (Método Avalancha vs Método Bola de Nieve vs Pago Mínimo) dado un aporte mensual extra opcional.
    /// </summary>
    [HttpPost("simular-rutas")]
    public async Task<IActionResult> SimularRutas([FromBody] SimularRutasRequestDto? request)
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var aporteExtra = request?.AporteExtraMensual ?? 0m;
        var simulacion = await _asistenteService.SimularRutasLiquidacionAsync(usuarioId, aporteExtra);
        return Ok(simulacion);
    }

    /// <summary>
    /// Escanea transacciones y deudas recientes para sugerir recortes de gastos hormiga, optimización de suscripciones y alertas financieras.
    /// </summary>
    [HttpGet("recomendaciones")]
    public async Task<ActionResult<List<RecomendacionDto>>> GetRecomendaciones()
    {
        if (ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized(new { mensaje = "Usuario no autenticado o token inválido." });
        }

        var recomendaciones = await _asistenteService.GenerarRecomendacionesAsync(usuarioId);
        return Ok(recomendaciones);
    }
}
