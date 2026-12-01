namespace MiPresupuesto.Api.DTOs;

public class DiagnosticoFinancieroDto
{
    public decimal IngresoMensualPromedio { get; set; }
    public decimal GastosFijos { get; set; }
    public decimal GastosVariables { get; set; }
    public decimal TotalDeudaPendiente { get; set; }
    public decimal SumaPagosMinimosMensuales { get; set; }
    public decimal DtiPorcentaje { get; set; }
    public string EstadoDti { get; set; } = "Saludable"; // Saludable, Alerta, Critico
    public decimal FlujoCajaLibre { get; set; }
    public string MensajeDiagnostico { get; set; } = string.Empty;
}

public class SimularRutasRequestDto
{
    public decimal AporteExtraMensual { get; set; } = 0;
}

public class PasoCronogramaDto
{
    public int Mes { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal TotalInteres { get; set; }
    public decimal SaldoRestanteTotal { get; set; }
    public string? DeudaEnFoco { get; set; }
    public string? DeudaLiquidadaEsteMes { get; set; }
}

public class RutaAmortizacionDto
{
    public string NombreEstrategia { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int MesesParaLiquidar { get; set; }
    public decimal TotalInteresesPagados { get; set; }
    public decimal AhorroNetoIntereses { get; set; }
    public int AhorroMeses { get; set; }
    public List<PasoCronogramaDto> Cronograma { get; set; } = new();
}

public class SimularRutasResponseDto
{
    public decimal AporteExtraMensual { get; set; }
    public string RecomendacionPrincipal { get; set; } = string.Empty;
    public RutaAmortizacionDto EstrategiaAvalancha { get; set; } = new();
    public RutaAmortizacionDto EstrategiaBolaNieve { get; set; } = new();
}

public class RecomendacionDto
{
    public string Id { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Tipo { get; set; } = "FugaHormiga"; // FugaHormiga, Suscripcion, VencimientoProximo, OptimizacionTasa
    public decimal MontoAhorroEstimado { get; set; }
    public string AccionSugerida { get; set; } = string.Empty;
    public string? CategoriaRelacionada { get; set; }
}
