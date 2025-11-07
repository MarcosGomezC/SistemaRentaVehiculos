namespace BlazorCTH.Server.Modelo
{
    public class LibroEtiqueta
    {
        public int IdLibro { get; set; }
        public int IdEtiqueta { get; set; }
        public Libro Libro { get; set; }
        public Etiqueta Etiqueta { get; set; }
    }
}