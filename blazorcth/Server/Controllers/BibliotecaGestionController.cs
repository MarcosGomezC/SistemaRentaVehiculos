using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;


namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BibliotecaGestionController : ControllerBase
    {
        private readonly Contexto _db;

        public BibliotecaGestionController(Contexto db)
        {
            _db = db;
        }

        // =============== CATEGORÍAS ===============

        [HttpGet("Categorias")]
        public async Task<ActionResult<List<Categoria_DTO>>> ObtenerCategorias()
        {
            try
            {
                var categorias = await _db.Categorias
                    .Select(c => new Categoria_DTO
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Descripcion = c.Descripcion,
                        Color = c.Color
                    })
                    .ToListAsync();

                return Ok(categorias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Categoria")]
        public async Task<ActionResult> CrearCategoria(Categoria_DTO dto)
        {
            try
            {
                var categoria = new Categoria
                {
                    Nombre = dto.Nombre,
                    Descripcion = dto.Descripcion,
                    Color = dto.Color ?? "#1976D2"
                };

                _db.Categorias.Add(categoria);
                await _db.SaveChangesAsync();

                return Ok("Categoría creada exitosamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPut("Categoria/{id}")]
        public async Task<ActionResult> ActualizarCategoria(int id, Categoria_DTO dto)
        {
            try
            {
                var categoria = await _db.Categorias.FindAsync(id);
                if (categoria == null) return NotFound();

                categoria.Nombre = dto.Nombre;
                categoria.Descripcion = dto.Descripcion;
                categoria.Color = dto.Color;

                await _db.SaveChangesAsync();
                return Ok("Categoría actualizada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpDelete("Categoria/{id}")]
        public async Task<ActionResult> EliminarCategoria(int id)
        {
            try
            {
                var categoria = await _db.Categorias.FindAsync(id);
                if (categoria == null) return NotFound();

                _db.Categorias.Remove(categoria);
                await _db.SaveChangesAsync();

                return Ok("Categoría eliminada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== GÉNEROS ===============

        [HttpGet("Generos")]
        public async Task<ActionResult<List<Genero_DTO>>> ObtenerGeneros()
        {
            try
            {
                var generos = await _db.Generos
                    .Select(g => new Genero_DTO
                    {
                        Id = g.Id,
                        Nombre = g.Nombre,
                        Icono = g.Icono
                    })
                    .ToListAsync();

                return Ok(generos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Genero")]
        public async Task<ActionResult> CrearGenero(Genero_DTO dto)
        {
            try
            {
                var genero = new Genero
                {
                    Nombre = dto.Nombre,
                    Icono = dto.Icono ?? "book"
                };

                _db.Generos.Add(genero);
                await _db.SaveChangesAsync();

                return Ok("Género creado exitosamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpDelete("Genero/{id}")]
        public async Task<ActionResult> EliminarGenero(int id)
        {
            try
            {
                var genero = await _db.Generos.FindAsync(id);
                if (genero == null) return NotFound();

                _db.Generos.Remove(genero);
                await _db.SaveChangesAsync();

                return Ok("Género eliminado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== ETIQUETAS ===============

        [HttpGet("Etiquetas")]
        public async Task<ActionResult<List<Etiqueta_DTO>>> ObtenerEtiquetas()
        {
            try
            {
                var etiquetas = await _db.Etiquetas
                    .Select(e => new Etiqueta_DTO
                    {
                        Id = e.Id,
                        Nombre = e.Nombre,
                        Color = e.Color
                    })
                    .ToListAsync();

                return Ok(etiquetas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Etiqueta")]
        public async Task<ActionResult> CrearEtiqueta(Etiqueta_DTO dto)
        {
            try
            {
                var etiqueta = new Etiqueta
                {
                    Nombre = dto.Nombre,
                    Color = dto.Color ?? "#9E9E9E"
                };

                _db.Etiquetas.Add(etiqueta);
                await _db.SaveChangesAsync();

                return Ok("Etiqueta creada exitosamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpDelete("Etiqueta/{id}")]
        public async Task<ActionResult> EliminarEtiqueta(int id)
        {
            try
            {
                var etiqueta = await _db.Etiquetas.FindAsync(id);
                if (etiqueta == null) return NotFound();

                _db.Etiquetas.Remove(etiqueta);
                await _db.SaveChangesAsync();

                return Ok("Etiqueta eliminada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== ASIGNAR A LIBROS ===============

        [HttpPost("Libro/{idLibro}/AsignarCategoria/{idCategoria}")]
        public async Task<ActionResult> AsignarCategoria(int idLibro, int idCategoria)
        {
            try
            {
                var existe = await _db.LibroCategorias
                    .AnyAsync(lc => lc.IdLibro == idLibro && lc.IdCategoria == idCategoria);

                if (existe) return BadRequest("Ya está asignada");

                _db.LibroCategorias.Add(new LibroCategoria
                {
                    IdLibro = idLibro,
                    IdCategoria = idCategoria
                });

                await _db.SaveChangesAsync();
                return Ok("Categoría asignada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpDelete("Libro/{idLibro}/RemoverCategoria/{idCategoria}")]
        public async Task<ActionResult> RemoverCategoria(int idLibro, int idCategoria)
        {
            try
            {
                var libroCategoria = await _db.LibroCategorias
                    .FirstOrDefaultAsync(lc => lc.IdLibro == idLibro && lc.IdCategoria == idCategoria);

                if (libroCategoria == null) return NotFound();

                _db.LibroCategorias.Remove(libroCategoria);
                await _db.SaveChangesAsync();

                return Ok("Categoría removida");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Libro/{idLibro}/AsignarGenero/{idGenero}")]
        public async Task<ActionResult> AsignarGenero(int idLibro, int idGenero)
        {
            try
            {
                var existe = await _db.LibroGeneros
                    .AnyAsync(lg => lg.IdLibro == idLibro && lg.IdGenero == idGenero);

                if (existe) return BadRequest("Ya está asignado");

                _db.LibroGeneros.Add(new LibroGenero
                {
                    IdLibro = idLibro,
                    IdGenero = idGenero
                });

                await _db.SaveChangesAsync();
                return Ok("Género asignado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Libro/{idLibro}/AsignarEtiqueta/{idEtiqueta}")]
        public async Task<ActionResult> AsignarEtiqueta(int idLibro, int idEtiqueta)
        {
            try
            {
                var existe = await _db.LibroEtiquetas
                    .AnyAsync(le => le.IdLibro == idLibro && le.IdEtiqueta == idEtiqueta);

                if (existe) return BadRequest("Ya está asignada");

                _db.LibroEtiquetas.Add(new LibroEtiqueta
                {
                    IdLibro = idLibro,
                    IdEtiqueta = idEtiqueta
                });

                await _db.SaveChangesAsync();
                return Ok("Etiqueta asignada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== INVENTARIO ===============

        [HttpGet("Inventario")]
        public async Task<ActionResult<List<InventarioLibro_DTO>>> ObtenerInventario()
        {
            try
            {
                var inventario = await _db.InventarioLibros
                    .Include(i => i.Libro)
                    .Select(i => new InventarioLibro_DTO
                    {
                        Id = i.Id,
                        IdLibro = i.IdLibro,
                        NombreLibro = i.Libro != null ? i.Libro.Nombre : string.Empty,
                        CopiasDisponibles = i.CopiasDisponibles,
                        CopiasTotales = i.CopiasTotales,
                        CopiasEnPrestamo = i.CopiasEnPrestamo,
                        CopiasReservadas = i.CopiasReservadas
                    })
                    .ToListAsync();

                return Ok(inventario);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("Inventario")]
        public async Task<ActionResult> CrearInventario(InventarioLibro_DTO dto)
        {
            try
            {
                var existe = await _db.InventarioLibros
                    .AnyAsync(i => i.IdLibro == dto.IdLibro);

                if (existe) return BadRequest("Ya existe inventario para este libro");

                var inventario = new InventarioLibro
                {
                    IdLibro = dto.IdLibro,
                    CopiasTotales = dto.CopiasTotales,
                    CopiasDisponibles = dto.CopiasTotales,
                    CopiasEnPrestamo = 0,
                    CopiasReservadas = 0
                };

                _db.InventarioLibros.Add(inventario);
                await _db.SaveChangesAsync();

                return Ok("Inventario creado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPut("Inventario/{id}")]
        public async Task<ActionResult> ActualizarInventario(int id, InventarioLibro_DTO dto)
        {
            try
            {
                var inventario = await _db.InventarioLibros.FindAsync(id);
                if (inventario == null) return NotFound();

                // Calcular diferencia
                int diferencia = dto.CopiasTotales - inventario.CopiasTotales;

                inventario.CopiasTotales = dto.CopiasTotales;
                inventario.CopiasDisponibles += diferencia;

                if (inventario.CopiasDisponibles < 0)
                    inventario.CopiasDisponibles = 0;

                await _db.SaveChangesAsync();
                return Ok("Inventario actualizado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== ESTADÍSTICAS ===============

        [HttpGet("Estadisticas")]
        public async Task<ActionResult<EstadisticasBiblioteca_DTO>> ObtenerEstadisticas()
        {
            try
            {
                var stats = new EstadisticasBiblioteca_DTO
                {
                    TotalPrestamos = await _db.Prestamos.CountAsync(),
                    PrestamosActivos = await _db.Prestamos.CountAsync(p => p.Estado == EstadoPrestamo.Activo),
                    PrestamosAtrasados = await _db.Prestamos.CountAsync(p => p.Estado == EstadoPrestamo.Atrasado),
                    TotalReservas = await _db.Reservas.CountAsync(),
                    ReservasActivas = await _db.Reservas.CountAsync(r => r.Estado == EstadoReserva.EnCola || r.Estado == EstadoReserva.Disponible),
                    TotalMultas = await _db.Prestamos.Where(p => p.MontoMulta.HasValue).SumAsync(p => p.MontoMulta.Value),
                    MultasPendientes = await _db.Prestamos.Where(p => p.MontoMulta.HasValue && !p.MultaPagada).SumAsync(p => p.MontoMulta.Value),
                    LibrosDisponibles = await _db.InventarioLibros.SumAsync(i => i.CopiasDisponibles),
                    LibrosEnPrestamo = await _db.InventarioLibros.SumAsync(i => i.CopiasEnPrestamo)
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // =============== CONFIGURACIÓN ===============

        [HttpGet("Configuracion")]
        public async Task<ActionResult<ConfiguracionBiblioteca_DTO>> ObtenerConfiguracion()
        {
            try
            {
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();
                if (config == null) return NotFound();

                return Ok(new ConfiguracionBiblioteca_DTO
                {
                    Id = config.Id,
                    DiasPrestamo = config.DiasPrestamo,
                    MaxLibrosPorUsuario = config.MaxLibrosPorUsuario,
                    MultaPorDia = config.MultaPorDia,
                    DiasValidezReserva = config.DiasValidezReserva,
                    MaxRenovaciones = config.MaxRenovaciones,
                    PermitirReservas = config.PermitirReservas
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPut("Configuracion")]
        public async Task<ActionResult> ActualizarConfiguracion(ConfiguracionBiblioteca_DTO dto)
        {
            try
            {
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();
                if (config == null) return NotFound();

                config.DiasPrestamo = dto.DiasPrestamo;
                config.MaxLibrosPorUsuario = dto.MaxLibrosPorUsuario;
                config.MultaPorDia = dto.MultaPorDia;
                config.DiasValidezReserva = dto.DiasValidezReserva;
                config.MaxRenovaciones = dto.MaxRenovaciones;
                config.PermitirReservas = dto.PermitirReservas;

                await _db.SaveChangesAsync();
                return Ok("Configuración actualizada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }
    }
}