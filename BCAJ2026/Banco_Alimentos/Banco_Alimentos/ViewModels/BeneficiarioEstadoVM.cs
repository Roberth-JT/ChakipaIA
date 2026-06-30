namespace Banco_Alimentos.ViewModels
{
    public class BeneficiarioEstadoVM
    {
        public int Id_Empadronado { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string DNI { get; set; } = string.Empty;
        public int CantidadPersonas { get; set; }
        public DateTime? UltimaEntrega { get; set; }
        public bool PuedeRecibir { get; set; }
    }
}
