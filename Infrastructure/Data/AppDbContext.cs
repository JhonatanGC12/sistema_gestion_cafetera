using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Finca> Fincas { get; set; }
        public DbSet<CultivoLote> Cultivos { get; set; }
        public DbSet<Insumo> Insumos { get; set; }
        public DbSet<EventoCalendario> EventosCalendario { get; set; }
        public DbSet<Notificacion> Notificaciones { get; set; }
        public DbSet<RegistroHistorial> RegistrosHistorial { get; set; }
        public DbSet<ReglaFertilizacion> ReglasFertilizacion { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // PK
            modelBuilder.Entity<Usuario>().HasKey(u => u.IdUsuario);
            modelBuilder.Entity<Finca>().HasKey(f => f.IdFinca);
            modelBuilder.Entity<CultivoLote>().HasKey(c => c.IdCultivo);
            modelBuilder.Entity<Insumo>().HasKey(i => i.IdInsumo);
            modelBuilder.Entity<EventoCalendario>().HasKey(e => e.IdEvento);
            modelBuilder.Entity<Notificacion>().HasKey(n => n.IdNotificacion);
            modelBuilder.Entity<RegistroHistorial>().HasKey(r => r.IdHistorial);
            modelBuilder.Entity<ReglaFertilizacion>().HasKey(r => r.IdRegla);

            // FK
            modelBuilder.Entity<Finca>()
                .HasOne(f => f.Usuario)
                .WithMany(u => u.Fincas)
                .HasForeignKey(f => f.IdUsuario);

            modelBuilder.Entity<CultivoLote>()
                .HasOne(c => c.Finca)
                .WithMany(f => f.Cultivos)
                .HasForeignKey(c => c.IdFinca);

            modelBuilder.Entity<EventoCalendario>()
                .HasOne(e => e.Cultivo)
                .WithMany(c => c.EventosCalendario)
                .HasForeignKey(e => e.IdCultivo);

            modelBuilder.Entity<EventoCalendario>()
                .HasOne(e => e.Insumo)
                .WithMany(i => i.EventosCalendario)
                .HasForeignKey(e => e.IdInsumo);

            // El webhook de Meta busca la notificación por el id del mensaje.
            modelBuilder.Entity<Notificacion>()
                .HasIndex(n => n.IdMensajeProveedor);

            modelBuilder.Entity<Notificacion>()
                .HasOne(n => n.Evento)
                .WithMany(e => e.Notificaciones)
                .HasForeignKey(n => n.IdEvento);

            // Borrar un insumo con reglas no se permite: dejaría el calendario sin saber qué aplicar.
            modelBuilder.Entity<ReglaFertilizacion>()
                .HasOne(r => r.Insumo)
                .WithMany()
                .HasForeignKey(r => r.IdInsumo)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ReglaFertilizacion>()
                .HasIndex(r => r.TipoCultivo);

            modelBuilder.Entity<RegistroHistorial>()
                .HasOne(r => r.Cultivo)
                .WithMany(c => c.RegistrosHistorial)
                .HasForeignKey(r => r.IdCultivo);
        }
    }
}