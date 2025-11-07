using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class EstadisticasBiblioteca_DTO
    {
        public int TotalPrestamos { get; set; }
        public int PrestamosActivos { get; set; }
        public int PrestamosAtrasados { get; set; }
        public int TotalReservas { get; set; }
        public int ReservasActivas { get; set; }
        public decimal TotalMultas { get; set; }
        public decimal MultasPendientes { get; set; }
        public int LibrosDisponibles { get; set; }
        public int LibrosEnPrestamo { get; set; }
    }
}