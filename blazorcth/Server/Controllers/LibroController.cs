using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LibroController : ControllerBase
    {
        private readonly Contexto _db;
        public LibroController(Contexto db)
        {
            _db = db;
        }

        private IQueryable<Libro_DTO> LibrosQuery()
        {
            return _db.Libros
                .Where(l => !string.IsNullOrWhiteSpace(l.UrlPortada))
                .Select(l => new Libro_DTO
                {
                    Id = l.Id,
                    Nombre = l.Nombre,
                    IdAutor = l.IdAutor,
                    NombreAutor = _db.Autors.Where(a => a.Id == l.IdAutor).Select(a => a.Nombre).FirstOrDefault(),
                    UrlPortada = l.UrlPortada,
                    Descripcion = l.Descripcion,
                    CopiasDisponibles = _db.InventarioLibros
                        .Where(i => i.IdLibro == l.Id)
                        .Select(i => i.CopiasTotales - i.CopiasEnPrestamo - i.CopiasReservadas)
                        .FirstOrDefault(),
                    EstaDisponible = _db.InventarioLibros
                        .Where(i => i.IdLibro == l.Id)
                        .Select(i => (i.CopiasTotales - i.CopiasEnPrestamo - i.CopiasReservadas) > 0)
                        .FirstOrDefault(),
                    PersonasEnCola = _db.Reservas
                        .Count(r => r.IdLibro == l.Id && r.Estado == BlazorCTH.Server.Modelo.EstadoReserva.EnCola)
                });
        }

        [HttpGet("GetLibros")]
        public async Task<ActionResult> GetLibros()
        {
            List<Libro_DTO> libros = await LibrosQuery().ToListAsync();
            // Siempre devolver 200 con la lista (vacía si no hay libros)
            return Ok(libros);
        }

        [HttpGet("GetLibro/{idLibro}")]
        public async Task<ActionResult> GetLibro(int idLibro)
        {
            try
            {
                   Libro_DTO libro = await LibrosQuery()
                    .Where(l => l.Id == idLibro)
                    .FirstOrDefaultAsync();

                if (libro == null) return NotFound("Libro no encontrado");

                return Ok(libro);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener Libro: {ex.Message}");
            }
        }

        [HttpPost("CrearLibros")]
        public async Task<ActionResult<Libro_DTO>> CrearLibros(Libro_DTO libro)
        {
            var NuevoLibro = new Libro
            {
                Id = libro.Id,
                Nombre = libro.Nombre,
                IdAutor = libro.IdAutor,
                UrlPortada = libro.UrlPortada,
                Descripcion = libro.Descripcion,
            };
            _db.Libros.Add(NuevoLibro);
            await _db.SaveChangesAsync();
            return Ok("Libro Agregado Correctamente");
        }

        [HttpDelete("Borrar/{Id}")]
        public async Task<ActionResult<List<Libro_DTO>>> BorrarLibro(int id)
        {
            var libro = await _db.Libros.FirstOrDefaultAsync(l => l.Id == id);
            if (libro == null)
            {
                return NotFound("Libro no encontrado");
            }
            _db.Libros.Remove(libro);
            await _db.SaveChangesAsync();
            // Devolver la lista actualizada con la misma proyección
            var libros = await LibrosQuery().ToListAsync();
            return Ok(libros);
        }

        [HttpPut("Actualizar/{Id}")]
        public async Task<ActionResult<Libro_DTO>> UpdateLibro(Libro_DTO dto, int Id)
        {
            var libro = await _db.Libros.FirstOrDefaultAsync(l => l.Id == Id);
            if (libro == null)
            {
                return NotFound("Libro no encontrado");
            }

            libro.Nombre = dto.Nombre;
            libro.IdAutor = dto.IdAutor;
            libro.UrlPortada = dto.UrlPortada;
            libro.Descripcion = dto.Descripcion;
            await _db.SaveChangesAsync();
            return Ok(libro);
        }

        [HttpGet("BuscarLibro/{busqueda}")]
        public async Task<List<Libro_DTO>> GetLibroBusqueda(string busqueda)
        {
            var libros = await (from l in _db.Libros
                                join a in _db.Autors on l.IdAutor equals a.Id
                                where l.Nombre.Contains(busqueda) || a.Nombre.Contains(busqueda)
                                select new Libro_DTO
                                {
                                    Id = l.Id,
                                    Nombre = l.Nombre,
                                    IdAutor = l.IdAutor,
                                    NombreAutor = _db.Autors.Where(au => au.Id == l.IdAutor).Select(au => au.Nombre).FirstOrDefault(),
                                    UrlPortada = l.UrlPortada,
                                    Descripcion = l.Descripcion,
                                    CopiasDisponibles = _db.InventarioLibros
                                        .Where(i => i.IdLibro == l.Id)
                                        .Select(i => i.CopiasDisponibles)
                                        .FirstOrDefault(),
                                    EstaDisponible = _db.InventarioLibros
                                        .Where(i => i.IdLibro == l.Id)
                                        .Select(i => i.CopiasDisponibles > 0)
                                        .FirstOrDefault(),
                                    PersonasEnCola = _db.Reservas
                                        .Count(r => r.IdLibro == l.Id && r.Estado == BlazorCTH.Server.Modelo.EstadoReserva.EnCola)
                                }).ToListAsync();

            return libros;
        }
    }
}