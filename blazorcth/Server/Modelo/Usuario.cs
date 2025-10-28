namespace BlazorCTH.Server.Modelo
{
    public class Usuario
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Rol { get; set; } // "Admin", "Empleado", "Cliente"
        public DateTime FechaCreacion { get; set; }
        public bool Activo { get; set; } = true;
    }
}
