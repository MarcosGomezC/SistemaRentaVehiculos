using BlazorCTH.Server.Modelo;
using Microsoft.EntityFrameworkCore;
using server.Modelo;

namespace server.DAL
{
    public class Contexto : DbContext
    {
        public Contexto(DbContextOptions<Contexto> options) : base(options) { }

        public DbSet<Libro> Libros { get; set; }
        public DbSet<Autor> Autors { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Favorito> Favoritos { get; set; }

        

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuraciones adicionales
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.NombreUsuario)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Favorito>().HasOne(f => f.Usuario)
                .WithMany().HasForeignKey(f => f.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Favorito>().HasOne(f => f.Libro)
                .WithMany()
                .HasForeignKey(f => f.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Favorito>()
                .HasIndex( f=> new { f.IdUsuario, f.IdLibro })
                .IsUnique();
        }
    }
}