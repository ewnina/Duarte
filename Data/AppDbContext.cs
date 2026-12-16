using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();
    public DbSet<Cuota> Cuotas => Set<Cuota>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Configuracion> Configuraciones => Set<Configuracion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Prestamo>(e =>
        {
            e.Property(p => p.Monto).HasPrecision(18, 2);
            e.Property(p => p.Interes).HasPrecision(5, 2);
            e.Property(p => p.Cuota).HasPrecision(18, 2);
            e.Property(p => p.Frecuencia).HasMaxLength(20);
            e.HasOne(p => p.Cliente).WithMany().HasForeignKey(p => p.ClienteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Cuota>(e =>
        {
            e.Property(c => c.Monto).HasPrecision(18, 2);
            e.Property(c => c.Pagado).HasPrecision(18, 2);
            e.HasIndex(c => new { c.PrestamoId, c.Numero }).IsUnique();
            e.HasOne(c => c.Prestamo).WithMany(p => p.Cuotas).HasForeignKey(c => c.PrestamoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Pago>(e =>
        {
            e.Property(p => p.Monto).HasPrecision(18, 2);
            e.Property(p => p.MontoInteres).HasPrecision(18, 2);
            e.Property(p => p.MontoCapital).HasPrecision(18, 2);
            e.Property(p => p.SaldoCapitalDespues).HasPrecision(18, 2);
            e.Property(p => p.InteresPendienteDespues).HasPrecision(18, 2);
            e.HasOne(p => p.Prestamo).WithMany(p => p.Pagos).HasForeignKey(p => p.PrestamoId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
