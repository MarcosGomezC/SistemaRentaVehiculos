using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public partial class Libro_DTO
    {
        public int Id { get; set; }
        [Required(ErrorMessage ="Nombre Obligatorio-_-")]
        public string Nombre { get; set; }
        [Required(ErrorMessage ="Id Autor Obligatorio-_-")]
        public int IdAutor { get; set; } = 0;
        public string NombreAutor { get; set; } = string.Empty;
        [Required(ErrorMessage ="Url Obligatoria")]
        public string UrlPortada { get; set; } = string.Empty;
        public bool Seleccionado { get; set; } = false;

        [Required(ErrorMessage ="Descripcion Obligatoria-_-")]
        public string Descripcion { get; set; } = string.Empty;

        public List<Categoria_DTO> Categorias { get; set; } = new();
        public List<Genero_DTO> Generos { get; set; } = new();
        public List<Etiqueta_DTO> Etiquetas { get; set; } = new();

        // <-- hacer nullable para que no sea obligatorio al crear/importar
        public InventarioLibro_DTO? Inventario { get; set; }

        public bool EstaDisponible { get; set; }
        public int CopiasDisponibles { get; set; }
        public bool TieneColaEspera { get; set; }
        public int PersonasEnCola { get; set; }
    }
}
