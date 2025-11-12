using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Prestamo_DTO
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public int IdLibro { get; set; }
        public string NombreLibro { get; set; }
        public string UrlPortada { get; set; }
        public DateTime FechaPrestamo { get; set; }
        public DateTime FechaDevolucionEsperada { get; set; }
        public DateTime? FechaDevolucionReal { get; set; }
        public string Estado { get; set; }
        public int DiasRestantes { get; set; }
        public decimal? MontoMulta { get; set; }
        public bool MultaPagada { get; set; }
        public bool PuedeRenovar { get; set; }
    }

    public class CrearPrestamo_DTO
    {
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
    }
    // ResponseDevolucionDTO.cs (nuevo archivo)
    public class ResponseDevolucionDTO
    {
        public string Mensaje { get; set; }
        public decimal? MontoMulta { get; set; }
    }
}