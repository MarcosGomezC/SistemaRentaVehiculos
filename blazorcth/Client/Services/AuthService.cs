using BlazorCTH.Shared.DTOS;
using System.Net.Http.Json;
using System.Net.Http.Headers;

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
        private string _token;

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

                if (!response.IsSuccessStatusCode)
                {
                    var text = await response.Content.ReadAsStringAsync();
                    var message = string.IsNullOrWhiteSpace(text) ? $"Error: {response.StatusCode}" : text;
                    return new LoginResponse_DTO { Success = false, Message = message };
                }

                var resultado = await response.Content.ReadFromJsonAsync<LoginResponse_DTO>();

                if (resultado != null && resultado.Success)
                {
                    _usuarioActual = resultado.Usuario;
                    _token = resultado.Token;

                    // Adjuntar token a HttpClient para llamadas futuras
                    if (!string.IsNullOrEmpty(_token))
                    {
                        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                    }

                    NotificarCambioAutenticacion();
                }

                return resultado ?? new LoginResponse_DTO { Success = false, Message = "Respuesta inválida del servidor" };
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

                if (!response.IsSuccessStatusCode)
                {
                    var text = await response.Content.ReadAsStringAsync();
                    var message = string.IsNullOrWhiteSpace(text) ? $"Error: {response.StatusCode}" : text;
                    return new LoginResponse_DTO { Success = false, Message = message };
                }

                var resultado = await response.Content.ReadFromJsonAsync<LoginResponse_DTO>();

                if (resultado != null && resultado.Success)
                {
                    _usuarioActual = resultado.Usuario;
                    // Si el registro devuelve token en el futuro, se puede setear aquí
                    NotificarCambioAutenticacion();
                }

                return resultado ?? new LoginResponse_DTO { Success = false, Message = "Respuesta inválida del servidor" };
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
            _token = null;
            _http.DefaultRequestHeaders.Authorization = null;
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