using BlazorCTH.Server.Modelo;
using BlazorCTH.Server.Services;
using BlazorCTH.Shared.DTOS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.DAL;
using server.Services;

namespace BlazorCTH.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly Contexto _db;
        private readonly IPasswordHashService _passwordService;
        private readonly IEmailService _emailService;

        public UsuarioController(Contexto db, IPasswordHashService passwordService, IEmailService emailService)
        {
            _db = db;
            _passwordService = passwordService;
            _emailService = emailService;
        }

        [HttpPost("Registrar")]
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
        public async Task<ActionResult<LoginResponse_DTO>> Login(LoginUsuario_DTO dto)
        {
            try
            {
                var usuario = await _db.Usuarios
                    .FirstOrDefaultAsync(u => u.NombreUsuario == dto.NombreUsuario && u.Activo);

                if (usuario == null)
                {
                    return Unauthorized(new LoginResponse_DTO
                    {
                        Success = false,
                        Message = "Usuario o contraseña incorrectos"
                    });
                }

                // Verificar contraseña
                if (!_passwordService.VerifyPassword(dto.Password, usuario.PasswordHash))
                {
                    return Unauthorized(new LoginResponse_DTO
                    {
                        Success = false,
                        Message = "Usuario o contraseña incorrectos"
                    });
                }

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

                return Ok(new LoginResponse_DTO
                {
                    Success = true,
                    Message = "Login exitoso",
                    Usuario = usuarioDTO
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new LoginResponse_DTO
                {
                    Success = false,
                    Message = $"Error al iniciar sesión: {ex.Message}"
                });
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