using BlazorCTH.Server.Modelo;
using BlazorCTH.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly Contexto _db;
        private readonly IEmailService _emailService;

        public NotificationController(Contexto db, IEmailService emailService)
        {
            _db = db;
            _emailService = emailService;
        }

        // Enviar recordatorios de devolución (3 días antes)
        [HttpPost("EnviarRecordatoriosDevolucion")]
        public async Task<ActionResult> EnviarRecordatoriosDevolucion()
        {
            try
            {
                var fechaLimite = DateTime.Now.AddDays(1).Date;

                var prestamos = await _db.Prestamos
                    .Include(p => p.Usuario)
                    .Include(p => p.Libro)
                    .Where(p => p.Estado == EstadoPrestamo.Activo &&
                                p.FechaDevolucionEsperada.Date == fechaLimite)
                    .ToListAsync();

                int enviados = 0;
                var errores = new List<string>();

                foreach (var prestamo in prestamos)
                {
                    try
                    {
                        var diasRestantes = (prestamo.FechaDevolucionEsperada - DateTime.Now).Days;

                        await _emailService.EnviarRecordatorioDevolucion(
                            prestamo.Usuario.Email,
                            prestamo.Usuario.NombreUsuario,
                            prestamo.Libro.Nombre,
                            prestamo.FechaDevolucionEsperada,
                            diasRestantes
                        );

                        enviados++;
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error al enviar email a {prestamo.Usuario.Email}: {ex.Message}");
                    }
                }

                return Ok(new
                {
                    Mensaje = $"Recordatorios enviados: {enviados} de {prestamos.Count}",
                    Enviados = enviados,
                    Total = prestamos.Count,
                    Errores = errores
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al enviar recordatorios: {ex.Message}");
            }
        }

        // Enviar notificaciones de atraso
        [HttpPost("EnviarNotificacionesAtraso")]
        public async Task<ActionResult> EnviarNotificacionesAtraso()
        {
            try
            {
                var prestamosAtrasados = await _db.Prestamos
                    .Include(p => p.Usuario)
                    .Include(p => p.Libro)
                    .Where(p => p.Estado == EstadoPrestamo.Atrasado &&
                                p.MontoMulta > 0)
                    .ToListAsync();

                int enviados = 0;
                var errores = new List<string>();

                foreach (var prestamo in prestamosAtrasados)
                {
                    try
                    {
                        var diasAtraso = (DateTime.Now - prestamo.FechaDevolucionEsperada).Days;

                        await _emailService.EnviarNotificacionAtraso(
                            prestamo.Usuario.Email,
                            prestamo.Usuario.NombreUsuario,
                            prestamo.Libro.Nombre,
                            diasAtraso,
                            prestamo.MontoMulta ?? 0
                        );

                        enviados++;
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error al enviar email a {prestamo.Usuario.Email}: {ex.Message}");
                    }
                }

                return Ok(new
                {
                    Mensaje = $"Notificaciones de atraso enviadas: {enviados} de {prestamosAtrasados.Count}",
                    Enviados = enviados,
                    Total = prestamosAtrasados.Count,
                    Errores = errores
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al enviar notificaciones: {ex.Message}");
            }
        }

        // Enviar notificación individual de confirmación de préstamo
        [HttpPost("EnviarConfirmacionPrestamo/{idPrestamo}")]
        public async Task<ActionResult> EnviarConfirmacionPrestamo(int idPrestamo)
        {
            try
            {
                var prestamo = await _db.Prestamos
                    .Include(p => p.Usuario)
                    .Include(p => p.Libro)
                    .FirstOrDefaultAsync(p => p.Id == idPrestamo);

                if (prestamo == null)
                    return NotFound("Préstamo no encontrado");

                await _emailService.EnviarConfirmacionPrestamo(
                    prestamo.Usuario.Email,
                    prestamo.Usuario.NombreUsuario,
                    prestamo.Libro.Nombre,
                    prestamo.FechaDevolucionEsperada
                );

                return Ok("Email de confirmación enviado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al enviar confirmación: {ex.Message}");
            }
        }

        // Enviar notificación de reserva disponible
        [HttpPost("EnviarNotificacionReservaDisponible/{idReserva}")]
        public async Task<ActionResult> EnviarNotificacionReservaDisponible(int idReserva)
        {
            try
            {
                var reserva = await _db.Reservas
                    .Include(r => r.Usuario)
                    .Include(r => r.Libro)
                    .FirstOrDefaultAsync(r => r.Id == idReserva);

                if (reserva == null)
                    return NotFound("Reserva no encontrada");

                if (reserva.Estado != EstadoReserva.Disponible)
                    return BadRequest("La reserva no está en estado disponible");

                await _emailService.EnviarNotificacionReservaDisponible(
                    reserva.Usuario.Email,
                    reserva.Usuario.NombreUsuario,
                    reserva.Libro.Nombre,
                    reserva.FechaExpiracion
                );

                return Ok("Email de notificación enviado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al enviar notificación: {ex.Message}");
            }
        }

        // Tarea programada para ejecutar todas las notificaciones
        [HttpPost("EjecutarNotificacionesDiarias")]
        public async Task<ActionResult> EjecutarNotificacionesDiarias()
        {
            try
            {
                var resultados = new
                {
                    Recordatorios = await EnviarRecordatoriosDevolucionInterno(),
                    Atrasos = await EnviarNotificacionesAtrasoInterno()
                };

                return Ok(new
                {
                    Mensaje = "Notificaciones diarias ejecutadas",
                    Resultados = resultados,
                    Fecha = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al ejecutar notificaciones: {ex.Message}");
            }
        }

        // Métodos internos auxiliares
        private async Task<object> EnviarRecordatoriosDevolucionInterno()
        {
            var fechaLimite = DateTime.Now.AddDays(3).Date;

            var prestamos = await _db.Prestamos
                .Include(p => p.Usuario)
                .Include(p => p.Libro)
                .Where(p => p.Estado == EstadoPrestamo.Activo &&
                            p.FechaDevolucionEsperada.Date == fechaLimite)
                .ToListAsync();

            int enviados = 0;
            foreach (var prestamo in prestamos)
            {
                try
                {
                    var diasRestantes = (prestamo.FechaDevolucionEsperada - DateTime.Now).Days;
                    await _emailService.EnviarRecordatorioDevolucion(
                        prestamo.Usuario.Email,
                        prestamo.Usuario.NombreUsuario,
                        prestamo.Libro.Nombre,
                        prestamo.FechaDevolucionEsperada,
                        diasRestantes
                    );
                    enviados++;
                }
                catch { }
            }

            return new { Enviados = enviados, Total = prestamos.Count };
        }

        private async Task<object> EnviarNotificacionesAtrasoInterno()
        {
            var prestamosAtrasados = await _db.Prestamos
                .Include(p => p.Usuario)
                .Include(p => p.Libro)
                .Where(p => p.Estado == EstadoPrestamo.Atrasado &&
                            p.MontoMulta > 0)
                .ToListAsync();

            int enviados = 0;
            foreach (var prestamo in prestamosAtrasados)
            {
                try
                {
                    var diasAtraso = (DateTime.Now - prestamo.FechaDevolucionEsperada).Days;
                    await _emailService.EnviarNotificacionAtraso(
                        prestamo.Usuario.Email,
                        prestamo.Usuario.NombreUsuario,
                        prestamo.Libro.Nombre,
                        diasAtraso,
                        prestamo.MontoMulta ?? 0
                    );
                    enviados++;
                }
                catch { }
            }

            return new { Enviados = enviados, Total = prestamosAtrasados.Count };
        }
    }
}