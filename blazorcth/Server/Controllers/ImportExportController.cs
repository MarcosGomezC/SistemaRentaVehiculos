using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using System.Data;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImportExportController : ControllerBase
    {
        private readonly Contexto _db;

        public ImportExportController(Contexto db)
        {
            _db = db;
        }

        // ============= EXPORTAR =============

        [HttpGet("ExportarAutores")]
        public async Task<IActionResult> ExportarAutores()
        {
            try
            {
                var autores = await _db.Autors.ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Autores");

                // Encabezados
                worksheet.Cell(1, 1).Value = "Id";
                worksheet.Cell(1, 2).Value = "Nombre";
                worksheet.Cell(1, 3).Value = "UrlBiografia";

                // Datos
                for (int i = 0; i < autores.Count; i++)
                {
                    worksheet.Cell(i + 2, 1).Value = autores[i].Id;
                    worksheet.Cell(i + 2, 2).Value = autores[i].Nombre;
                    worksheet.Cell(i + 2, 3).Value = autores[i].UrlBiografia;
                }

                // Formato
                worksheet.Range(1, 1, 1, 3).Style.Font.Bold = true;
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                    $"Autores_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al exportar autores: {ex.Message}");
            }
        }

        [HttpGet("ExportarLibros")]
        public async Task<IActionResult> ExportarLibros()
        {
            try
            {
                var libros = await _db.Libros.Include(l => l.Autor).ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Libros");

                // Encabezados
                worksheet.Cell(1, 1).Value = "Id";
                worksheet.Cell(1, 2).Value = "Nombre";
                worksheet.Cell(1, 3).Value = "IdAutor";
                worksheet.Cell(1, 4).Value = "NombreAutor";
                worksheet.Cell(1, 5).Value = "UrlPortada";
                worksheet.Cell(1, 6).Value = "Descripcion";

                // Datos
                for (int i = 0; i < libros.Count; i++)
                {
                    var autor = await _db.Autors.FindAsync(libros[i].IdAutor);
                    worksheet.Cell(i + 2, 1).Value = libros[i].Id;
                    worksheet.Cell(i + 2, 2).Value = libros[i].Nombre;
                    worksheet.Cell(i + 2, 3).Value = libros[i].IdAutor;
                    worksheet.Cell(i + 2, 4).Value = autor?.Nombre ?? "";
                    worksheet.Cell(i + 2, 5).Value = libros[i].UrlPortada ?? "";
                    worksheet.Cell(i + 2, 6).Value = libros[i].Descripcion ?? "";
                }

                worksheet.Range(1, 1, 1, 6).Style.Font.Bold = true;
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Libros_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al exportar libros: {ex.Message}");
            }
        }

        [HttpGet("ExportarUsuarios")]
        public async Task<IActionResult> ExportarUsuarios()
        {
            try
            {
                var usuarios = await _db.Usuarios.ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Usuarios");

                // Encabezados
                worksheet.Cell(1, 1).Value = "Id";
                worksheet.Cell(1, 2).Value = "Nombre";
                worksheet.Cell(1, 3).Value = "Apellido";
                worksheet.Cell(1, 4).Value = "NombreUsuario";
                worksheet.Cell(1, 5).Value = "Email";
                worksheet.Cell(1, 6).Value = "Rol";
                worksheet.Cell(1, 7).Value = "FechaCreacion";
                worksheet.Cell(1, 8).Value = "Activo";

                // Datos
                for (int i = 0; i < usuarios.Count; i++)
                {
                    worksheet.Cell(i + 2, 1).Value = usuarios[i].Id;
                    worksheet.Cell(i + 2, 2).Value = usuarios[i].Nombre;
                    worksheet.Cell(i + 2, 3).Value = usuarios[i].Apellido;
                    worksheet.Cell(i + 2, 4).Value = usuarios[i].NombreUsuario;
                    worksheet.Cell(i + 2, 5).Value = usuarios[i].Email;
                    worksheet.Cell(i + 2, 6).Value = usuarios[i].Rol;
                    worksheet.Cell(i + 2, 7).Value = usuarios[i].FechaCreacion.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cell(i + 2, 8).Value = usuarios[i].Activo ? "Sí" : "No";
                }

                worksheet.Range(1, 1, 1, 8).Style.Font.Bold = true;
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Usuarios_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al exportar usuarios: {ex.Message}");
            }
        }

        // ============= VISTA PREVIA (LEER ARCHIVO) =============

        [HttpPost("VistaPrevia/{tipo}")]
        public async Task<IActionResult> VistaPrevia(IFormFile archivo, string tipo)
        {
            try
            {
                if (archivo == null || archivo.Length == 0)
                    return BadRequest("No se proporcionó ningún archivo");

                using var stream = new MemoryStream();
                await archivo.CopyToAsync(stream);
                stream.Position = 0;

                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheet(1);

                var datos = new List<Dictionary<string, string>>();

                // Leer encabezados
                var headerRow = worksheet.Row(1);
                var headers = new List<string>();
                int colCount = headerRow.CellsUsed().Count();

                for (int col = 1; col <= colCount; col++)
                {
                    headers.Add(headerRow.Cell(col).GetString());
                }

                // Leer datos
                var rows = worksheet.RowsUsed().Skip(1);
                foreach (var row in rows)
                {
                    var rowData = new Dictionary<string, string>();
                    for (int col = 1; col <= colCount; col++)
                    {
                        var header = headers[col - 1];
                        var value = row.Cell(col).GetString();
                        rowData[header] = value;
                    }
                    datos.Add(rowData);
                }

                return Ok(new { Datos = datos, TotalRegistros = datos.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al procesar archivo: {ex.Message}");
            }
        }

        // ============= IMPORTAR =============

        [HttpPost("ImportarAutores")]
        public async Task<IActionResult> ImportarAutores([FromBody] List<Autor_DTO> autores)
        {
            try
            {
                int insertados = 0;
                int actualizados = 0;
                var errores = new List<string>();

                foreach (var autorDto in autores)
                {
                    try
                    {
                        // Si tiene ID, intentar actualizar
                        if (autorDto.Id > 0)
                        {
                            var autorExistente = await _db.Autors.FindAsync(autorDto.Id);
                            if (autorExistente != null)
                            {
                                autorExistente.Nombre = autorDto.Nombre;
                                autorExistente.UrlBiografia = autorDto.UrlBiografia;
                                actualizados++;
                            }
                            else
                            {
                                // Si no existe, crear nuevo sin el ID
                                _db.Autors.Add(new Autor
                                {
                                    Nombre = autorDto.Nombre,
                                    UrlBiografia = autorDto.UrlBiografia
                                });
                                insertados++;
                            }
                        }
                        else
                        {
                            // Crear nuevo
                            _db.Autors.Add(new Autor
                            {
                                Nombre = autorDto.Nombre,
                                UrlBiografia = autorDto.UrlBiografia
                            });
                            insertados++;
                        }
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error en autor '{autorDto.Nombre}': {ex.Message}");
                    }
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Insertados = insertados,
                    Actualizados = actualizados,
                    Errores = errores,
                    Mensaje = $"Proceso completado: {insertados} insertados, {actualizados} actualizados"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al importar autores: {ex.Message}");
            }
        }

        [HttpPost("ImportarLibros")]
        public async Task<IActionResult> ImportarLibros([FromBody] List<Libro_DTO> libros)
        {
            try
            {
                int insertados = 0;
                int actualizados = 0;
                var errores = new List<string>();

                foreach (var libroDto in libros)
                {
                    try
                    {
                        // Validar que el autor existe
                        var autorExiste = await _db.Autors.AnyAsync(a => a.Id == libroDto.IdAutor);
                        if (!autorExiste)
                        {
                            errores.Add($"El autor con ID {libroDto.IdAutor} no existe para el libro '{libroDto.Nombre}'");
                            continue;
                        }

                        if (libroDto.Id > 0)
                        {
                            var libroExistente = await _db.Libros.FindAsync(libroDto.Id);
                            if (libroExistente != null)
                            {
                                libroExistente.Nombre = libroDto.Nombre;
                                libroExistente.IdAutor = libroDto.IdAutor;
                                libroExistente.UrlPortada = libroDto.UrlPortada;
                                libroExistente.Descripcion = libroDto.Descripcion;
                                libroExistente.Inventario = null; // Evitar modificar inventario en esta importación    
                                actualizados++;
                            }
                            else
                            {
                                _db.Libros.Add(new Libro
                                {
                                    Nombre = libroDto.Nombre,
                                    IdAutor = libroDto.IdAutor,
                                    UrlPortada = libroDto.UrlPortada,
                                    Descripcion = libroDto.Descripcion
                                });
                                insertados++;
                            }
                        }
                        else
                        {
                            _db.Libros.Add(new Libro
                            {
                                Nombre = libroDto.Nombre,
                                IdAutor = libroDto.IdAutor,
                                UrlPortada = libroDto.UrlPortada,
                                Descripcion = libroDto.Descripcion
                            });
                            insertados++;
                        }
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error en libro '{libroDto.Nombre}': {ex.Message}");
                    }
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Insertados = insertados,
                    Actualizados = actualizados,
                    Errores = errores,
                    Mensaje = $"Proceso completado: {insertados} insertados, {actualizados} actualizados"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al importar libros: {ex.Message}");
            }
        }

        [HttpPost("ImportarUsuarios")]
        public async Task<IActionResult> ImportarUsuarios([FromBody] List<Usuario_DTO> usuarios)
        {
            try
            {
                int insertados = 0;
                int actualizados = 0;
                var errores = new List<string>();

                foreach (var usuarioDto in usuarios)
                {
                    try
                    {
                        if (usuarioDto.Id > 0)
                        {
                            var usuarioExistente = await _db.Usuarios.FindAsync(usuarioDto.Id);
                            if (usuarioExistente != null)
                            {
                                usuarioExistente.Nombre = usuarioDto.Nombre;
                                usuarioExistente.Apellido = usuarioDto.Apellido;
                                usuarioExistente.Email = usuarioDto.Email;
                                usuarioExistente.Rol = usuarioDto.Rol;
                                usuarioExistente.Activo = usuarioDto.Activo;
                                actualizados++;
                            }
                            else
                            {
                                errores.Add($"Usuario con ID {usuarioDto.Id} no encontrado");
                            }
                        }
                        else
                        {
                            errores.Add($"No se pueden importar nuevos usuarios (requiere contraseña)");
                        }
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error en usuario '{usuarioDto.NombreUsuario}': {ex.Message}");
                    }
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Insertados = insertados,
                    Actualizados = actualizados,
                    Errores = errores,
                    Mensaje = $"Proceso completado: {actualizados} actualizados"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al importar usuarios: {ex.Message}");
            }
        }
    }
}