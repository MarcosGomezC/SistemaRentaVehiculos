using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    [NotMapped]
    public class Etiqueta_DTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Color { get; set; }
    }
}
