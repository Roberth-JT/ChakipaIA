using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class InventarioAlimentoVM
    {
        public int Id_Alimento { get; set; }

        [Required(ErrorMessage = "El nombre del alimento es obligatorio.")]
        [MaxLength(50, ErrorMessage = "Máximo 50 caracteres.")]
        [Display(Name = "Nombre del Alimento")]
        public string NombreAlimento { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha de vencimiento es obligatoria.")]
        [Display(Name = "Fecha de Vencimiento")]
        public DateTime FechaVencimiento { get; set; } = DateTime.Today.AddDays(30);

        [Required(ErrorMessage = "La cantidad de unidades es obligatoria.")]
        [Range(1, 99999, ErrorMessage = "Debe ser al menos 1 unidad.")]
        [Display(Name = "Unidades")]
        public int Unidad { get; set; }

        [Required(ErrorMessage = "La cantidad en kg es obligatoria.")]
        [Range(0.01, 999999.99, ErrorMessage = "El peso debe ser mayor a 0.")]
        [Display(Name = "Cantidad Total (kg)")]
        public decimal CantidadKg { get; set; }

        [Required(ErrorMessage = "Las calorías son obligatorias.")]
        [Range(0, 99999, ErrorMessage = "Valor de calorías inválido.")]
        [Display(Name = "Calorías (por unidad)")]
        public decimal Calorias { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una categoría.")]
        [Display(Name = "Categoría")]
        public int ID_Categoria { get; set; }

        public IEnumerable<SelectListItem>? CategoriasDisponibles { get; set; }
    }
}
