using Microsoft.EntityFrameworkCore;
using MiPresupuesto.Api.Data;
using MiPresupuesto.Api.DTOs;
using MiPresupuesto.Api.Models;

namespace MiPresupuesto.Api.Services;

public class AsistenteEconomicoService : IAsistenteEconomicoService
{
    private readonly ApplicationDbContext _db;

    public AsistenteEconomicoService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DiagnosticoFinancieroDto> ObtenerDiagnosticoAsync(Guid usuarioId)
    {
        var hace90Dias = DateTime.UtcNow.AddDays(-90);

        var transacciones = await _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted && t.Fecha >= hace90Dias)
            .ToListAsync();

        var totalIngresosHistorico = transacciones.Where(t => t.Tipo == "Ingreso").Sum(t => t.Monto);
        var totalGastosFijosHistorico = transacciones.Where(t => t.Tipo == "Gasto" && t.EsGastoFijo).Sum(t => t.Monto);
        var totalGastosVariablesHistorico = transacciones.Where(t => t.Tipo == "Gasto" && !t.EsGastoFijo).Sum(t => t.Monto);

        var mesesFactor = transacciones.Count > 0
            ? Math.Max(1.0m, (decimal)(DateTime.UtcNow - transacciones.Min(t => t.Fecha)).TotalDays / 30.0m)
            : 1.0m;

        var ingresoMensual = Math.Round(totalIngresosHistorico / mesesFactor, 2);
        var gastosFijosMensual = Math.Round(totalGastosFijosHistorico / mesesFactor, 2);
        var gastosVariablesMensual = Math.Round(totalGastosVariablesHistorico / mesesFactor, 2);

        if (ingresoMensual <= 0)
        {
            var presupuestoActual = await _db.PresupuestosMensuales
                .AsNoTracking()
                .Where(p => p.UsuarioId == usuarioId)
                .OrderByDescending(p => p.Anio)
                .ThenByDescending(p => p.Mes)
                .FirstOrDefaultAsync();

            if (presupuestoActual != null && presupuestoActual.IngresoEstimado > 0)
            {
                ingresoMensual = presupuestoActual.IngresoEstimado;
            }
        }

