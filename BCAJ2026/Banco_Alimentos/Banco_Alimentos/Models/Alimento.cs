using Microsoft.EntityFrameworkCore;

namespace Banco_Alimentos.Models
{
    public class Alimento
    {
        public int Id_Alimento { get; set; }
        public string NombreAlimento { get; set; }

        [Precision(18, 2)]
        public decimal Peso { get; set; }  // Total kg en inventario

        public DateTime Vencimiento { get; set; }

        public int Unidad { get; set; }  // Número de unidades (paquetes/items)

        [Precision(18, 2)]
        public decimal Calorias { get; set; }  // Calorías por unidad individual

        public bool EsInventario { get; set; }  // true = item del inventario oficial

        public ICollection<DetalleSalida>? DetalleSalidas { get; set; }

        public int ID_Categoria { get; set; }
        public Categorias? CategoriasAli { get; set; }
    }
}
    