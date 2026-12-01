using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MiPresupuesto.Api.Models;

namespace MiPresupuesto.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; } = null!;
    public DbSet<Transaccion> Transacciones { get; set; } = null!;
    public DbSet<Categoria> Categorias { get; set; } = null!;
    public DbSet<PresupuestoMensual> PresupuestosMensuales { get; set; } = null!;
    public DbSet<PagoRecurrente> PagosRecurrentes { get; set; } = null!;
    public DbSet<Deuda> Deudas { get; set; } = null!;
    public DbSet<CuentaFinanciera> CuentasFinancieras { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<NullableUtcDateTimeConverter>();
    }

    private class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        {
        }
    }

    private class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter() : base(
            v => !v.HasValue ? v : (v.Value.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)),
            v => !v.HasValue ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
        {
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Índices
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Transaccion>()
            .HasIndex(t => new { t.UsuarioId, t.IsDeleted, t.Fecha });

        modelBuilder.Entity<Transaccion>()
            .Property(t => t.Cuenta)
            .HasMaxLength(120)
            .HasDefaultValue(string.Empty);

        modelBuilder.Entity<Transaccion>()
            .HasOne<Deuda>()
            .WithMany()
            .HasForeignKey(t => t.DeudaId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<PresupuestoMensual>()
            .HasIndex(p => new { p.UsuarioId, p.Mes, p.Anio })
            .IsUnique();

        modelBuilder.Entity<PagoRecurrente>()
            .HasIndex(p => new { p.UsuarioId, p.Activo, p.IsDeleted });

        modelBuilder.Entity<Deuda>()
            .HasIndex(d => new { d.UsuarioId, d.IsDeleted, d.Estado });

        modelBuilder.Entity<CuentaFinanciera>()
            .HasIndex(c => new { c.UsuarioId, c.IsDeleted });

        // Configuración de precisión para valores monetarios
        modelBuilder.Entity<Transaccion>()
            .Property(t => t.Monto)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PresupuestoMensual>()
            .Property(p => p.IngresoEstimado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PresupuestoMensual>()
            .Property(p => p.MetaAhorro)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PagoRecurrente>()
            .Property(p => p.Monto)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deuda>()
            .Property(d => d.MontoOriginal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deuda>()
            .Property(d => d.SaldoPendiente)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deuda>()
            .Property(d => d.PagoMinimoMensual)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deuda>()
            .Property(d => d.TasaInteresAnual)
            .HasPrecision(5, 2);

        modelBuilder.Entity<CuentaFinanciera>()
            .Property(c => c.SaldoInicial)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CuentaFinanciera>()
            .Property(c => c.Nombre)
            .HasMaxLength(120);

        modelBuilder.Entity<CuentaFinanciera>()
            .Property(c => c.Tipo)
            .HasMaxLength(50);

        modelBuilder.Entity<CuentaFinanciera>()
            .Property(c => c.Icono)
            .HasMaxLength(20);

        // Categorías por defecto del sistema
        modelBuilder.Entity<Categoria>().HasData(
            new Categoria { Id = 1, UsuarioId = null, Nombre = "Vivienda y Servicios", Icono = "🏠", ColorHex = "#3498DB", Tipo = "Gasto" },
            new Categoria { Id = 2, UsuarioId = null, Nombre = "Alimentación y Súper", Icono = "🛒", ColorHex = "#E67E22", Tipo = "Gasto" },
            new Categoria { Id = 3, UsuarioId = null, Nombre = "Transporte", Icono = "🚌", ColorHex = "#9B59B6", Tipo = "Gasto" },
            new Categoria { Id = 4, UsuarioId = null, Nombre = "Salud y Medicinas", Icono = "🩺", ColorHex = "#E74C3C", Tipo = "Gasto" },
            new Categoria { Id = 5, UsuarioId = null, Nombre = "Préstamos y Tarjetas", Icono = "💳", ColorHex = "#C0392B", Tipo = "Gasto" },
            new Categoria { Id = 6, UsuarioId = null, Nombre = "Suscripciones", Icono = "📱", ColorHex = "#1ABC9C", Tipo = "Gasto" },
            new Categoria { Id = 7, UsuarioId = null, Nombre = "Ocio y Salidas", Icono = "🎬", ColorHex = "#F39C12", Tipo = "Gasto" },
            new Categoria { Id = 8, UsuarioId = null, Nombre = "Café y Restaurantes", Icono = "☕", ColorHex = "#D35400", Tipo = "Gasto" },
            new Categoria { Id = 9, UsuarioId = null, Nombre = "Imprevistos", Icono = "⚠️", ColorHex = "#7F8C8D", Tipo = "Gasto" },
            new Categoria { Id = 10, UsuarioId = null, Nombre = "Salario / Sueldo", Icono = "💼", ColorHex = "#2ECC71", Tipo = "Ingreso" },
            new Categoria { Id = 11, UsuarioId = null, Nombre = "Bono / Prima", Icono = "🎁", ColorHex = "#27AE60", Tipo = "Ingreso" },
            new Categoria { Id = 12, UsuarioId = null, Nombre = "Horas Extras / Extra", Icono = "⚡", ColorHex = "#16A085", Tipo = "Ingreso" }
        );
    }
}
