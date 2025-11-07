using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    [NotMapped]
    public class InventarioLibro_DTO
    {
        public int Id { get; set; }
        public int IdLibro { get; set; }
        // Cambio: permitir null para que la validación no requiera este campo al crear
        public string? NombreLibro { get; set; }
        public int CopiasDisponibles { get; set; }
        public int CopiasTotales { get; set; }
        public int CopiasEnPrestamo { get; set; }
        public int CopiasReservadas { get; set; }
        public bool Disponible => CopiasDisponibles > 0;
    }
}

