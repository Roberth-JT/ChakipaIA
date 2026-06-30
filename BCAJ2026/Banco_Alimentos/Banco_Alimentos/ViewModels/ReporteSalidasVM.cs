namespace Banco_Alimentos.ViewModels
{
    public class ReporteSalidasVM
    {
        public int Id_Salida { get; set; }
        public DateTime FechaHora { get; set; }
        public string Observacion { get; set; }
        public int TotalItems { get; set; }
    }
}
