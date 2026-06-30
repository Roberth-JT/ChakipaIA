namespace Banco_Alimentos.ViewModels
{
    public class InventarioListadoVM
    {
        public int Id_Alimento { get; set; }
        public string NombreAlimento { get; set; } = string.Empty;
        public DateTime FechaVencimiento { get; set; }
        public int Unidad { get; set; }
        public decimal CantidadKgTotal { get; set; }
        public decimal CantidadKgUsada { get; set; }
        public decimal CantidadKgDisponible { get; set; }
        public decimal Calorias { get; set; }
        public string NombreCategoria { get; set; } = string.Empty;
        public bool PorVencer { get; set; }   // vence en los próximos 5 días
        public bool Vencido { get; set; }      // ya venció
    }
}
