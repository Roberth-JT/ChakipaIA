using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Banco_Alimentos.Models
{
    public class DetalleSalida
    {
        public int Id_DetalleSalida { get; set; }

        public int Id_Salida { get; set; }
        public SalidaAlimento? SalidaAlimento { get; set; }
        public int Id_Alimento { get; set; }
        public Alimento? Alimento { get; set; }

        [Precision(18, 2)]
        public decimal Peso { get; set; }
        public int Id_Entre { get; set; }
        public Entregas? Entrega { get; set; }

    }
}
