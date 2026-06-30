using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class EditarSalidaVM
    {
        [Required]
        public int Id_Salida { get; set; }

        public DateTime FechaSalida { get; set; }

        public string? ObservacionSalida { get; set; }

        [Required(ErrorMessage = "Debe mantener al menos un alimento en la salida.")]
        public List<ItemSalidaVM> Items { get; set; } = new();
    }
}
