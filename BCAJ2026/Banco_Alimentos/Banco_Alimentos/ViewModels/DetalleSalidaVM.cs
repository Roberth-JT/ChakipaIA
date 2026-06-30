namespace Banco_Alimentos.ViewModels
{
    public class DetalleSalidaVM
    {
        public int Id_Salida { get; set; }
        public DateTime FechaHora { get; set; }
        public string Observacion { get; set; }
        public int TotalJefesFamilia { get; set; }
        public int TotalPersonasServidas { get; set; }
        public decimal PesoTotalGeneral { get; set; }
        public List<ItemSalidaDetalleVM> ItemsAgregados { get; set; }
    }
}
