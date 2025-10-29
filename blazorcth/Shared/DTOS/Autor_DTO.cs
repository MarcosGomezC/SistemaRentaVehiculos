using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Autor_DTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string UrlBiografia { get; set; } = string.Empty;
        }
}
