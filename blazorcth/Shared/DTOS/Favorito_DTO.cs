using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorCTH.Shared.DTOS
{
    public class Favorito_DTO
    {
        public int Id { get; set; }
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
        public DateTime FechaAgregado { get; set; }
        public Libro_DTO Libro { get; set; }

    }
    public class AgregarFavorito_DTO
    {
        public int IdUsuario { get; set; }
        public int IdLibro { get; set; }
    }

    public class  FavoritoResponse_DTO
    {
        public bool Succes { get; set; }
        public string Message { get; set; }
        public Favorito_DTO Favoritos { get; set; }
    }
}
