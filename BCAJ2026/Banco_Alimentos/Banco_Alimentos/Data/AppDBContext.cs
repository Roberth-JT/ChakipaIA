using Banco_Alimentos.Models;
using Microsoft.EntityFrameworkCore;

namespace Banco_Alimentos.Data
{
    public class AppDBContext : DbContext
    {
        public AppDBContext(DbContextOptions<AppDBContext> options) : base(options) { }
        public DbSet<Cuenta> Cuentas { get; set; }
        public DbSet<Alimento> Alimentos { get; set; }
        public DbSet<SalidaAlimento> SalidasAlimentos { get; set; }
        public DbSet<DetalleSalida> DetalleSalidas { get; set; }
        public DbSet<Categorias> CategoriasAli { get; set; }
        public DbSet<Empadronados> Empadronados { get; set; }
        public DbSet<Entregas> Entregas { get; set; }
        public DbSet<LogAuditoria> LogsAuditoria { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<DetalleSalida>()
                .Property(d => d.Peso)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Alimento>()
                .Property(a => a.Peso)
                .HasPrecision(10, 2);
            modelBuilder.Entity<Cuenta>(tb =>
            {
                tb.HasKey(c => c.Id_Cuenta);
                tb.Property(c => c.DNI_Cuenta).HasMaxLength(8);
                tb.Property(c => c.NombreUsu).HasMaxLength(150).IsRequired();
                tb.Property(c => c.PassUsu).HasMaxLength(100).IsRequired();
            });
            modelBuilder.Entity<Categorias>(tb =>
            {
                tb.HasKey(c => c.ID_Categoria);
                tb.Property(c => c.Nombre_Categoria).HasMaxLength(50).IsRequired();
            });
            modelBuilder.Entity<Alimento>(tb =>
            {
                tb.HasKey(a => a.Id_Alimento);
                tb.Property(a => a.NombreAlimento).HasMaxLength(50).IsRequired();
                tb.Property(a => a.Unidad).HasDefaultValue(0);
                tb.Property(a => a.Calorias).HasPrecision(10, 2).HasDefaultValue(0m);
                tb.Property(a => a.EsInventario).HasDefaultValue(false);
                tb.HasOne(a => a.CategoriasAli)
                    .WithMany(c => c.Alimentos)
                    .HasForeignKey(a => a.ID_Categoria)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SalidaAlimento>(tb =>
            {
                tb.HasKey(s => s.Id_Salida);
                tb.HasOne(s => s.Cuenta)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<DetalleSalida>(tb =>
            {
                tb.HasKey(d => d.Id_DetalleSalida);
                tb.HasOne(d => d.SalidaAlimento)
                    .WithMany(s => s.DetalleSalidas)
                    .HasForeignKey(d => d.Id_Salida)
                    .OnDelete(DeleteBehavior.Restrict);
                tb.HasOne(d => d.Alimento)
                    .WithMany(a => a.DetalleSalidas)
                    .HasForeignKey(d => d.Id_Alimento)
                    .OnDelete(DeleteBehavior.Restrict);
                tb.HasOne(d => d.Entrega)
                    .WithMany(e => e.DetalleSalidas)
                    .HasForeignKey(d => d.Id_Entre)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Empadronados>(tb =>
            {
                tb.HasKey(e => e.Id_Empadronado);

                tb.Property(e => e.nombre_Empadro).HasMaxLength(100).IsRequired();
                tb.Property(e => e.apellido_Empadro).HasMaxLength(100).IsRequired();
                tb.Property(e => e.DNI_Empadro).HasMaxLength(8).IsRequired();
            });
            modelBuilder.Entity<Entregas>(tb =>
            {
                tb.HasKey(e => e.Id_Entre);

                tb.Property(e => e.fecha_Entre).IsRequired();
                tb.HasOne(e => e.Empadronados)
                    .WithMany()
                    .HasForeignKey(e => e.Id_Empadronados)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<LogAuditoria>(tb =>
            {
                tb.HasKey(l => l.Id_LogAuditoria);
                tb.Property(l => l.FechaHora).IsRequired();
                tb.Property(l => l.DniUsuario).HasMaxLength(8);
                tb.Property(l => l.NombreUsuario).HasMaxLength(150);
                tb.Property(l => l.Modulo).HasMaxLength(80).IsRequired();
                tb.Property(l => l.Accion).HasMaxLength(50).IsRequired();
                tb.Property(l => l.Descripcion).HasMaxLength(500).IsRequired();
                tb.Property(l => l.Entidad).HasMaxLength(80);
                tb.Property(l => l.DireccionIp).HasMaxLength(60);
                tb.Property(l => l.Navegador).HasMaxLength(300);
                tb.HasOne(l => l.Cuenta)
                    .WithMany()
                    .HasForeignKey(l => l.Id_Cuenta)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
