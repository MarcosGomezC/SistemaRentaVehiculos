using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;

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

        [HttpGet("GetLibros")]
        public async Task<ActionResult<List<Libro_DTO>>> GetLibros()
        {
            var libros = await _db.Libros
                .Where(l => !string.IsNullOrWhiteSpace(l.UrlPortada))
                .Select(l => new Libro_DTO
                {
                    Id = l.Id,
                    Nombre = l.Nombre,
                    IdAutor = l.IdAutor,
                    NombreAutor = _db.Autors.Where(a => a.Id == l.IdAutor).Select(a => a.Nombre).FirstOrDefault(),
                    UrlPortada = l.UrlPortada,
                    Descripcion = l.Descripcion
                })
                .ToListAsync();

            // Devolver 200 con la lista (vacía si no hay resultados)
            return Ok(libros);
        }

        [HttpGet("GetLibro/{idLibro}")]
        public async Task<ActionResult<Libro_DTO>> GetLibro(int idLibro)
        {
            var libro = await _db.Libros
                .Where(l => !string.IsNullOrWhiteSpace(l.UrlPortada) && l.Id == idLibro)
                .Select(l => new Libro_DTO
                {
                    Id = l.Id,
                    Nombre = l.Nombre,
                    IdAutor = l.IdAutor,
                    NombreAutor = _db.Autors.Where(a => a.Id == l.IdAutor).Select(a => a.Nombre).FirstOrDefault(),
                    UrlPortada = l.UrlPortada,
                    Descripcion = l.Descripcion
                })
                .FirstOrDefaultAsync();

            if (libro == null)
                return NotFound("Libro no encontrado");

            return Ok(libro);
        }

        [HttpPost("CrearLibros")]
        public async Task<ActionResult<Libro_DTO>> CrearLibros([FromBody] Libro_DTO libro)
        {
            var NuevoLibro = new Libro
            {
                Nombre = libro.Nombre,
                IdAutor = libro.IdAutor,
                UrlPortada = libro.UrlPortada,
                Descripcion = libro.Descripcion,
                Inventario = new InventarioLibro
                {
                    CopiasDisponibles = 0,
                    CopiasEnPrestamo = 0,
                    CopiasReservadas = 0,
                    CopiasTotales = 0
                }
            };

            _db.Libros.Add(NuevoLibro);
            await _db.SaveChangesAsync();

            var createdDto = new Libro_DTO
            {
                Id = NuevoLibro.Id,
                Nombre = NuevoLibro.Nombre,
                IdAutor = NuevoLibro.IdAutor,
                NombreAutor = _db.Autors.Where(a => a.Id == NuevoLibro.IdAutor).Select(a => a.Nombre).FirstOrDefault(),
                UrlPortada = NuevoLibro.UrlPortada,
                Descripcion = NuevoLibro.Descripcion
            };

            return CreatedAtAction(nameof(GetLibro), new { idLibro = NuevoLibro.Id }, createdDto);
        }

        [HttpDelete("Borrar/{id}")]
        public async Task<IActionResult> BorrarLibro(int id)
        {
            var libro = await _db.Libros.FindAsync(id);
            if (libro == null)
                return NotFound("Libro no encontrado");

            _db.Libros.Remove(libro);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("Actualizar/{id}")]
        public async Task<ActionResult<Libro_DTO>> UpdateLibro(int id, [FromBody] Libro_DTO dto)
        {
            var libro = await _db.Libros.FindAsync(id);
            if (libro == null) return NotFound();

            libro.Nombre = dto.Nombre;
            libro.IdAutor = dto.IdAutor;
            libro.UrlPortada = dto.UrlPortada;
            libro.Descripcion = dto.Descripcion;
            await _db.SaveChangesAsync();

            var updatedDto = new Libro_DTO
            {
                Id = libro.Id,
                Nombre = libro.Nombre,
                IdAutor = libro.IdAutor,
                NombreAutor = _db.Autors.Where(a => a.Id == libro.IdAutor).Select(a => a.Nombre).FirstOrDefault(),
                UrlPortada = libro.UrlPortada,
                Descripcion = libro.Descripcion
            };

            return Ok(updatedDto);
        }

        [HttpGet("BuscarLibro/{busqueda}")]
        public async Task<ActionResult<List<Libro_DTO>>> BuscarLibro(string busqueda)
        {
            var libros = await (from l in _db.Libros
                          join a in _db.Autors on l.IdAutor equals a.Id
                          where l.Nombre.Contains(busqueda) || a.Nombre.Contains(busqueda)
                          select new Libro_DTO
                          {
                              Id = l.Id,
                              Nombre = l.Nombre,
                              IdAutor = l.IdAutor,
                              NombreAutor = a.Nombre,
                              UrlPortada = l.UrlPortada,
                              Descripcion = l.Descripcion
                          }
                ).ToListAsync();

            return Ok(libros);
        }
    }
}
