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
    public class PrestamoController : ControllerBase
    {
        private readonly Contexto _db;
        private readonly IEmailService _emailService;

        public PrestamoController(Contexto db, IEmailService emailService)
        {
            _db = db;
            _emailService = emailService;
        }

        // Obtener configuración de la biblioteca
        private async Task<ConfiguracionBiblioteca> ObtenerConfiguracion()
        {
            return await _db.ConfiguracionBiblioteca.FirstOrDefaultAsync()
                ?? new ConfiguracionBiblioteca();
        }

        // Calcular multa por días de retraso
        // Calcular multa por días de retraso
        private async Task<decimal> CalcularMulta(DateTime fechaDevolucionEsperada)
        {
            var config = await ObtenerConfiguracion();

            if (DateTime.Now <= fechaDevolucionEsperada) return 0;
            var diferencia = DateTime.Now.Subtract(fechaDevolucionEsperada);
            var diasRetraso = (int)Math.Ceiling(diferencia.TotalDays);

            return diasRetraso * config.MultaPorDia;
        }


        // Crear nuevo préstamo
        [HttpPost("Crear")]
        public async Task<ActionResult<Prestamo_DTO>> CrearPrestamo(CrearPrestamo_DTO dto)
        {
            try
            {
                var config = await ObtenerConfiguracion();

                // Validar que el usuario existe
                var usuario = await _db.Usuarios.FindAsync(dto.IdUsuario);
                if (usuario == null || !usuario.Activo)
                    return BadRequest("Usuario no válido o inactivo");

                // Verificar límite de préstamos del usuario
                var prestamosActivos = await _db.Prestamos
                    .CountAsync(p => p.IdUsuario == dto.IdUsuario && p.Estado == EstadoPrestamo.Activo);

                if (prestamosActivos >= config.MaxLibrosPorUsuario)
                    return BadRequest($"El usuario ha alcanzado el límite de {config.MaxLibrosPorUsuario} préstamos simultáneos");

                // Verificar que el usuario no tenga multas pendientes
                var multasPendientes = await _db.Prestamos
                    .Where(p => p.IdUsuario == dto.IdUsuario && p.MontoMulta > 0 && !p.MultaPagada)
                    .SumAsync(p => p.MontoMulta ?? 0);

                if (multasPendientes > 0)
                    return BadRequest($"El usuario tiene multas pendientes por ${multasPendientes:F2}");

                // Verificar disponibilidad del libro en inventario
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == dto.IdLibro);

                if (inventario == null)
                    return BadRequest("Este libro no tiene inventario registrado");

                // VALIDACIÓN CRÍTICA: Verificar copias realmente disponibles
                var copiasRealmenteDisponibles = inventario.CopiasTotales - inventario.CopiasEnPrestamo - inventario.CopiasReservadas;

                if (copiasRealmenteDisponibles <= 0)
                    return BadRequest($"No hay copias disponibles. Total: {inventario.CopiasTotales}, En préstamo: {inventario.CopiasEnPrestamo}, Reservadas: {inventario.CopiasReservadas}");

                // Crear el préstamo
                var prestamo = new Prestamo
                {
                    IdUsuario = dto.IdUsuario,
                    IdLibro = dto.IdLibro,
                    FechaPrestamo = DateTime.Now,
                    FechaDevolucionEsperada = DateTime.Now.AddDays(config.DiasPrestamo),
                    Estado = EstadoPrestamo.Activo,
                    MultaPagada = false
                };

                _db.Prestamos.Add(prestamo);

                // Actualizar inventario
                inventario.CopiasDisponibles = copiasRealmenteDisponibles - 1;
                inventario.CopiasEnPrestamo++;

                await _db.SaveChangesAsync();
                try
                {
                    // La llamada al servicio de email ya existe para la notificación de préstamo
                    var libroPrestado = await _db.Libros.FindAsync(dto.IdLibro);
                    await _emailService.EnviarNotificacionPrestamo(usuario.Email, usuario.NombreUsuario, prestamo, libroPrestado);
                }
                catch (Exception ex)
                {
                    // Corregir el mensaje de error para que sea más específico
                    Console.WriteLine($"Error al enviar email de confirmación de préstamo: {ex.Message}");
                }

                // Devolver DTO
                var libro = await _db.Libros.FindAsync(dto.IdLibro);
                var prestamoDto = new Prestamo_DTO
                {
                    Id = prestamo.Id,
                    IdUsuario = prestamo.IdUsuario,
                    NombreUsuario = usuario.NombreUsuario,
                    IdLibro = prestamo.IdLibro,
                    NombreLibro = libro.Nombre,
                    UrlPortada = libro.UrlPortada,
                    FechaPrestamo = prestamo.FechaPrestamo,
                    FechaDevolucionEsperada = prestamo.FechaDevolucionEsperada,
                    Estado = prestamo.Estado.ToString(),
                    DiasRestantes = (prestamo.FechaDevolucionEsperada - DateTime.Now).Days
                };


                return Ok(prestamoDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear préstamo: {ex.Message}");
            }
        }

        // Devolver libro
        [HttpPut("Devolver/{idPrestamo}")]
        public async Task<ActionResult> DevolverLibro(int idPrestamo)
        {
            try
            {
                var prestamo = await _db.Prestamos
                    .Include(p => p.Libro)
                    .FirstOrDefaultAsync(p => p.Id == idPrestamo);

                if (prestamo == null)
                    return NotFound("Préstamo no encontrado");

                if (prestamo.Estado == EstadoPrestamo.Devuelto)
                    return BadRequest("Este préstamo ya fue devuelto");

                // NUEVO: Si está atrasado, verificar que la multa esté pagada
                if (prestamo.Estado == EstadoPrestamo.Atrasado)
                {
                    // Calcular multa actualizada
                    var multaActual = await CalcularMulta(prestamo.FechaDevolucionEsperada);
                    prestamo.MontoMulta = multaActual;

                    if (!prestamo.MultaPagada && prestamo.MontoMulta > 0)
                    {
                        return BadRequest($"Debe pagar la multa de ${prestamo.MontoMulta:F2} antes de devolver el libro");
                    }
                }

                prestamo.FechaDevolucionReal = DateTime.Now;
                prestamo.Estado = EstadoPrestamo.Devuelto;

                // Si no tenía multa y se devuelve tarde, calcularla
                if (DateTime.Now > prestamo.FechaDevolucionEsperada && prestamo.MontoMulta == null)
                {
                    prestamo.MontoMulta = await CalcularMulta(prestamo.FechaDevolucionEsperada);
                }

                // Actualizar inventario
                var inventario = await _db.InventarioLibros
                    .FirstOrDefaultAsync(i => i.IdLibro == prestamo.IdLibro);

                if (inventario != null)
                {
                    inventario.CopiasEnPrestamo--;
                    inventario.CopiasDisponibles = inventario.CopiasTotales - inventario.CopiasEnPrestamo - inventario.CopiasReservadas;
                }

                await _db.SaveChangesAsync();

                // Procesar cola de reservas si hay
                await ProcesarColaReservas(prestamo.IdLibro);

                return Ok(new
                {
                    Mensaje = "Libro devuelto exitosamente",
                    MontoMulta = prestamo.MontoMulta,
                    TieneMulta = prestamo.MontoMulta > 0,
                    MultaPagada = prestamo.MultaPagada
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al devolver libro: {ex.Message}");
            }
        }

        // Renovar préstamo
        [HttpPut("Renovar/{idPrestamo}")]
        public async Task<ActionResult> RenovarPrestamo(int idPrestamo)
        {
            try
            {
                var config = await ObtenerConfiguracion();
                var prestamo = await _db.Prestamos.FindAsync(idPrestamo);

                if (prestamo == null)
                    return NotFound("Préstamo no encontrado");

                // Solo se pueden renovar préstamos activos
                if (prestamo.Estado != EstadoPrestamo.Activo)
                    return BadRequest("Solo se pueden renovar préstamos activos. Si está atrasado, debe devolverlo primero.");

                // Verificar límite de renovaciones
                if (prestamo.NumeroRenovaciones >= config.MaxRenovaciones)
                    return BadRequest($"Ya se alcanzó el límite de {config.MaxRenovaciones} renovaciones para este préstamo");

                // Verificar si hay reservas pendientes
                var hayReservas = await _db.Reservas
                    .AnyAsync(r => r.IdLibro == prestamo.IdLibro && r.Estado == EstadoReserva.EnCola);

                if (hayReservas)
                    return BadRequest("No se puede renovar porque hay usuarios en cola esperando este libro");

                // Verificar que no esté muy cerca de la fecha de vencimiento (opcional)
                var diasRestantes = (prestamo.FechaDevolucionEsperada - DateTime.Now).Days;
                if (diasRestantes < 0)
                    return BadRequest("No se puede renovar un préstamo vencido. Debe devolverlo primero.");

                // Renovar: extender la fecha
                var diasARenovar = config.DiasPrestamo;
                prestamo.FechaDevolucionEsperada = prestamo.FechaDevolucionEsperada.AddDays(diasARenovar);
                prestamo.NumeroRenovaciones++;

                // Mantener estado Activo (no cambiar a Renovado para facilitar lógica)
                // Solo incrementar el contador

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Mensaje = "Préstamo renovado exitosamente",
                    NuevaFechaDevolucion = prestamo.FechaDevolucionEsperada,
                    NumeroRenovacion = prestamo.NumeroRenovaciones,
                    RenovacionesRestantes = config.MaxRenovaciones - prestamo.NumeroRenovaciones
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al renovar préstamo: {ex.Message}");
            }
        }

        // Pagar multa
        [HttpPut("PagarMulta/{idPrestamo}")]
        public async Task<ActionResult> PagarMulta(int idPrestamo)
        {
            try
            {
                var prestamo = await _db.Prestamos.FindAsync(idPrestamo);

                if (prestamo == null)
                    return NotFound("Préstamo no encontrado");

                if (prestamo.MontoMulta == null || prestamo.MontoMulta <= 0)
                    return BadRequest("Este préstamo no tiene multas pendientes");

                if (prestamo.MultaPagada)
                    return BadRequest("La multa ya fue pagada");

                prestamo.MultaPagada = true;
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Mensaje = "Multa pagada exitosamente",
                    Monto = prestamo.MontoMulta
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al pagar multa: {ex.Message}");
            }
        }

        // Obtener préstamos de un usuario
        [HttpGet("Usuario/{idUsuario}")]
        public async Task<ActionResult<List<Prestamo_DTO>>> ObtenerPrestamosPorUsuario(int idUsuario)
        {
            try
            {
                var config = await ObtenerConfiguracion();
                var prestamos = await _db.Prestamos
                    .Where(p => p.IdUsuario == idUsuario)
                    .Include(p => p.Libro)
                    .Include(p => p.Usuario)
                    .OrderByDescending(p => p.FechaPrestamo)
                    .ToListAsync();

                var prestamosDto = new List<Prestamo_DTO>();

                foreach (var p in prestamos)
                {
                    // Calcular multa en tiempo real si está atrasado
                    decimal? multaActual = p.MontoMulta;
                    if ((p.Estado == EstadoPrestamo.Activo || p.Estado == EstadoPrestamo.Renovado || p.Estado == EstadoPrestamo.Atrasado) && // <-- Añadir Renovado y Atrasado
                    DateTime.Now > p.FechaDevolucionEsperada)
                    {
                        multaActual = await CalcularMulta(p.FechaDevolucionEsperada);
                        if (p.MontoMulta != multaActual)
                        {
                            p.MontoMulta = multaActual;
                            p.Estado = EstadoPrestamo.Atrasado;
                        }
                    }

                    // Determinar si puede renovar y por qué
                    bool puedeRenovar = false;
                    string motivoNoRenovable = "";

                    if (p.Estado == EstadoPrestamo.Activo)
                    {
                        if (p.NumeroRenovaciones >= config.MaxRenovaciones)
                        {
                            motivoNoRenovable = $"Límite de renovaciones alcanzado ({config.MaxRenovaciones})";
                        }
                        else if (await _db.Reservas.AnyAsync(r => r.IdLibro == p.IdLibro && r.Estado == EstadoReserva.EnCola))
                        {
                            motivoNoRenovable = "Hay usuarios en cola esperando";
                        }
                        else
                        {
                            puedeRenovar = true;
                        }
                    }
                    else if (p.Estado == EstadoPrestamo.Atrasado)
                    {
                        motivoNoRenovable = "El préstamo está atrasado";
                    }
                    else if (p.Estado == EstadoPrestamo.Devuelto)
                    {
                        motivoNoRenovable = "El libro ya fue devuelto";
                    }

                    prestamosDto.Add(new Prestamo_DTO
                    {
                        Id = p.Id,
                        IdUsuario = p.IdUsuario,
                        NombreUsuario = p.Usuario.NombreUsuario,
                        IdLibro = p.IdLibro,
                        NombreLibro = p.Libro.Nombre,
                        UrlPortada = p.Libro.UrlPortada,
                        FechaPrestamo = p.FechaPrestamo,
                        FechaDevolucionEsperada = p.FechaDevolucionEsperada,
                        FechaDevolucionReal = p.FechaDevolucionReal,
                        Estado = p.Estado.ToString(),
                        DiasRestantes = (p.FechaDevolucionEsperada - DateTime.Now).Days,
                        MontoMulta = multaActual,
                        MultaPagada = p.MultaPagada,
                        NumeroRenovaciones = p.NumeroRenovaciones,
                        MaxRenovacionesPermitidas = config.MaxRenovaciones,
                        PuedeRenovar = puedeRenovar,
                        MotivoNoRenovable = motivoNoRenovable
                    });
                }

                await _db.SaveChangesAsync();

                return Ok(prestamosDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener préstamos: {ex.Message}");
            }
        }

        // Obtener todos los préstamos (Admin)
        [HttpGet("Todos")]
        public async Task<ActionResult<List<Prestamo_DTO>>> ObtenerTodosPrestamos()
        {
            try
            {
                var config = await ObtenerConfiguracion();
                var prestamos = await _db.Prestamos
                    .Include(p => p.Libro)
                    .Include(p => p.Usuario)
                    .OrderByDescending(p => p.FechaPrestamo)
                    .ToListAsync();

                var prestamosDto = new List<Prestamo_DTO>();

                foreach (var p in prestamos)
                {
                    // Calcular multa en tiempo real si está atrasado
                    decimal? multaActual = p.MontoMulta;
                    if ((p.Estado == EstadoPrestamo.Activo || p.Estado == EstadoPrestamo.Renovado || p.Estado == EstadoPrestamo.Atrasado) && // <-- Añadir Renovado y Atrasado
    DateTime.Now > p.FechaDevolucionEsperada)
                    {
                        multaActual = await CalcularMulta(p.FechaDevolucionEsperada);
                        if (p.MontoMulta != multaActual)
                        {
                            p.MontoMulta = multaActual;
                            p.Estado = EstadoPrestamo.Atrasado;
                        }
                    }

                    // Determinar si puede renovar
                    bool puedeRenovar = false;
                    string motivoNoRenovable = "";

                    if (p.Estado == EstadoPrestamo.Activo)
                    {
                        if (p.NumeroRenovaciones >= config.MaxRenovaciones)
                        {
                            motivoNoRenovable = $"Límite alcanzado ({p.NumeroRenovaciones}/{config.MaxRenovaciones})";
                        }
                        else if (await _db.Reservas.AnyAsync(r => r.IdLibro == p.IdLibro && r.Estado == EstadoReserva.EnCola))
                        {
                            motivoNoRenovable = "Cola de espera";
                        }
                        else
                        {
                            puedeRenovar = true;
                        }
                    }
                    else if (p.Estado == EstadoPrestamo.Atrasado)
                    {
                        motivoNoRenovable = "Atrasado";
                    }

                    prestamosDto.Add(new Prestamo_DTO
                    {
                        Id = p.Id,
                        IdUsuario = p.IdUsuario,
                        NombreUsuario = p.Usuario.NombreUsuario,
                        IdLibro = p.IdLibro,
                        NombreLibro = p.Libro.Nombre,
                        UrlPortada = p.Libro.UrlPortada,
                        FechaPrestamo = p.FechaPrestamo,
                        FechaDevolucionEsperada = p.FechaDevolucionEsperada,
                        FechaDevolucionReal = p.FechaDevolucionReal,
                        Estado = p.Estado.ToString(),
                        DiasRestantes = (p.FechaDevolucionEsperada - DateTime.Now).Days,
                        MontoMulta = multaActual,
                        MultaPagada = p.MultaPagada,
                        NumeroRenovaciones = p.NumeroRenovaciones,
                        MaxRenovacionesPermitidas = config.MaxRenovaciones,
                        PuedeRenovar = puedeRenovar,
                        MotivoNoRenovable = motivoNoRenovable
                    });
                }

                await _db.SaveChangesAsync();

                return Ok(prestamosDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener préstamos: {ex.Message}");
            }
        }

        // Actualizar estados (tarea programada que debería ejecutarse diariamente)
        [HttpPost("ActualizarEstados")]
        public async Task<ActionResult> ActualizarEstadosPrestamos()
        {
            try
            {
                var prestamosActivos = await _db.Prestamos
                    .Where(p => (p.Estado == EstadoPrestamo.Activo || p.Estado == EstadoPrestamo.Renovado) &&
                               p.FechaDevolucionEsperada < DateTime.Now)
                    .ToListAsync();

                foreach (var prestamo in prestamosActivos)
                {
                    prestamo.Estado = EstadoPrestamo.Atrasado; // 
                    prestamo.MontoMulta = await CalcularMulta(prestamo.FechaDevolucionEsperada); // [cite: 1554]

                    // NUEVO: Enviar notificación de atraso
                    try
                    {
                        var usuario = await _db.Usuarios.FindAsync(prestamo.IdUsuario);
                        var libro = await _db.Libros.FindAsync(prestamo.IdLibro);
                        if (usuario != null && libro != null && prestamo.MontoMulta > 0)
                        {
                            var diasAtraso = (int)Math.Ceiling((DateTime.Now - prestamo.FechaDevolucionEsperada).TotalDays);
                            await _emailService.EnviarNotificacionAtraso(
                                usuario.Email,
                                usuario.NombreUsuario,
                                libro.Nombre,
                                diasAtraso,
                                prestamo.MontoMulta.Value
                            );
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error al enviar email de atraso a {prestamo.IdUsuario}: {ex.Message}");
                    }
                }

                await _db.SaveChangesAsync();

                return Ok($"{prestamosActivos.Count} préstamos actualizados a estado Atrasado");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar estados: {ex.Message}");
            }
        }

        // Método auxiliar para procesar cola de reservas
        private async Task ProcesarColaReservas(int idLibro)
        {
            var inventario = await _db.InventarioLibros.FirstOrDefaultAsync(i => i.IdLibro == idLibro);

            // CRÍTICO: Si no hay inventario registrado o no hay copias disponibles para asignar, salir.
            if (inventario == null || inventario.CopiasDisponibles <= 0)
            {
                return;
            }

            var reservasPendientes = await _db.Reservas
                .Where(r => r.IdLibro == idLibro && r.Estado == EstadoReserva.EnCola)
                .OrderBy(r => r.PosicionCola)
                .ToListAsync();

            if (reservasPendientes.Any())
            {
                var primeraReserva = reservasPendientes.First();
                var config = await ObtenerConfiguracion();

                // 1. ACTUALIZAR ESTADO DE LA RESERVA
                primeraReserva.Estado = EstadoReserva.Disponible;
                primeraReserva.FechaExpiracion = DateTime.Now.AddDays(config.DiasValidezReserva);
                primeraReserva.PosicionCola = 0; // Se sale de la cola activa

                // 2. ACTUALIZAR INVENTARIO (Soluciona el error de "CopiasReservadas <= 0")
                inventario.CopiasReservadas++;
                inventario.CopiasDisponibles--;

                // 3. Actualizar posiciones de la cola restante
                foreach (var reserva in reservasPendientes.Skip(1))
                {
                    reserva.PosicionCola--;
                }

                await _db.SaveChangesAsync(); // Guarda cambios de Reserva e Inventario

                // NUEVO: Enviar Notificación de Reserva Disponible
                try
                {
                    var usuario = await _db.Usuarios.FindAsync(primeraReserva.IdUsuario);
                    var libro = await _db.Libros.FindAsync(idLibro);
                    if (usuario != null && libro != null)
                    {
                        await _emailService.EnviarNotificacionReservaDisponible(
                            usuario.Email,
                            usuario.NombreUsuario,
                            libro.Nombre,
                            primeraReserva.FechaExpiracion
                        );
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al enviar email de reserva disponible (Devolución): {ex.Message}");
                }
            }
        }
    }
}
