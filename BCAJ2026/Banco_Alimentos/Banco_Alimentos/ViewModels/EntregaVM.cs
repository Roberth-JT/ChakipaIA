using Banco_Alimentos.Models;
using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class EntregaVM
    {
        [Display(Name = "DNI o Identificación")]
        public string DniBusqueda { get; set; } = string.Empty;

        public string ApellidoBusqueda { get; set; } = string.Empty;
        public Empadronados? Empadronado { get; set; }

        [Display(Name = "Fecha de Última Entrega")]
        public DateTime? UltimaEntrega { get; set; }

        public bool PuedeRecibir { get; set; }
        public string MensajeValidacion { get; set; } = string.Empty;
        public IEnumerable<Banco_Alimentos.Models.Empadronados> ListaEmpadronados { get; set; }

        public List<BeneficiarioEstadoVM>? ListaBeneficiariosConEstado { get; set; }
    }
}
