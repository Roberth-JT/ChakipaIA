namespace Banco_Alimentos.Models
{
    public class SalidaAlimento
    {
        public int Id_Salida { get; set; }
        public DateTime FechaHora { get; set; }
        public string? Observacion { get; set; }

        public int Id_Cuenta { get; set; }
        public Cuenta? Cuenta { get; set; }

        public ICollection<DetalleSalida>? DetalleSalidas { get; set; }
    }
}
