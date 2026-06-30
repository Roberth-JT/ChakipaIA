using DocumentFormat.OpenXml.Drawing;

namespace Banco_Alimentos.Models
{
    public class Entregas
    {
        public int Id_Entre { get; set; }
        public DateTime fecha_Entre { get; set; }
        public int Id_Empadronados { get; set; }
        public virtual Empadronados? Empadronados { get; set; }
        public ICollection<DetalleSalida> DetalleSalidas { get; set; } = new List<DetalleSalida>();
    }
}
