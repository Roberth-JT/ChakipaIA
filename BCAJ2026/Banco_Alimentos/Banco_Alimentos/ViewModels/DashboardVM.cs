namespace Banco_Alimentos.ViewModels
{
    public class DashboardVM
    {
        public int TotalJefesRegistrados { get; set; }
        public int TotalFamiliares { get; set; }
        public int KitsEntregadosEsteMes { get; set; }
        public int KitsEntregadosEsteAnio { get; set; }
        public int TotalCategoriasProveedores { get; set; }
        public bool MostrarAlertaFinAnio { get; set; }
        public int DiasParaNuevoAnio { get; set; }

        public class MetricaTemporal
        {
            public string Etiqueta { get; set; } 
            public int Valor { get; set; }      
            public decimal PesoTotal { get; set; }
        }

        public List<MetricaTemporal> KitsPorMes { get; set; } = new List<MetricaTemporal>();
        public List<MetricaTemporal> KitsPorAnio { get; set; } = new List<MetricaTemporal>();
        public List<MetricaTemporal> PesoPorMes { get; set; } = new List<MetricaTemporal>();
        public List<MetricaTemporal> PesoPorAnio { get; set; } = new List<MetricaTemporal>();
        public List<MetricaTemporal> JefesRecibieronPorMes { get; set; } = new List<MetricaTemporal>();
    }
}
