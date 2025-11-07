using System.ComponentModel.DataAnnotations.Schema;

namespace BlazorCTH.Server.Modelo
{
    public class Libro
    {
        public int Id { get; set; }
        public string Nombre { get; set; }

        [Column("IdAutor")]
        public int IdAutor { get; set; }

        public string? UrlPortada { get; set; }

        public string Descripcion { get; set; }

        [ForeignKey(nameof(IdAutor))]
        public Autor? Autor { get; set; }
        public InventarioLibro? Inventario { get; set; }
    }
}
