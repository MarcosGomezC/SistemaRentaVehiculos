using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Autor_DTO
    {
        public int Id { get; set; }
        [Required(ErrorMessage ="El nombre es obligaio")]
        public string Nombre { get; set; }

        [Required(ErrorMessage ="Biografia es obligatoria")]
        public string UrlBiografia { get; set; } = string.Empty;
        }
}
