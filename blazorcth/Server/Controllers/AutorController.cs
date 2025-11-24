using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using BlazorCTH.Shared.DTOS;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlazorCTH.Server.Modelo;

namespace server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutorController : ControllerBase
    {
        private readonly Contexto _db;
        public AutorController(Contexto db) => _db = db;

        [HttpGet("GetAutores")]
        public async Task<ActionResult<List<Autor_DTO>>> GetAutores()
        {
            try
            {
                var autores = await _db.Autors
                    .Select(a => new Autor_DTO
                    {
                        Id = a.Id,
                        Nombre = a.Nombre,
                        UrlBiografia = a.UrlBiografia
                    })
                    .ToListAsync();

                // Siempre devolver 200 OK con la lista (vacía si no hay autores)
                return Ok(autores ?? new List<Autor_DTO>());
            }
            catch (System.Exception ex)
            {
                // Loguea el error en servidor; devuelve 500 al cliente
                System.Console.Error.WriteLine(ex);
                return StatusCode(500, "Error interno al obtener autores.");
            }
        }

        [HttpGet("GetAutorLibros/{idAutor}")]
        public async Task<ActionResult> GetAutorLibros(int idAutor)
        {
            var autor = await _db.Autors.FirstOrDefaultAsync(a => a.Id == idAutor);
            if (autor == null)
            {
                return NotFound("Autor no encontrado");
            }


            return Ok(autor);
        }
        [HttpGet("BuscarAutor/{Nombre}")]      
        public async Task<List<Autor_DTO>> GetAutor(string Nombre)
        {
            var autores = await _db.Autors
                .Where(a => a.Nombre.ToUpper().Contains(Nombre.ToUpper()))
                .Select(a => new Autor_DTO
                {
                    Id = a.Id,
                    Nombre = a.Nombre,
                    UrlBiografia = a.UrlBiografia

                })
                .ToListAsync();

            if (!autores.Any())
                return new List<Autor_DTO>();

            return autores;
        }


        [HttpPost("Crear")]
        public async Task<ActionResult> CreateAutor(Autor_DTO autor)
        {
            var NuevoAutor = new Autor
            {
                Id = autor.Id,
                Nombre = autor.Nombre,
                UrlBiografia = autor.UrlBiografia
            };     
            _db.Autors.Add(NuevoAutor);
            await _db.SaveChangesAsync();
            return Ok("Autor creado correctamente");
        }
        [HttpDelete("Borrar/{Id}")]
        public async Task<ActionResult<List<Autor>>>DeleteAutor( int Id)
        {
            var autor = await _db.Autors.FirstOrDefaultAsync(l => l.Id == Id);
            if(autor == null)
            {
                return NotFound("NO Existe");
            }

            _db.Autors.Remove(autor);
            await _db.SaveChangesAsync();
            return Ok(await GetAutores());
        }

        [HttpPut("Actualizar/{Id}")]
        public async Task<ActionResult<Autor_DTO>>UpdateAutor(Autor_DTO dto, int Id )
        {
            var autor = await _db.Autors.FirstOrDefaultAsync(l => l.Id == Id);
            autor.Nombre = dto.Nombre;
            autor.UrlBiografia = dto.UrlBiografia;
            
            await _db.SaveChangesAsync();
            return Ok(autor);
        }

               
    }
}
