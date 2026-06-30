namespace Banco_Alimentos.ViewModels
{
    public class ReporteKitsAgregadoVM
    {
        public string Categoria { get; set; }
        public string Alimento { get; set; }
        public decimal PesoPorUnidad { get; set; }
        public decimal PesoTotalConsolidado { get; set; }
        public int TotalJefesFamilia { get; set; }
        public int TotalFamiliaresAyudados { get; set; }



    }

}
