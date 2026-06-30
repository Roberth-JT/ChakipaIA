namespace Banco_Alimentos.ViewModels
{
    public class ItemSalidaDetalleVM
    {
        public string NombreAlimento { get; set; }
        public string Categoria { get; set; }

        public decimal PesoUnitarioRegistrado { get; set; }
        public decimal PesoTotalCalculado { get; set; }
    }
}
