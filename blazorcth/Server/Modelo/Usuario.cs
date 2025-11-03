namespace BlazorCTH.Server.Modelo
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string NombreUsuario { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Rol { get; set; } 
        public DateTime FechaCreacion { get; set; }
        public bool Activo { get; set; } = true;
    }
}
