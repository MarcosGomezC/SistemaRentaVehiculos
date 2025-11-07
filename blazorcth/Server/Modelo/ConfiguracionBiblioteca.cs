namespace BlazorCTH.Server.Modelo
{
    public class ConfiguracionBiblioteca
    {
        public int Id { get; set; }
        public int DiasPrestamo { get; set; } = 14;
        public int MaxLibrosPorUsuario { get; set; } = 3;
        public decimal MultaPorDia { get; set; } = 2.00m;
        public int DiasValidezReserva { get; set; } = 3;
        public int MaxRenovaciones { get; set; } = 2;
        public bool PermitirReservas { get; set; } = true;
    }
}