        var deudasActivas = await _db.Deudas
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId && !d.IsDeleted && d.Estado == "Activa" && d.SaldoPendiente > 0)
            .ToListAsync();

        var deudaTotal = deudasActivas.Sum(d => d.SaldoPendiente);
        var sumaPagosMinimos = deudasActivas.Sum(d => d.PagoMinimoMensual);
        var totalGastos = gastosFijosMensual + gastosVariablesMensual;

        var flujoLibre = Math.Round(ingresoMensual - totalGastos - sumaPagosMinimos, 2);
        var dtiPorcentaje = ingresoMensual > 0
            ? Math.Round((sumaPagosMinimos / ingresoMensual) * 100m, 2)
            : (sumaPagosMinimos > 0 ? 100m : 0m);

        string estadoDti;
        string mensaje;

        if (dtiPorcentaje < 30m)
        {
            estadoDti = "Saludable";
            mensaje = "Tu nivel de endeudamiento es saludable. Tienes margen para ahorrar o acelerar el pago de tus pasivos.";
        }
        else if (dtiPorcentaje <= 40m)
        {
            estadoDti = "Alerta";
            mensaje = "Tus deudas consumen entre el 30% y el 40% de tus ingresos. Se recomienda no adquirir nuevos créditos y recortar gastos variables.";
        }
        else
        {
            estadoDti = "Critico";
            mensaje = "¡Alerta de sobreendeudamiento! Más del 40% de tus ingresos se destina a pagar deudas. Es prioritario implementar un plan de pago urgente.";
        }

        return new DiagnosticoFinancieroDto
        {
            IngresoMensualPromedio = ingresoMensual,
            GastosFijos = gastosFijosMensual,
            GastosVariables = gastosVariablesMensual,
            TotalDeudaPendiente = deudaTotal,
            SumaPagosMinimosMensuales = sumaPagosMinimos,
            DtiPorcentaje = dtiPorcentaje,
            EstadoDti = estadoDti,
            FlujoCajaLibre = flujoLibre,
            MensajeDiagnostico = mensaje
        };
    }

    public async Task<SimularRutasResponseDto> SimularRutasLiquidacionAsync(Guid usuarioId, decimal aporteExtraMensual)
    {
        var deudasActivas = await _db.Deudas
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId && !d.IsDeleted && d.Estado == "Activa" && d.SaldoPendiente > 0)
            .ToListAsync();

        if (aporteExtraMensual < 0) aporteExtraMensual = 0;

        if (deudasActivas.Count == 0)
        {
            return new SimularRutasResponseDto
            {
                AporteExtraMensual = aporteExtraMensual,
                RecomendacionPrincipal = "¡Felicidades! No tienes deudas activas pendientes por liquidar.",
                EstrategiaAvalancha = new RutaAmortizacionDto
                {
                    NombreEstrategia = "Método Avalancha",
                    Descripcion = "Prioriza liquidar primero las deudas con mayor tasa de interés."
                },
                EstrategiaBolaNieve = new RutaAmortizacionDto
                {
                    NombreEstrategia = "Método Bola de Nieve",
                    Descripcion = "Prioriza liquidar primero las deudas con menor saldo pendiente."
                }
            };
        }

        // Corrida base real (aporteExtra = 0 y sin reinversión de cuotas liberadas)
        var corridaBaseMinimo = SimularAmortizacion(
            deudasActivas,
            aporteExtra: 0,
            tipoEstrategia: "SoloMinimo",
            nombre: "Solo Pago Mínimo",
            descripcion: "Pagar únicamente la cuota mínima sin aportes extra.");

        var avalancha = SimularAmortizacion(
            deudasActivas,
            aporteExtra: aporteExtraMensual,
            tipoEstrategia: "Avalancha",
            nombre: "Método Avalancha",
            descripcion: "Prioriza liquidar primero las deudas con la tasa de interés más alta. Es la opción matemáticamente más económica.");

        var bolaNieve = SimularAmortizacion(
            deudasActivas,
            aporteExtra: aporteExtraMensual,
            tipoEstrategia: "BolaDeNieve",
            nombre: "Método Bola de Nieve",
            descripcion: "Prioriza liquidar primero las deudas con el saldo más bajo. Brinda victorias rápidas y motivación.");

        avalancha.AhorroNetoIntereses = Math.Max(0, Math.Round(corridaBaseMinimo.TotalInteresesPagados - avalancha.TotalInteresesPagados, 2));
        avalancha.AhorroMeses = Math.Max(0, corridaBaseMinimo.MesesParaLiquidar - avalancha.MesesParaLiquidar);

        bolaNieve.AhorroNetoIntereses = Math.Max(0, Math.Round(corridaBaseMinimo.TotalInteresesPagados - bolaNieve.TotalInteresesPagados, 2));
        bolaNieve.AhorroMeses = Math.Max(0, corridaBaseMinimo.MesesParaLiquidar - bolaNieve.MesesParaLiquidar);

        string recomendacionPrincipal;
        if (avalancha.TotalInteresesPagados < bolaNieve.TotalInteresesPagados)
        {
            var ahorroDiferencia = Math.Round(bolaNieve.TotalInteresesPagados - avalancha.TotalInteresesPagados, 2);
            recomendacionPrincipal = $"Te recomendamos el Método Avalancha: ahorrarías ${ahorroDiferencia:N2} adicionales en intereses frente a Bola de Nieve.";
        }
        else
        {
            recomendacionPrincipal = "Te recomendamos el Método Bola de Nieve: eliminarás tus primeras deudas en menos tiempo para mantener tu impulso financiero.";
        }

        return new SimularRutasResponseDto
        {
            AporteExtraMensual = aporteExtraMensual,
            RecomendacionPrincipal = recomendacionPrincipal,
            EstrategiaAvalancha = avalancha,
            EstrategiaBolaNieve = bolaNieve
        };
    }

    public async Task<List<RecomendacionDto>> GenerarRecomendacionesAsync(Guid usuarioId)
    {
        var recomendaciones = new List<RecomendacionDto>();
        var ahoraUtc = DateTime.UtcNow;
        var hace30Dias = ahoraUtc.AddDays(-30);

        var transacciones = await _db.Transacciones
            .AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && !t.IsDeleted && t.Fecha >= hace30Dias)
            .ToListAsync();

        var categoriasDict = await _db.Categorias
            .AsNoTracking()
            .Where(c => c.UsuarioId == null || c.UsuarioId == usuarioId)
            .ToDictionaryAsync(c => c.Id, c => c.Nombre);

        var deudas = await _db.Deudas
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId && !d.IsDeleted && d.Estado == "Activa" && d.SaldoPendiente > 0)
            .ToListAsync();

        var pagosRecurrentes = await _db.PagosRecurrentes
            .AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId && !p.IsDeleted && p.Activo)
            .ToListAsync();

        // 1. FugaHormiga: compras pequeñas frecuentes no fijas en los últimos 30 días
        var gastosHormiga = transacciones
            .Where(t => t.Tipo == "Gasto" && !t.EsGastoFijo && t.Monto > 0 && t.Monto <= 20000m)
            .ToList();

        if (gastosHormiga.Count >= 5)
        {
            var totalHormiga = gastosHormiga.Sum(t => t.Monto);
            var ahorroSugerido = Math.Round(totalHormiga * 0.40m, 2);

            var categoriaTopId = gastosHormiga
                .GroupBy(t => t.CategoriaId)
                .OrderByDescending(g => g.Sum(x => x.Monto))
                .Select(g => g.Key)
                .FirstOrDefault();

            categoriasDict.TryGetValue(categoriaTopId, out var categoriaNombre);

            recomendaciones.Add(new RecomendacionDto
            {
                Id = "fuga-hormiga-mensual",
                Titulo = "Fuga detectada en gastos hormiga",
                Descripcion = $"Registraste {gastosHormiga.Count} compras menores en los últimos 30 días por un total de ${totalHormiga:N2}.",
                Tipo = "FugaHormiga",
                MontoAhorroEstimado = ahorroSugerido,
                AccionSugerida = $"Reduce un 40% estos gastos menores y transfiere ${ahorroSugerido:N2} mensuales a tu deuda prioritaria.",
                CategoriaRelacionada = categoriaNombre ?? "Café y Restaurantes"
            });
        }

        // 2. Suscripcion: pagos recurrentes activos que pueden optimizarse
        var suscripciones = pagosRecurrentes
            .Where(p => p.CategoriaId == 6)
            .ToList();

        var listaPagosEvaluar = suscripciones.Count > 0 ? suscripciones : (pagosRecurrentes.Count >= 3 ? pagosRecurrentes : new List<PagoRecurrente>());
        if (listaPagosEvaluar.Count > 0 && (deudas.Count > 0 || listaPagosEvaluar.Count >= 3))
        {
            var totalSuscripciones = listaPagosEvaluar.Sum(p => p.Monto);
            var ahorroSuscripcion = Math.Round(totalSuscripciones * 0.30m, 2);
            var pagoMayor = listaPagosEvaluar.OrderByDescending(p => p.Monto).First();

            recomendaciones.Add(new RecomendacionDto
            {
                Id = "optimizacion-suscripciones",
                Titulo = "Revisa tus suscripciones y cargos fijos",
                Descripcion = $"Tienes {listaPagosEvaluar.Count} pagos recurrentes activos que suman ${totalSuscripciones:N2} al mes (ej. {pagoMayor.Concepto}).",
                Tipo = "Suscripcion",
                MontoAhorroEstimado = ahorroSuscripcion,
                AccionSugerida = $"Pausa temporalmente las suscripciones menos usadas para liberar cerca de ${ahorroSuscripcion:N2} al mes.",
                CategoriaRelacionada = "Suscripciones"
            });
        }

        // 3. VencimientoProximo: deudas cuya fecha límite cae en los próximos 5 días
        var hoy = DateTime.UtcNow.Date;
        foreach (var d in deudas.Where(d => d.DiaLimitePago.HasValue))
        {
            var proximoVencimiento = CalcularProximoVencimiento(hoy, d.DiaLimitePago!.Value);
            var diasRestantes = (proximoVencimiento - hoy).Days;
            if (diasRestantes >= 0 && diasRestantes <= 5)
            {
                recomendaciones.Add(new RecomendacionDto
                {
                    Id = $"vencimiento-{d.Id:N}",
                    Titulo = $"Vencimiento próximo: {d.Nombre}",
                    Descripcion = diasRestantes == 0
                        ? $"Hoy vence la cuota de {d.Nombre} (mínimo ${d.PagoMinimoMensual:N2})."
                        : $"En {diasRestantes} día(s) vence el pago de {d.Nombre} (día {d.DiaLimitePago}).",
                    Tipo = "VencimientoProximo",
                    MontoAhorroEstimado = Math.Round(d.PagoMinimoMensual * 0.05m, 2),
                    AccionSugerida = $"Programa el pago de ${d.PagoMinimoMensual:N2} antes del {proximoVencimiento:dd/MM} para evitar intereses de mora.",
                    CategoriaRelacionada = "Préstamos y Tarjetas"
                });
            }
        }

        // 4. OptimizacionTasa: deudas con tasa anual elevada (>= 25%)
        var deudaCara = deudas
            .Where(d => d.TasaInteresAnual >= 25m)
            .OrderByDescending(d => d.TasaInteresAnual)
            .FirstOrDefault();

        if (deudaCara != null)
        {
            var ahorroMensualRefinanciando = Math.Round(deudaCara.SaldoPendiente * ((deudaCara.TasaInteresAnual - 18m) / 100m / 12m), 2);
            recomendaciones.Add(new RecomendacionDto
            {
                Id = $"optimizacion-tasa-{deudaCara.Id:N}",
                Titulo = $"Tasa elevada en {deudaCara.Nombre} ({deudaCara.TasaInteresAnual}%)",
                Descripcion = $"Esta deuda genera un costo financiero alto frente a alternativas de consolidación o compra de cartera.",
                Tipo = "OptimizacionTasa",
                MontoAhorroEstimado = Math.Max(0, ahorroMensualRefinanciando),
                AccionSugerida = "Evalúa una compra de cartera a menor tasa o priorízala usando el Método Avalancha.",
                CategoriaRelacionada = "Préstamos y Tarjetas"
            });
        }

        return recomendaciones;
    }

    private static DateTime CalcularProximoVencimiento(DateTime hoy, int diaLimite)
    {
        var dia = Math.Clamp(diaLimite, 1, 31);
        var diasEnMesActual = DateTime.DaysInMonth(hoy.Year, hoy.Month);
        var fechaMesActual = new DateTime(hoy.Year, hoy.Month, Math.Min(dia, diasEnMesActual));

        if (fechaMesActual >= hoy)
        {
            return fechaMesActual;
        }

        var siguienteMes = hoy.AddMonths(1);
        var diasEnSiguienteMes = DateTime.DaysInMonth(siguienteMes.Year, siguienteMes.Month);
        return new DateTime(siguienteMes.Year, siguienteMes.Month, Math.Min(dia, diasEnSiguienteMes));
    }

    private class EstadoSimulacionDeuda
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal Saldo { get; set; }
        public decimal TasaMensual { get; set; }
        public decimal TasaAnual { get; set; }
        public decimal PagoMinimo { get; set; }
        public decimal TotalInteresesPagados { get; set; }
    }

    private static RutaAmortizacionDto SimularAmortizacion(
        List<Deuda> deudasOriginales,
        decimal aporteExtra,
        string tipoEstrategia,
        string nombre,
        string descripcion)
    {
        var deudas = deudasOriginales.Select(d => new EstadoSimulacionDeuda
        {
            Id = d.Id,
            Nombre = d.Nombre,
            Saldo = d.SaldoPendiente,
            TasaAnual = d.TasaInteresAnual,
            TasaMensual = (d.TasaInteresAnual / 100m) / 12m,
            PagoMinimo = d.PagoMinimoMensual,
            TotalInteresesPagados = 0
        }).ToList();

        var cronograma = new List<PasoCronogramaDto>();
        int mes = 0;
        const int maxMeses = 360;

        while (deudas.Any(d => d.Saldo > 0) && mes < maxMeses)
        {
            mes++;
            decimal interesMesTotal = 0;
            decimal pagadoMesTotal = 0;
            var liquidadasEsteMes = new List<string>();

            // 1. Acumular interés mensual sobre el saldo pendiente
            foreach (var d in deudas.Where(d => d.Saldo > 0))
            {
                var interesMes = Math.Round(d.Saldo * d.TasaMensual, 2);
                d.Saldo += interesMes;
                d.TotalInteresesPagados += interesMes;
                interesMesTotal += interesMes;
            }

            // Determinar deuda en foco al inicio del mes (para Avalancha o Bola de Nieve)
            var deudaEnFoco = SeleccionarDeudaFoco(deudas, tipoEstrategia)?.Nombre;

            // 2. Pagar mínimos obligatorios y acumular cuotas liberadas
            decimal cuotasLiberadas = 0;
            foreach (var d in deudas)
            {
                if (d.Saldo > 0)
                {
                    var pago = Math.Min(d.PagoMinimo, d.Saldo);
                    d.Saldo -= pago;
                    pagadoMesTotal += pago;

                    if (d.Saldo == 0)
                    {
                        liquidadasEsteMes.Add(d.Nombre);
                        if (tipoEstrategia != "SoloMinimo")
                        {
                            cuotasLiberadas += (d.PagoMinimo - pago);
                        }
                    }
                }
                else if (tipoEstrategia != "SoloMinimo")
                {
                    cuotasLiberadas += d.PagoMinimo;
                }
            }

            // 3. Aplicar aporte extra + cuotas liberadas a la deuda objetivo
            var dineroDisponibleExtra = tipoEstrategia == "SoloMinimo" ? 0 : (aporteExtra + cuotasLiberadas);

            while (dineroDisponibleExtra > 0 && deudas.Any(d => d.Saldo > 0))
            {
                var target = SeleccionarDeudaFoco(deudas, tipoEstrategia);
                if (target == null) break;

                var abono = Math.Min(dineroDisponibleExtra, target.Saldo);
                target.Saldo -= abono;
                pagadoMesTotal += abono;
                dineroDisponibleExtra -= abono;

                if (target.Saldo == 0 && !liquidadasEsteMes.Contains(target.Nombre))
                {
                    liquidadasEsteMes.Add(target.Nombre);
                }
            }

            var saldoRestanteTotal = Math.Round(deudas.Sum(d => d.Saldo), 2);

            cronograma.Add(new PasoCronogramaDto
            {
                Mes = mes,
                TotalPagado = Math.Round(pagadoMesTotal, 2),
                TotalInteres = Math.Round(interesMesTotal, 2),
                SaldoRestanteTotal = saldoRestanteTotal,
                DeudaEnFoco = deudaEnFoco,
                DeudaLiquidadaEsteMes = liquidadasEsteMes.Count > 0 ? string.Join(", ", liquidadasEsteMes) : null
            });
        }

        return new RutaAmortizacionDto
        {
            NombreEstrategia = nombre,
            Descripcion = descripcion,
            MesesParaLiquidar = mes,
            TotalInteresesPagados = Math.Round(deudas.Sum(d => d.TotalInteresesPagados), 2),
            Cronograma = cronograma
        };
    }

    private static EstadoSimulacionDeuda? SeleccionarDeudaFoco(List<EstadoSimulacionDeuda> deudas, string tipoEstrategia)
    {
        if (tipoEstrategia == "Avalancha")
        {
            return deudas.Where(d => d.Saldo > 0)
                .OrderByDescending(d => d.TasaAnual)
                .ThenBy(d => d.Saldo)
                .FirstOrDefault();
        }

        if (tipoEstrategia == "BolaDeNieve")
        {
            return deudas.Where(d => d.Saldo > 0)
                .OrderBy(d => d.Saldo)
                .ThenByDescending(d => d.TasaAnual)
                .FirstOrDefault();
        }

        return null;
    }
}
