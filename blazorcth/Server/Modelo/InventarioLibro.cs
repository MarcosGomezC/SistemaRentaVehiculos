namespace BlazorCTH.Server.Modelo
{
    public class InventarioLibro
    {
        public int Id { get; set; }
        public int IdLibro { get; set; }
        public int CopiasDisponibles { get; set; }
        public int CopiasTotales { get; set; }
        public int CopiasEnPrestamo { get; set; }
        public int CopiasReservadas { get; set; }

        public Libro Libro { get; set; }
    }
}