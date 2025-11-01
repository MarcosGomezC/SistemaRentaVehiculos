using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Libro_DTO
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
    }
}
