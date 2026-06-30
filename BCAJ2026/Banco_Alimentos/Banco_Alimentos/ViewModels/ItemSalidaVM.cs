using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class ItemSalidaVM
    {
        public int? Id_Alimento { get; set; }

        public string NombreAlimento { get; set; } = string.Empty;
        public string NombreCategoria { get; set; } = string.Empty;
        public int ID_Categoria { get; set; }

        [Required(ErrorMessage = "El Peso es obligatorio.")]
        [Range(0.01, 99999.99, ErrorMessage = "El peso debe ser positivo.")]
        public decimal Peso { get; set; }

        public IEnumerable<SelectListItem>? CategoriasDisponibles { get; set; }
        public IEnumerable<SelectListItem>? AlimentosDisponibles { get; set; }
    }
}
