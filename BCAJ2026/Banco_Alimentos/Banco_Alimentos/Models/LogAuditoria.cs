namespace Banco_Alimentos.Models
{
    public class LogAuditoria
    {
        public int Id_LogAuditoria { get; set; }
        public DateTime FechaHora { get; set; }
        public int? Id_Cuenta { get; set; }
        public string? DniUsuario { get; set; }
        public string? NombreUsuario { get; set; }
        public string Modulo { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? Entidad { get; set; }
        public int? EntidadId { get; set; }
        public string? DireccionIp { get; set; }
        public string? Navegador { get; set; }

        public Cuenta? Cuenta { get; set; }
    }
}
