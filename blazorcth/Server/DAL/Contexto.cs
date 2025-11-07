using BlazorCTH.Server.Modelo;
using Microsoft.EntityFrameworkCore;

namespace server.DAL
{
    public class Contexto : DbContext
    {
        public Contexto(DbContextOptions<Contexto> options) : base(options) { }

        // Tablas existentes
        public DbSet<Libro> Libros { get; set; }
        public DbSet<Autor> Autors { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Favorito> Favoritos { get; set; }

        // Nuevas tablas del sistema de biblioteca
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Genero> Generos { get; set; }
        public DbSet<Etiqueta> Etiquetas { get; set; }
        public DbSet<LibroCategoria> LibroCategorias { get; set; }
        public DbSet<LibroGenero> LibroGeneros { get; set; }
        public DbSet<LibroEtiqueta> LibroEtiquetas { get; set; }
        public DbSet<Prestamo> Prestamos { get; set; }
        public DbSet<Reserva> Reservas { get; set; }
        public DbSet<InventarioLibro> InventarioLibros { get; set; }
        public DbSet<ConfiguracionBiblioteca> ConfiguracionBiblioteca { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Ignorar los DTOs para que EF no los incluya en el modelo
            modelBuilder.Ignore<BlazorCTH.Shared.DTOS.Categoria_DTO>();
            modelBuilder.Ignore<BlazorCTH.Shared.DTOS.Etiqueta_DTO>();
            modelBuilder.Ignore<BlazorCTH.Shared.DTOS.Genero_DTO>();
            modelBuilder.Ignore<BlazorCTH.Shared.DTOS.InventarioLibro_DTO>();
            modelBuilder.Ignore<BlazorCTH.Shared.DTOS.Libro_DTO>();

            modelBuilder.Entity<Libro>()
                .HasKey(l => l.Id);
            modelBuilder.Entity<Libro>()
                .HasOne(l => l.Autor)
                .WithMany()
                .HasForeignKey(l => l.IdAutor);
            // Configuraciones existentes
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.NombreUsuario)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Favorito>()
                .HasOne(f => f.Usuario)
                .WithMany()
                .HasForeignKey(f => f.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Favorito>()
                .HasOne(f => f.Libro)
                .WithMany()
                .HasForeignKey(f => f.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Favorito>()
                .HasIndex(f => new { f.IdUsuario, f.IdLibro })
                .IsUnique();

            // ===== NUEVAS CONFIGURACIONES =====

            // Relación Libro-Categoria (muchos a muchos)
            modelBuilder.Entity<LibroCategoria>()
                .HasKey(lc => new { lc.IdLibro, lc.IdCategoria });

            modelBuilder.Entity<LibroCategoria>()
                .HasOne(lc => lc.Libro)
                .WithMany()
                .HasForeignKey(lc => lc.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LibroCategoria>()
                .HasOne(lc => lc.Categoria)
                .WithMany()
                .HasForeignKey(lc => lc.IdCategoria)
                .OnDelete(DeleteBehavior.Cascade);

            // Relación Libro-Genero (muchos a muchos)
            modelBuilder.Entity<LibroGenero>()
                .HasKey(lg => new { lg.IdLibro, lg.IdGenero });

            modelBuilder.Entity<LibroGenero>()
                .HasOne(lg => lg.Libro)
                .WithMany()
                .HasForeignKey(lg => lg.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LibroGenero>()
                .HasOne(lg => lg.Genero)
                .WithMany()
                .HasForeignKey(lg => lg.IdGenero)
                .OnDelete(DeleteBehavior.Cascade);

            // Relación Libro-Etiqueta (muchos a muchos)
            modelBuilder.Entity<LibroEtiqueta>()
                .HasKey(le => new { le.IdLibro, le.IdEtiqueta });

            modelBuilder.Entity<LibroEtiqueta>()
                .HasOne(le => le.Libro)
                .WithMany()
                .HasForeignKey(le => le.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LibroEtiqueta>()
                .HasOne(le => le.Etiqueta)
                .WithMany()
                .HasForeignKey(le => le.IdEtiqueta)
                .OnDelete(DeleteBehavior.Cascade);

            // Préstamos
            modelBuilder.Entity<Prestamo>()
                .HasOne(p => p.Usuario)
                .WithMany()
                .HasForeignKey(p => p.IdUsuario)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Prestamo>()
                .HasOne(p => p.Libro)
                .WithMany()
                .HasForeignKey(p => p.IdLibro)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Prestamo>()
                .Property(p => p.MontoMulta)
                .HasPrecision(18, 2);

            // Reservas
            modelBuilder.Entity<Reserva>()
                .HasOne(r => r.Usuario)
                .WithMany()
                .HasForeignKey(r => r.IdUsuario)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reserva>()
                .HasOne(r => r.Libro)
                .WithMany()
                .HasForeignKey(r => r.IdLibro)
                .OnDelete(DeleteBehavior.Restrict);

            // Inventario (relación 1:1 con Libro)
            modelBuilder.Entity<InventarioLibro>()
                .HasOne(i => i.Libro)
                .WithOne()
                .HasForeignKey<InventarioLibro>(i => i.IdLibro)
                .OnDelete(DeleteBehavior.Cascade);

            // Configuración de biblioteca
            modelBuilder.Entity<ConfiguracionBiblioteca>()
                .Property(c => c.MultaPorDia)
                .HasPrecision(18, 2);

            // Datos semilla (seed data)
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Configuración por defecto
            modelBuilder.Entity<ConfiguracionBiblioteca>().HasData(
                new ConfiguracionBiblioteca
                {
                    Id = 1,
                    DiasPrestamo = 14,
                    MaxLibrosPorUsuario = 3,
                    MultaPorDia = 2.00m,
                    DiasValidezReserva = 3,
                    MaxRenovaciones = 2,
                    PermitirReservas = true
                }
            );

            // Géneros literarios comunes
            modelBuilder.Entity<Genero>().HasData(
                new Genero { Id = 1, Nombre = "Ficción", Icono = "auto_stories" },
                new Genero { Id = 2, Nombre = "No Ficción", Icono = "menu_book" },
                new Genero { Id = 3, Nombre = "Ciencia Ficción", Icono = "rocket_launch" },
                new Genero { Id = 4, Nombre = "Fantasía", Icono = "castle" },
                new Genero { Id = 5, Nombre = "Romance", Icono = "favorite" },
                new Genero { Id = 6, Nombre = "Misterio", Icono = "search" },
                new Genero { Id = 7, Nombre = "Terror", Icono = "nightlight" },
                new Genero { Id = 8, Nombre = "Biografía", Icono = "person" },
                new Genero { Id = 9, Nombre = "Historia", Icono = "history_edu" },
                new Genero { Id = 10, Nombre = "Autoayuda", Icono = "psychology" }
            );

            // Categorías
            modelBuilder.Entity<Categoria>().HasData(
                new Categoria { Id = 1, Nombre = "Adultos", Descripcion = "Libros para público adulto", Color = "#1976D2" },
                new Categoria { Id = 2, Nombre = "Juvenil", Descripcion = "Libros para jóvenes", Color = "#FFA726" },
                new Categoria { Id = 3, Nombre = "Infantil", Descripcion = "Libros para niños", Color = "#66BB6A" },
                new Categoria { Id = 4, Nombre = "Académico", Descripcion = "Libros educativos y textos", Color = "#5E35B1" },
                new Categoria { Id = 5, Nombre = "Referencia", Descripcion = "Diccionarios, enciclopedias", Color = "#EF5350" }
            );
        }
    }
}