using BlazorCTH.Server.Modelo;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReservaController : ControllerBase
    {
        private readonly Contexto _db;

        public ReservaController(Contexto db)
        {
            _db = db;
        }

        // Crear nueva reserva
        [HttpPost("Crear")]
        public async Task<ActionResult<Reserva_DTO>> CrearReserva(CrearReserva_DTO dto)
        {
            try
            {
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();

                if (config?.PermitirReservas != true)
                    return BadRequest("El sistema de reservas está deshabilitado");

                // Verificar que el usuario existe y está activo
                var usuario = await _db.Usuarios.FindAsync(dto.IdUsuario);
                if (usuario == null || !usuario.Activo)
                    return BadRequest("Usuario no válido o inactivo");

                // Verificar que el libro existe
                var libro = await _db.Libros.FindAsync(dto.IdLibro);
                if (libro == null)
                    return NotFound("Libro no encontrado");

                // Verificar que el usuario no tenga ya una reserva activa de este libro
                var reservaExistente = await _db.Reservas
                    .AnyAsync(r => r.IdUsuario == dto.IdUsuario &&
                                  r.IdLibro == dto.IdLibro &&
                                  (r.Estado == EstadoReserva.EnCola || r.Estado == EstadoReserva.Disponible));

                if (reservaExistente)
                    return BadRequest("Ya tienes una reserva activa para este libro");

                // Verificar que el usuario no tenga el libro prestado
                var tienePrestamo = await _db.Prestamos
                    .AnyAsync(p => p.IdUsuario == dto.IdUsuario &&
                                  p.IdLibro == dto.IdLibro &&
                                  p.Estado == EstadoPrestamo.Activo);

                if (tienePrestamo)
                    return BadRequest("Ya tienes este libro en préstamo");

                // Obtener inventario
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == dto.IdLibro);

                if (inventario == null)
                    return BadRequest("No hay información de inventario para este libro");

                // Calcular posición en cola
                var posicionCola = await _db.Reservas
                    .CountAsync(r => r.IdLibro == dto.IdLibro &&
                                    (r.Estado == EstadoReserva.EnCola || r.Estado == EstadoReserva.Disponible)) + 1;

                var reserva = new Reserva
                {
                    IdUsuario = dto.IdUsuario,
                    IdLibro = dto.IdLibro,
                    FechaReserva = DateTime.Now,
                    Estado = inventario.CopiasDisponibles > 0 ? EstadoReserva.Disponible : EstadoReserva.EnCola,
                    PosicionCola = inventario.CopiasDisponibles > 0 ? 0 : posicionCola,
                    FechaExpiracion = inventario.CopiasDisponibles > 0
                        ? DateTime.Now.AddDays(config?.DiasValidezReserva ?? 3)
                        : DateTime.Now.AddDays(30) // Fecha tentativa para cola
                };

                _db.Reservas.Add(reserva);

                // Si está disponible, actualizar inventario
                if (reserva.Estado == EstadoReserva.Disponible)
                {
                    inventario.CopiasReservadas++;
                }

                await _db.SaveChangesAsync();

                var reservaDto = new Reserva_DTO
                {
                    Id = reserva.Id,
                    IdUsuario = reserva.IdUsuario,
                    NombreUsuario = usuario.NombreUsuario,
                    IdLibro = reserva.IdLibro,
                    NombreLibro = libro.Nombre,
                    UrlPortada = libro.UrlPortada,
                    FechaReserva = reserva.FechaReserva,
                    FechaExpiracion = reserva.FechaExpiracion,
                    Estado = reserva.Estado.ToString(),
                    PosicionCola = reserva.PosicionCola,
                    PuedeRecoger = reserva.Estado == EstadoReserva.Disponible
                };

                return Ok(reservaDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear reserva: {ex.Message}");
            }
        }

        // Recoger libro reservado (convierte reserva en préstamo)
        [HttpPost("Recoger/{idReserva}")]
        public async Task<ActionResult> RecogerLibro(int idReserva)
        {
            try
            {
                var reserva = await _db.Reservas
                    .Include(r => r.Libro)
                    .Include(r => r.Usuario)
                    .FirstOrDefaultAsync(r => r.Id == idReserva);

                if (reserva == null)
                    return NotFound("Reserva no encontrada");

                if (reserva.Estado != EstadoReserva.Disponible)
                    return BadRequest("Esta reserva no está disponible para recoger");

                if (DateTime.Now > reserva.FechaExpiracion)
                {
                    reserva.Estado = EstadoReserva.Expirado;
                    await _db.SaveChangesAsync();
                    return BadRequest("La reserva ha expirado");
                }

                // VALIDACIÓN CRÍTICA: Verificar inventario real
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);

                if (inventario == null)
                    return BadRequest("El libro no tiene inventario registrado");

                var copiasRealmenteDisponibles = inventario.CopiasTotales - inventario.CopiasEnPrestamo;

                if (copiasRealmenteDisponibles <= 0)
                    return BadRequest($"No hay copias disponibles para recoger. Total: {inventario.CopiasTotales}, En préstamo: {inventario.CopiasEnPrestamo}, Reservadas: {inventario.CopiasReservadas}");

                // Crear préstamo
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();
                var prestamo = new Prestamo
                {
                    IdUsuario = reserva.IdUsuario,
                    IdLibro = reserva.IdLibro,
                    FechaPrestamo = DateTime.Now,
                    FechaDevolucionEsperada = DateTime.Now.AddDays(config?.DiasPrestamo ?? 14),
                    Estado = EstadoPrestamo.Activo,
                    MultaPagada = false
                };

                _db.Prestamos.Add(prestamo);

                // Actualizar reserva
                reserva.Estado = EstadoReserva.Recogido;

                // Actualizar inventario correctamente
                inventario.CopiasReservadas--;
                inventario.CopiasEnPrestamo++;
                inventario.CopiasDisponibles = inventario.CopiasTotales - inventario.CopiasEnPrestamo - inventario.CopiasReservadas;

                await _db.SaveChangesAsync();

                // IMPORTANTE: Actualizar cola después de recoger
                await ActualizarPosicionesCola(reserva.IdLibro);

                // Si había más personas en cola y ahora hay inventario, procesar siguiente
                await ProcesarSiguienteEnCola(reserva.IdLibro);

                return Ok(new
                {
                    Mensaje = "Libro recogido exitosamente",
                    IdPrestamo = prestamo.Id,
                    FechaDevolucion = prestamo.FechaDevolucionEsperada
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al recoger libro: {ex.Message}");
            }
        }

        // Cancelar reserva
        [HttpDelete("Cancelar/{idReserva}")]
        public async Task<ActionResult> CancelarReserva(int idReserva)
        {
            try
            {
                var reserva = await _db.Reservas.FindAsync(idReserva);

                if (reserva == null)
                    return NotFound("Reserva no encontrada");

                if (reserva.Estado == EstadoReserva.Recogido)
                    return BadRequest("No se puede cancelar una reserva ya recogida");

                var estadoAnterior = reserva.Estado;
                reserva.Estado = EstadoReserva.Cancelado;

                // Si estaba disponible, liberar la copia reservada
                if (estadoAnterior == EstadoReserva.Disponible)
                {
                    var inventario = await _db.InventarioLibros
                        .FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);

                    if (inventario != null)
                    {
                        inventario.CopiasReservadas--;
                    }
                }

                await _db.SaveChangesAsync();

                // Actualizar posiciones en cola
                if (estadoAnterior == EstadoReserva.EnCola)
                {
                    await ActualizarPosicionesCola(reserva.IdLibro);
                }

                return Ok("Reserva cancelada exitosamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al cancelar reserva: {ex.Message}");
            }
        }

        // Obtener reservas de un usuario
        [HttpGet("Usuario/{idUsuario}")]
        public async Task<ActionResult<List<Reserva_DTO>>> ObtenerReservasPorUsuario(int idUsuario)
        {
            try
            {
                var reservas = await _db.Reservas
                    .Where(r => r.IdUsuario == idUsuario)
                    .Include(r => r.Libro)
                    .Include(r => r.Usuario)
                    .OrderByDescending(r => r.FechaReserva)
                    .Select(r => new Reserva_DTO
                    {
                        Id = r.Id,
                        IdUsuario = r.IdUsuario,
                        NombreUsuario = r.Usuario.NombreUsuario,
                        IdLibro = r.IdLibro,
                        NombreLibro = r.Libro.Nombre,
                        UrlPortada = r.Libro.UrlPortada,
                        FechaReserva = r.FechaReserva,
                        FechaExpiracion = r.FechaExpiracion,
                        Estado = r.Estado.ToString(),
                        PosicionCola = r.PosicionCola,
                        PuedeRecoger = r.Estado == EstadoReserva.Disponible && DateTime.Now <= r.FechaExpiracion
                    })
                    .ToListAsync();

                return Ok(reservas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener reservas: {ex.Message}");
            }
        }

        // Obtener todas las reservas (Admin)
        [HttpGet("Todas")]
        public async Task<ActionResult<List<Reserva_DTO>>> ObtenerTodasReservas()
        {
            try
            {
                var reservas = await _db.Reservas
                    .Include(r => r.Libro)
                    .Include(r => r.Usuario)
                    .OrderByDescending(r => r.FechaReserva)
                    .Select(r => new Reserva_DTO
                    {
                        Id = r.Id,
                        IdUsuario = r.IdUsuario,
                        NombreUsuario = r.Usuario.NombreUsuario,
                        IdLibro = r.IdLibro,
                        NombreLibro = r.Libro.Nombre,
                        UrlPortada = r.Libro.UrlPortada,
                        FechaReserva = r.FechaReserva,
                        FechaExpiracion = r.FechaExpiracion,
                        Estado = r.Estado.ToString(),
                        PosicionCola = r.PosicionCola,
                        PuedeRecoger = r.Estado == EstadoReserva.Disponible && DateTime.Now <= r.FechaExpiracion
                    })
                    .ToListAsync();

                return Ok(reservas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener reservas: {ex.Message}");
            }
        }

        // Obtener cola de espera de un libro
        [HttpGet("Cola/{idLibro}")]
        public async Task<ActionResult<List<Reserva_DTO>>> ObtenerColaEspera(int idLibro)
        {
            try
            {
                var cola = await _db.Reservas
                    .Where(r => r.IdLibro == idLibro && r.Estado == EstadoReserva.EnCola)
                    .Include(r => r.Usuario)
                    .Include(r => r.Libro)
                    .OrderBy(r => r.PosicionCola)
                    .Select(r => new Reserva_DTO
                    {
                        Id = r.Id,
                        IdUsuario = r.IdUsuario,
                        NombreUsuario = r.Usuario.NombreUsuario,
                        IdLibro = r.IdLibro,
                        NombreLibro = r.Libro.Nombre,
                        FechaReserva = r.FechaReserva,
                        Estado = r.Estado.ToString(),
                        PosicionCola = r.PosicionCola
                    })
                    .ToListAsync();

                return Ok(cola);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener cola: {ex.Message}");
            }
        }

        // Actualizar estados de reservas expiradas
        [HttpPost("ActualizarEstados")]
        public async Task<ActionResult> ActualizarEstadosReservas()
        {
            try
            {
                var reservasExpiradas = await _db.Reservas
                    .Where(r => r.Estado == EstadoReserva.Disponible &&
                               r.FechaExpiracion < DateTime.Now)
                    .ToListAsync();

                foreach (var reserva in reservasExpiradas)
                {
                    reserva.Estado = EstadoReserva.Expirado;

                    // Liberar copia reservada
                    var inventario = await _db.InventarioLibros
                        .FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);

                    if (inventario != null)
                    {
                        inventario.CopiasReservadas--;
                    }

                    // Procesar siguiente en cola
                    await ProcesarSiguienteEnCola(reserva.IdLibro);
                }

                await _db.SaveChangesAsync();

                return Ok($"{reservasExpiradas.Count} reservas actualizadas a estado Expirado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar estados: {ex.Message}");
            }
        }

        // NUEVO: Marcar manualmente una reserva como disponible
        [HttpPut("MarcarDisponible/{idReserva}")]
        public async Task<ActionResult> MarcarComoDisponible(int idReserva)
        {
            try
            {
                var reserva = await _db.Reservas
                    .Include(r => r.Libro)
                    .FirstOrDefaultAsync(r => r.Id == idReserva);

                if (reserva == null)
                    return NotFound("Reserva no encontrada");

                if (reserva.Estado != EstadoReserva.EnCola)
                    return BadRequest("Solo se pueden marcar como disponibles las reservas en cola");

                // Verificar que haya inventario disponible
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);

                if (inventario == null || inventario.CopiasDisponibles <= 0)
                    return BadRequest("No hay copias disponibles para marcar esta reserva");

                // Marcar como disponible
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();

                reserva.Estado = EstadoReserva.Disponible;
                reserva.FechaExpiracion = DateTime.Now.AddDays(config?.DiasValidezReserva ?? 3);
                reserva.PosicionCola = 0;

                // Actualizar inventario
                inventario.CopiasReservadas++;

                // Actualizar posiciones de la cola
                await ActualizarPosicionesCola(reserva.IdLibro);

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Mensaje = "Reserva marcada como disponible",
                    FechaExpiracion = reserva.FechaExpiracion
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al marcar como disponible: {ex.Message}");
            }
        }

        // Método auxiliar para actualizar posiciones en cola
        private async Task ActualizarPosicionesCola(int idLibro)
        {
            // Obtener todas las reservas en cola y ordenarlas
            var reservasEnCola = await _db.Reservas
                .Where(r => r.IdLibro == idLibro && r.Estado == EstadoReserva.EnCola)
                .OrderBy(r => r.FechaReserva) // Ordenar por fecha de reserva (FIFO)
                .ToListAsync();

            // Reasignar posiciones desde 1
            int posicion = 1;
            foreach (var reserva in reservasEnCola)
            {
                reserva.PosicionCola = posicion++;
            }

            await _db.SaveChangesAsync();
        }

        // Método auxiliar para procesar siguiente en cola
        private async Task ProcesarSiguienteEnCola(int idLibro)
        {
            var siguienteReserva = await _db.Reservas
                .Where(r => r.IdLibro == idLibro && r.Estado == EstadoReserva.EnCola)
                .OrderBy(r => r.PosicionCola)
                .FirstOrDefaultAsync();

            if (siguienteReserva != null)
            {
                var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();

                siguienteReserva.Estado = EstadoReserva.Disponible;
                siguienteReserva.FechaExpiracion = DateTime.Now.AddDays(config?.DiasValidezReserva ?? 3);
                siguienteReserva.PosicionCola = 0;

                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == idLibro);

                if (inventario != null)
                {
                    inventario.CopiasReservadas++;
                }

                await ActualizarPosicionesCola(idLibro);
            }
        }
    }
}