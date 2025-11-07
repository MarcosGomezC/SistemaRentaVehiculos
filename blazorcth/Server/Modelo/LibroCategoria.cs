namespace BlazorCTH.Server.Modelo
{
    public class LibroCategoria
    {
        public int IdLibro { get; set; }
        public int IdCategoria { get; set; }
        public Libro Libro { get; set; }
        public Categoria Categoria { get; set; }
    }
}