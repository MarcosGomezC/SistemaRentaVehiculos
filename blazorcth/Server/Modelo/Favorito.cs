using BlazorCTH.Client.Pages;
using BlazorCTH.Shared.DTOS;

namespace BlazorCTH.Server.Modelo
{
    public class Favorito
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
        public DateTime FechaAgregado { get; set; }
        public Usuario Usuario { get; set; }
        public Libro_DTO Libro { get; set; }
    }
}
