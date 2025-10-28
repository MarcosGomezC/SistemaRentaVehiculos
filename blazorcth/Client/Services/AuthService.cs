using BlazorCTH.Shared.DTOS;
using System.Net.Http.Json;

namespace BlazorCTH.Client.Services
{
    public interface IAuthService
    {
        Usuario_DTO UsuarioActual { get; }
        bool EstaAutenticado { get; }
        event Action OnCambioAutenticacion;

        Task<LoginResponse_DTO> Login(LoginUsuario_DTO loginDTO);
        Task<LoginResponse_DTO> Registrar(RegistrarUsuario_DTO registroDTO);
        Task Logout();
        bool TieneRol(string rol);
        bool EsAdmin();
        bool EsEmpleado();
    }

    public class AuthService : IAuthService
    {
        private readonly HttpClient _http;
        private Usuario_DTO _usuarioActual;

        public Usuario_DTO UsuarioActual => _usuarioActual;
        public bool EstaAutenticado => _usuarioActual != null;

        public event Action OnCambioAutenticacion;

        public AuthService(HttpClient http)
        {
            _http = http;
        }

        public async Task<LoginResponse_DTO> Login(LoginUsuario_DTO loginDTO)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/usuario/Login", loginDTO);
                var resultado = await response.Content.ReadFromJsonAsync<LoginResponse_DTO>();

                if (resultado.Success)
                {
                    _usuarioActual = resultado.Usuario;
                    NotificarCambioAutenticacion();
                }

                return resultado;
            }
            catch (Exception ex)
            {
                return new LoginResponse_DTO
                {
                    Success = false,
                    Message = $"Error de conexión: {ex.Message}"
                };
            }
        }

        public async Task<LoginResponse_DTO> Registrar(RegistrarUsuario_DTO registroDTO)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/usuario/Registrar", registroDTO);
                var resultado = await response.Content.ReadFromJsonAsync<LoginResponse_DTO>();

                if (resultado.Success)
                {
                    _usuarioActual = resultado.Usuario;
                    NotificarCambioAutenticacion();
                }

                return resultado;
            }
            catch (Exception ex)
            {
                return new LoginResponse_DTO
                {
                    Success = false,
                    Message = $"Error de conexión: {ex.Message}"
                };
            }
        }

        public Task Logout()
        {
            _usuarioActual = null;
            NotificarCambioAutenticacion();
            return Task.CompletedTask;
        }

        public bool TieneRol(string rol)
        {
            return EstaAutenticado && _usuarioActual.Rol.Equals(rol, StringComparison.OrdinalIgnoreCase);
        }

        public bool EsAdmin()
        {
            return TieneRol("Admin");
        }

        public bool EsEmpleado()
        {
            return TieneRol("Empleado") || EsAdmin();
        }

        private void NotificarCambioAutenticacion()
        {
            OnCambioAutenticacion?.Invoke();
        }
    }
}