namespace BlazorCTH.Server.Modelo
{
    public class Prestamo
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
        public DateTime FechaPrestamo { get; set; }
        public DateTime FechaDevolucionEsperada { get; set; }
        public DateTime? FechaDevolucionReal { get; set; }
        public EstadoPrestamo Estado { get; set; }
        public decimal? MontoMulta { get; set; }
        public bool MultaPagada { get; set; }
        public int NumeroRenovaciones { get; set; } = 0;

        // Navegación
        public Usuario Usuario { get; set; }
        public Libro Libro { get; set; }
    }
    public enum EstadoPrestamo
    {
        Activo = 1,
        Devuelto = 2,
        Atrasado = 3,
        Renovado = 4
    }
}