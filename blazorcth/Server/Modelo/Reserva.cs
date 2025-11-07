namespace BlazorCTH.Server.Modelo
{
    public class Reserva
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
        public DateTime FechaReserva { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public EstadoReserva Estado { get; set; }
        public int PosicionCola { get; set; }

        // Navegación
        public Usuario Usuario { get; set; }
        public Libro Libro { get; set; }
    }

    public enum EstadoReserva
    {
        EnCola = 1,
        Disponible = 2,
        Recogido = 3,
        Expirado = 4,
        Cancelado = 5
    }
}
