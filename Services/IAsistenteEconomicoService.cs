using MiPresupuesto.Api.DTOs;

namespace MiPresupuesto.Api.Services;

public interface IAsistenteEconomicoService
{
    Task<DiagnosticoFinancieroDto> ObtenerDiagnosticoAsync(Guid usuarioId);
    Task<SimularRutasResponseDto> SimularRutasLiquidacionAsync(Guid usuarioId, decimal aporteExtraMensual);
    Task<List<RecomendacionDto>> GenerarRecomendacionesAsync(Guid usuarioId);
}
