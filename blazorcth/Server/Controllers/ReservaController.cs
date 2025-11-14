using BlazorCTH.Server.Modelo;
using BlazorCTH.Server.Services;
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
        private readonly IEmailService _emailService;

        public ReservaController(Contexto db, IEmailService emailService)
        {
            _db = db;
            _emailService = emailService;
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

                // Si está disponible, actualizar inventario (CopiasReservadas y CopiasDisponibles)
                if (reserva.Estado == EstadoReserva.Disponible)
                {
                    inventario.CopiasReservadas++;
                    // CAMBIO: Decrementar CopiasDisponibles al asignar la copia a esta reserva
                    inventario.CopiasDisponibles--;
                }

                await _db.SaveChangesAsync();

                // NUEVO: Enviar Notificación si la reserva se creó como Disponible
                if (reserva.Estado == EstadoReserva.Disponible)
                {
                    try
                    {
                        await _emailService.EnviarNotificacionReservaDisponible(
                            usuario.Email,
                            usuario.NombreUsuario,
                            libro.Nombre,
                            reserva.FechaExpiracion
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error al enviar email de reserva disponible (CrearReserva): {ex.Message}");
                    }
                }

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

                    // Al expirar, también debemos actualizar el inventario (liberar la copia)
                    var inventarioExpiracion = await _db.InventarioLibros.FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);
                    if (inventarioExpiracion != null && inventarioExpiracion.CopiasReservadas > 0)
                    {
                        inventarioExpiracion.CopiasReservadas--;
                        // CAMBIO: Incrementar CopiasDisponibles
                        inventarioExpiracion.CopiasDisponibles++;
                        await ProcesarSiguienteEnCola(reserva.IdLibro);
                    }

                    await _db.SaveChangesAsync();
                    return BadRequest("La reserva ha expirado");
                }

                // VALIDACIÓN CRÍTICA: Verificar inventario
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == reserva.IdLibro);

                if (inventario == null)
                    return BadRequest("El libro no tiene inventario registrado");

                // Se elimina la validación redundante/confusa `copiasRealmenteDisponibles`
                // y se confía en que `CopiasReservadas` sea > 0, ya que es lo que se va a liberar.
                if (inventario.CopiasReservadas <= 0)
                {
                    // Esto indica una inconsistencia en el inventario.
                    return StatusCode(500, $"Error de inventario: La cantidad de copias reservadas ({inventario.CopiasReservadas}) es incoherente para esta reserva disponible.");
                }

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

                // Actualizar inventario
                inventario.CopiasReservadas--;
                inventario.CopiasEnPrestamo++;
                // La línea CopiasDisponibles = CopiasTotales - CopiasEnPrestamo - CopiasReservadas
                // se mantiene, ya que refleja el estado actual después de los cambios.
                inventario.CopiasDisponibles = inventario.CopiasTotales - inventario.CopiasEnPrestamo - inventario.CopiasReservadas;

                await _db.SaveChangesAsync();

                // IMPORTANTE: Actualizar cola después de recoger
                await ActualizarPosicionesCola(reserva.IdLibro);

                // Si había más personas en cola y ahora hay inventario (es decir, CopiasDisponibles aumentó
                // al no haber CopiasReservadas y no haber entrado en préstamos), procesar siguiente.
                // En este caso, la lógica de ProcesarSiguienteEnCola es mejor manejarla
                // en la devolución de un libro, pero aquí se dispara al liberar el "apartado" de la reserva.
                // Si la copia se convierte en préstamo, no se libera una copia.
                // Sin embargo, si el inventario.CopiasDisponibles pasa a ser 1 o más, se procesa la cola.
                // La función ProcesarSiguienteEnCola asume que hay inventario real.
                // Mantenemos la llamada, aunque su efecto es nulo si no hay más disponibilidad.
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
                        if (inventario.CopiasReservadas > 0)
                        {
                            inventario.CopiasReservadas--;
                            // CAMBIO: Incrementar CopiasDisponibles al liberar la copia reservada
                            inventario.CopiasDisponibles++;
                        }
                    }
                }

                await _db.SaveChangesAsync();

                // Actualizar posiciones en cola y procesar siguiente si la reserva cancelada estaba 'Disponible'
                if (estadoAnterior == EstadoReserva.EnCola || estadoAnterior == EstadoReserva.Disponible)
                {
                    await ActualizarPosicionesCola(reserva.IdLibro);
                    // Si se canceló una reserva Disponible, se liberó una copia. Intentar asignar al siguiente.
                    if (estadoAnterior == EstadoReserva.Disponible)
                    {
                        await ProcesarSiguienteEnCola(reserva.IdLibro);
                    }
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
                        if (inventario.CopiasReservadas > 0)
                        {
                            inventario.CopiasReservadas--;
                            // CAMBIO: Incrementar CopiasDisponibles al expirar
                            inventario.CopiasDisponibles++;
                        }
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
                // CAMBIO: Decrementar CopiasDisponibles al asignar la copia
                inventario.CopiasDisponibles--;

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

            // No hacemos SaveChanges aquí, ya que se espera que se haga en el método que llama
            // si forma parte de una transacción mayor. Sin embargo, para fines de coherencia
            // en la lógica auxiliar que es llamada de forma independiente (como en ActualizarEstadosReservas),
            // lo mantenemos. Lo ideal sería usar SaveChangesAsync fuera.
            // Para mantener la lógica original, mantendré SaveChangesAsync.
            await _db.SaveChangesAsync();
        }

        // Método auxiliar para procesar siguiente en cola
        private async Task ProcesarSiguienteEnCola(int idLibro)
        {
            var inventario = await _db.InventarioLibros.FirstOrDefaultAsync(i => i.IdLibro == idLibro);
            var config = await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync();

            // Si no hay inventario o no hay copias disponibles para asignar, salir.
            // Esto es crucial para que solo se active si hay una copia libre (la que se devolvió).
            if (inventario == null || inventario.CopiasDisponibles <= 0)
            {
                return;
            }

            var siguienteReserva = await _db.Reservas
                .Where(r => r.IdLibro == idLibro && r.Estado == EstadoReserva.EnCola)
                .OrderBy(r => r.PosicionCola)
                .FirstOrDefaultAsync();

            if (siguienteReserva != null)
            {
                // 1. ACTUALIZAR ESTADO DE LA RESERVA
                siguienteReserva.Estado = EstadoReserva.Disponible;
                siguienteReserva.FechaExpiracion = DateTime.Now.AddDays(config?.DiasValidezReserva ?? 3);
                siguienteReserva.PosicionCola = 0; // Se sale de la cola activa

                // 2. ¡ACTUALIZAR INVENTARIO! (La clave de la solución)
                inventario.CopiasReservadas++;
                inventario.CopiasDisponibles--;

                await _db.SaveChangesAsync(); // Guardar los cambios de la reserva y el inventario.

                // 3. Enviar Notificación de Reserva Disponible (Lógica de Email)
                try
                {
                    var usuario = await _db.Usuarios.FindAsync(siguienteReserva.IdUsuario);
                    var libro = await _db.Libros.FindAsync(idLibro);
                    if (usuario != null && libro != null)
                    {
                        await _emailService.EnviarNotificacionReservaDisponible(
                            usuario.Email,
                            usuario.NombreUsuario,
                            libro.Nombre,
                            siguienteReserva.FechaExpiracion
                        );
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al enviar email de reserva disponible (Procesar Siguiente): {ex.Message}");
                }

                // 4. Actualizar posiciones de la cola restante (opcional, pero buena práctica)
                await ActualizarPosicionesCola(idLibro);
            }
        }

    }
}