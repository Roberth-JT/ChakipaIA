using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class InteligenciaChakipaVM
    {
        [Required(ErrorMessage = "Seleccione una fecha para ejecutar la recomendacion.")]
        [DataType(DataType.Date)]
        public DateTime FechaObjetivo { get; set; } = DateTime.Today.AddDays(3);

        public int TotalCategoriasInventario { get; set; }
        public int TotalEntregasHistoricas { get; set; }
        public int TotalJornadasHistoricas { get; set; }
        public List<string> CategoriasSinTablaNutricional { get; set; } = new();
        public ChakipaResultadoVM? Resultado { get; set; }
    }

    public class ChakipaResultadoVM
    {
        public DateTime FechaObjetivo { get; set; }
        public int BeneficiariosEstimados { get; set; }
        public int CapacidadKitsPorInventario { get; set; }
        public bool DemandaCubiertaPorInventario { get; set; }
        public string? CategoriaLimitanteInventario { get; set; }
        public string MetodoPrediccion { get; set; } = string.Empty;
        public int MuestrasHistoricas { get; set; }
        public decimal Mae { get; set; }
        public decimal Rmse { get; set; }
        public decimal R2 { get; set; }
        public string EstadoOptimizacion { get; set; } = string.Empty;
        public decimal PuntajeNutricional { get; set; }
        public List<ChakipaKitItemVM> KitIdeal { get; set; } = new();
        public List<ChakipaKitItemVM> KitFinal { get; set; } = new();
        public List<ChakipaSustitucionVM> Sustituciones { get; set; } = new();
        public List<ChakipaCoberturaNutricionalVM> CoberturaNutricional { get; set; } = new();
        public List<string> Advertencias { get; set; } = new();
    }

    public class ChakipaKitItemVM
    {
        public string Categoria { get; set; } = string.Empty;
        public int? IdAlimento { get; set; }
        public string? NombreAlimento { get; set; }
        public decimal StockKg { get; set; }
        public decimal RequeridoKg { get; set; }
        public bool StockSuficiente { get; set; }
        public bool EsSustituto { get; set; }
        public string? SustituyeA { get; set; }
    }

    public class ChakipaSustitucionVM
    {
        public string CategoriaOriginal { get; set; } = string.Empty;
        public string? CategoriaSustituta { get; set; }
        public decimal StockOriginalKg { get; set; }
        public decimal Similitud { get; set; }
        public string Motivo { get; set; } = string.Empty;
    }

    public class ChakipaCoberturaNutricionalVM
    {
        public string Nutriente { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public decimal Minimo { get; set; }
        public string Unidad { get; set; } = string.Empty;
        public bool Cumple { get; set; }
    }

    public class RecomendacionSalidaVM
    {
        public DateTime FechaSalida { get; set; }
        public List<ItemSalidaRecomendadaVM> Items { get; set; } = new();
    }

    public class ItemSalidaRecomendadaVM
    {
        public int IdAlimento { get; set; }
        public decimal Peso { get; set; } = 1m;
    }
}
