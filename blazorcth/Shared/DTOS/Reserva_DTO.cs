using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Reserva_DTO
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public int IdLibro { get; set; }
        public string NombreLibro { get; set; }
        public string UrlPortada { get; set; }
        public DateTime FechaReserva { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public string Estado { get; set; }
        public int PosicionCola { get; set; }
        public bool PuedeRecoger { get; set; }
    }

    public class CrearReserva_DTO
    {
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
    }
}
