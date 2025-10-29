using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FavoritoController : ControllerBase
    {
        private readonly Contexto _db;

        public FavoritoController(Contexto db)
        {
            _db = db;
        }

        // Agregar libro a favoritos
        [HttpPost("Agregar")]
        public async Task<ActionResult<FavoritoResponse_DTO>> AgregarFavorito(AgregarFavorito_DTO dto)
        {
            try
            {
                // Verificar si ya existe en favoritos
                var existe = await _db.Favoritos
                    .AnyAsync(f => f.IdUsuario == dto.IdUsuario && f.IdLibro == dto.IdLibro);

                if (existe)
                {
                    return BadRequest(new FavoritoResponse_DTO
                    {
                        Succes = false,
                        Message = "Este libro ya está en favoritos"
                    });
                }

                // Crear nuevo favorito
                var nuevoFavorito = new Favorito
                {
                    IdUsuario = dto.IdUsuario,
                    IdLibro = dto.IdLibro,
                    FechaAgregado = DateTime.Now
                };

                _db.Favoritos.Add(nuevoFavorito);
                await _db.SaveChangesAsync();

                return Ok(new FavoritoResponse_DTO
                {
                    Succes = true,
                    Message = "Libro agregado a favoritos"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new FavoritoResponse_DTO
                {
                    Succes = false,
                    Message = $"Error al agregar favorito: {ex.Message}"
                });
            }
        }

        // Eliminar libro de favoritos
        [HttpDelete("Eliminar/{idUsuario}/{idLibro}")]
        public async Task<ActionResult<FavoritoResponse_DTO>> EliminarFavorito(int idUsuario, int idLibro)
        {
            try
            {
                var favorito = await _db.Favoritos
                    .FirstOrDefaultAsync(f => f.IdUsuario == idUsuario && f.IdLibro == idLibro);

                if (favorito == null)
                {
                    return NotFound(new FavoritoResponse_DTO
                    {
                        Succes = false,
                        Message = "Favorito no encontrado"
                    });
                }

                _db.Favoritos.Remove(favorito);
                await _db.SaveChangesAsync();

                return Ok(new FavoritoResponse_DTO
                {
                    Succes = true,
                    Message = "Libro eliminado de favoritos"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new FavoritoResponse_DTO
                {
                    Succes = false,
                    Message = $"Error al eliminar favorito: {ex.Message}"
                });
            }
        }

        // Obtener favoritos de un usuario
        [HttpGet("GetFavoritos/{idUsuario}")]
        public async Task<ActionResult<List<Favorito_DTO>>> GetFavoritos(int idUsuario)
        {
            try
            {
                var favoritos = await (from f in _db.Favoritos
                                       join l in _db.Libros on f.IdLibro equals l.Id
                                       join a in _db.Autors on l.IdAutor equals a.Id into autorJoin
                                       from autor in autorJoin.DefaultIfEmpty()
                                       where f.IdUsuario == idUsuario
                                       orderby f.FechaAgregado descending
                                       select new Favorito_DTO
                                       {
                                           Id = f.Id,
                                           IdUsuario = f.IdUsuario,
                                           IdLibro = f.IdLibro,
                                           FechaAgregado = f.FechaAgregado,
                                           Libro = new Libro_DTO
                                           {
                                               Id = l.Id,
                                               Nombre = l.Nombre,
                                               IdAutor = l.IdAutor,
                                               NombreAutor = autor != null ? autor.Nombre : string.Empty,
                                               UrlPortada = l.UrlPortada ?? string.Empty,
                                               Descripcion = l.Descripcion ?? string.Empty
                                           }
                                       }).OrderByDescending(f => f.FechaAgregado).ToListAsync();

                return Ok(favoritos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener favoritos: {ex.Message}");
            }
        }

        // Verificar si un libro está en favoritos
        [HttpGet("EsFavorito/{idUsuario}/{idLibro}")]
        public async Task<ActionResult<bool>> EsFavorito(int idUsuario, int idLibro)
        {
            try
            {
                var existe = await _db.Favoritos
                    .AnyAsync(f => f.IdUsuario == idUsuario && f.IdLibro == idLibro);

                return Ok(existe);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al verificar favorito: {ex.Message}");
            }
        }

        // Obtener IDs de libros favoritos de un usuario
        [HttpGet("GetIdsFavoritos/{idUsuario}")]
        public async Task<ActionResult<List<int>>> GetIdsFavoritos(int idUsuario)
        {
            try
            {
                var ids = await _db.Favoritos
                    .Where(f => f.IdUsuario == idUsuario)
                    .Select(f => f.IdLibro)
                    .ToListAsync();

                return Ok(ids);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener IDs de favoritos: {ex.Message}");
            }
        }
    }
}


