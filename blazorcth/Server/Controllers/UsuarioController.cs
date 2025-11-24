using BlazorCTH.Server.Modelo;
using BlazorCTH.Server.Services;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Por defecto todas las acciones requieren autenticación
    public class UsuarioController : ControllerBase
    {
        private readonly Contexto _db;
        private readonly IPasswordHashService _passwordService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _config;
        private readonly IMemoryCache _cache;

        // Configuración de seguridad para login
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(1);

        public UsuarioController(Contexto db, IPasswordHashService passwordService, IEmailService emailService, IConfiguration config, IMemoryCache cache)
        {
            _db = db;
            _passwordService = passwordService;                 
            _emailService = emailService;
            _config = config;
            _cache = cache;
        }

        [HttpPost("Registrar")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse_DTO>> Registrar(RegistrarUsuario_DTO dto)
        {
            try
            {
                // Verificar si el usuario ya existe
                var usuarioExiste = await _db.Usuarios
                    .AnyAsync(u => u.NombreUsuario == dto.NombreUsuario || u.Email == dto.Email);

                if (usuarioExiste)
                {
                    return BadRequest(new LoginResponse_DTO
                    {
                        Success = false,
                        Message = "El usuario o email ya está registrado"
                    });
                }

                // Crear nuevo usuario con contraseña hasheada
                var nuevoUsuario = new Usuario
                {
                    Nombre = dto.Nombre,
                    Apellido = dto.Apellido,
                    NombreUsuario = dto.NombreUsuario,
                    Email = dto.Email,
                    PasswordHash = _passwordService.HashPassword(dto.Password),
                    Rol = dto.Rol,
                    FechaCreacion = DateTime.Now,
                    Activo = true
                };

                _db.Usuarios.Add(nuevoUsuario);
                await _db.SaveChangesAsync();

                // NUEVO: Enviar email de bienvenida
                try
                {
                    await _emailService.EnviarCorreoBienvenida(nuevoUsuario.Email, nuevoUsuario.NombreUsuario);
                }
                catch (Exception emailEx)
                {
                    // Log pero no fallar el registro si el email falla
                    Console.WriteLine($"Error al enviar email de bienvenida: {emailEx.Message}");
                }

                var usuarioDTO = new Usuario_DTO
                {
                    Id = nuevoUsuario.Id,
                    Nombre = nuevoUsuario.Nombre,
                    Apellido = nuevoUsuario.Apellido,
                    NombreUsuario = nuevoUsuario.NombreUsuario,
                    Email = nuevoUsuario.Email,
                    Rol = nuevoUsuario.Rol,
                    FechaCreacion = nuevoUsuario.FechaCreacion,
                    Activo = nuevoUsuario.Activo
                };

                return Ok(new LoginResponse_DTO
                {
                    Success = true,
                    Message = "Usuario registrado exitosamente",
                    Usuario = usuarioDTO
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new LoginResponse_DTO
                {
                    Success = false,
                    Message = $"Error al registrar usuario: {ex.Message}"
                });
            }
        }

        [HttpPost("Login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginUsuario_DTO dto)
        {
            try
            {
                if (dto == null || string.IsNullOrWhiteSpace(dto.NombreUsuario))
                {
                    return BadRequest(new LoginResponse_DTO { Success = false, Message = "El nombre de usuario es requerido." });
                }

                var usernameKey = dto.NombreUsuario.Trim().ToLowerInvariant();
                var attemptsKey = $"login_attempts:{usernameKey}";
                var lockoutKey = $"login_lockout:{usernameKey}";

                // Verificar bloqueo por usuario
                if (_cache.TryGetValue<DateTimeOffset>(lockoutKey, out var lockoutEnd) && lockoutEnd > DateTimeOffset.UtcNow)
                {
                    var minutesLeft = Math.Ceiling((lockoutEnd - DateTimeOffset.UtcNow).TotalMinutes);
                    return StatusCode(429, $"Cuenta bloqueada temporalmente. Intenta nuevamente en {minutesLeft} minutos.");
                }

                var usuario = await _db.Usuarios
                    .FirstOrDefaultAsync(u => u.NombreUsuario == dto.NombreUsuario && u.Activo);

                // Si usuario no existe o contraseña incorrecta
                if (usuario == null || !_passwordService.VerifyPassword(dto.Password, usuario?.PasswordHash))
                {
                    var attempts = _cache.Get<int?>(attemptsKey) ?? 0;
                    attempts++;

                    _cache.Set(attemptsKey, attempts, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = LockoutDuration
                    });

                    if (attempts >= MaxFailedAttempts)
                    {
                        var newLockoutEnd = DateTimeOffset.UtcNow.Add(LockoutDuration);
                        _cache.Set(lockoutKey, newLockoutEnd, new MemoryCacheEntryOptions
                        {
                            AbsoluteExpiration = newLockoutEnd
                        });

                        _cache.Remove(attemptsKey);

                        return StatusCode(429, $"Demasiados intentos. La cuenta está bloqueada por {LockoutDuration.TotalMinutes} minutos.");
                    }

                    var remaining = MaxFailedAttempts - attempts;

                    return StatusCode(401, $"Usuario o contraseña incorrectos. Te quedan {remaining} intentos.");
                }
                _cache.Remove(attemptsKey);
                _cache.Remove(lockoutKey);

                var usuarioDTO = new Usuario_DTO
                {
                    Id = usuario.Id,
                    Nombre = usuario.Nombre,
                    Apellido = usuario.Apellido,
                    NombreUsuario = usuario.NombreUsuario,
                    Email = usuario.Email,
                    Rol = usuario.Rol,
                    FechaCreacion = usuario.FechaCreacion,
                    Activo = usuario.Activo
                };

                var jwtKey = _config["Jwt:Key"];
                if (string.IsNullOrWhiteSpace(jwtKey))
                    return StatusCode(500, "Configuración Jwt:Key ausente en el servidor.");

                var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
                if (keyBytes.Length < 32)
                    return StatusCode(500, "Jwt:Key demasiado corta.");

                var key = new SymmetricSecurityKey(keyBytes);
                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.NombreUsuario),
            new Claim(ClaimTypes.Role, usuario.Rol ?? string.Empty)
        };

                var token = new JwtSecurityToken(
                    issuer: _config["Jwt:Issuer"],
                    audience: _config["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddHours(8),
                    signingCredentials: creds
                );

                var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
                return Ok(new LoginResponse_DTO
                {
                    Success = true,
                    Message = "Login exitoso",
                    Usuario = usuarioDTO,
                    Token = tokenString
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al iniciar sesión: {ex.Message}");
            }
        }

        [HttpGet("GetUsuarios")]
        public async Task<ActionResult<List<Usuario_DTO>>> GetUsuarios()
        {
            try
            {
                var usuarios = await _db.Usuarios
                    .Select(u => new Usuario_DTO
                    {
                        Id = u.Id,
                        Nombre = u.Nombre,
                        Apellido = u.Apellido,
                        NombreUsuario = u.NombreUsuario,
                        Email = u.Email,
                        Rol = u.Rol,
                        FechaCreacion = u.FechaCreacion,
                        Activo = u.Activo
                    })
                    .ToListAsync();

                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener usuarios: {ex.Message}");
            }
        }

        [HttpGet("GetUsuario/{id}")]
        public async Task<ActionResult<Usuario_DTO>> GetUsuario(int id)
        {
            try
            {
                var usuario = await _db.Usuarios
                    .Where(u => u.Id == id)
                    .Select(u => new Usuario_DTO
                    {
                        Id = u.Id,
                        Nombre = u.Nombre,
                        Apellido = u.Apellido,
                        NombreUsuario = u.NombreUsuario,
                        Email = u.Email,
                        Rol = u.Rol,
                        FechaCreacion = u.FechaCreacion,
                        Activo = u.Activo
                    })
                    .FirstOrDefaultAsync();

                if (usuario == null)
                {
                    return NotFound($"Usuario con ID {id} no encontrado");
                }

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener usuario: {ex.Message}");
            }
        }

        [HttpPut("ToggleEstado/{id}")]
        public async Task<ActionResult> ToggleEstado(int id)
        {
            try
            {
                var usuario = await _db.Usuarios.FindAsync(id);
                if (usuario == null)
                {
                    return NotFound("Usuario no encontrado.");
                }

                usuario.Activo = !usuario.Activo;

                _db.Usuarios.Update(usuario);
                await _db.SaveChangesAsync();

                return Ok(usuario.Activo);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al cambiar el estado del usuario: {ex.Message}");
            }
        }

        [HttpGet("GetUsuariosPorRol/{rol}")]
        public async Task<ActionResult<List<Usuario_DTO>>> GetUsuariosPorRol(string rol)
        {
            try
            {
                var usuarios = await _db.Usuarios
                    .Where(u => u.Rol.ToLower() == rol.ToLower())
                    .Select(u => new Usuario_DTO
                    {
                        Id = u.Id,
                        Nombre = u.Nombre,
                        Apellido = u.Apellido,
                        NombreUsuario = u.NombreUsuario,
                        Email = u.Email,
                        Rol = u.Rol,
                        FechaCreacion = u.FechaCreacion,
                        Activo = u.Activo
                    })
                    .ToListAsync();

                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener usuarios por rol: {ex.Message}");
            }
        }

        [HttpDelete("Borrar/{id}")]
        public async Task<ActionResult> BorrarUsuario(int id)
        {
            try
            {
                var usuario = await _db.Usuarios.FindAsync(id);
                if (usuario == null)
                {
                    return NotFound("Usuario no encontrado");
                }

                _db.Usuarios.Remove(usuario);
                await _db.SaveChangesAsync();

                return Ok("Usuario eliminado correctamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar usuario: {ex.Message}");
            }
        }

        [HttpGet("BuscarUsuario/{busqueda}")]
        public async Task<List<Usuario_DTO>> GetUsuarioId(string busqueda)
        {
            var usuario = await _db.Usuarios
                .Where(u => u.NombreUsuario.Contains(busqueda) || u.Email.Contains(busqueda))
                .Select(u => new Usuario_DTO
                {
                    Id = u.Id,
                    Nombre = u.Nombre,
                    Apellido = u.Apellido,
                    NombreUsuario = u.NombreUsuario,
                    Email = u.Email,
                    Rol = u.Rol,
                    FechaCreacion = u.FechaCreacion,
                    Activo = u.Activo
                })
                .ToListAsync();

            return usuario;
        }
    }
}