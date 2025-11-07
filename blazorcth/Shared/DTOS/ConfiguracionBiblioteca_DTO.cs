using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class ConfiguracionBiblioteca_DTO
    {
        public int Id { get; set; }
        public int DiasPrestamo { get; set; }
        public int MaxLibrosPorUsuario { get; set; }
        public decimal MultaPorDia { get; set; }
        public int DiasValidezReserva { get; set; }
        public int MaxRenovaciones { get; set; }
        public bool PermitirReservas { get; set; }
    }
}