namespace BlazorCTH.Server.Modelo
{
    public class LibroGenero
    {
        public int IdLibro { get; set; }
        public int IdGenero { get; set; }
        public Libro Libro { get; set; }
        public Genero Genero { get; set; }
    }
}