namespace Banco_Alimentos.ViewModels
{
    public class ListadoSalidasVM
    {
        public int Id_Salida { get; set; }
        public DateTime FechaHoraSalida { get; set; }
        public string? ObservacionSalida { get; set; }
        public string NombreUsuario { get; set; } = string.Empty; 
        public decimal Peso { get; set; }
        public string NombreAlimento { get; set; } = string.Empty;
        public string NombreCategoria { get; set; } = string.Empty;
        public int Id_Entre { get; set; }
        public string NombreEmpadronado { get; set; } = string.Empty;
    }
}
