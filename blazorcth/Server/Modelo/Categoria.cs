namespace BlazorCTH.Server.Modelo
{
    public class Categoria
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public string Color { get; set; } // Para UI (ej: "#FF5733")
    }
}
