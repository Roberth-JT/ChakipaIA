using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class RegistroSalidaCompletaVM
    {
        [Required(ErrorMessage = "La fecha de salida es obligatoria.")]
        [DataType(DataType.DateTime)]
        public DateTime FechaSalida { get; set; } = DateTime.Now;

        public string? ObservacionSalida { get; set; }
        [Required(ErrorMessage = "Debe agregar al menos un ítem de alimento.")]
        public List<ItemSalidaVM> Items { get; set; } = new List<ItemSalidaVM>();
        public IEnumerable<SelectListItem>? EntregasDisponibles { get; set; }
    }
}
