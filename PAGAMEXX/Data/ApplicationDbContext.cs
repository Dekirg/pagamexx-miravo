using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Models;

namespace PAGAMEXX.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Empresa> Empresas { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Gasto> Gastos { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<Colaborador> Colaboradores { get; set; }
        public DbSet<ReciboHonorario> RecibosHonorarios { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Venta>()
                .HasIndex(v => new { v.IdEmpresa, v.FechaEmision })
                .HasDatabaseName("IX_Venta_IdEmpresa_FechaEmision");

            modelBuilder.Entity<Gasto>()
                .HasIndex(g => new { g.IdEmpresa, g.FechaPago })
                .HasDatabaseName("IX_Gasto_IdEmpresa_FechaPago");

            modelBuilder.Entity<Colaborador>()
                .HasIndex(c => new { c.IdEmpresa, c.EstadoActivo })
                .HasDatabaseName("IX_Colaboradores_IdEmpresa_EstadoActivo");

            modelBuilder.Entity<ReciboHonorario>()
                .HasIndex(r => new { r.IdEmpresa, r.FechaEmision })
                .HasDatabaseName("IX_RecibosHonorarios_IdEmpresa_FechaEmision");
        }
    }
}