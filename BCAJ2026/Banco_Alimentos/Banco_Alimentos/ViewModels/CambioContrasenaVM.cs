using System.ComponentModel.DataAnnotations;

namespace Banco_Alimentos.ViewModels
{
    public class CambioContrasenaVM
    {
        [Required(ErrorMessage = "El DNI es obligatorio.")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "El DNI debe tener 8 dígitos.")]
        [RegularExpression("^[0-9]*$", ErrorMessage = "El DNI solo debe contener números")]
        public string DNI { get; set; }


        [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        public string NuevaContrasena { get; set; }

        [DataType(DataType.Password)]
        [Compare("NuevaContrasena", ErrorMessage = "La nueva contraseña y la confirmación no coinciden.")]
        public string ConfirmarContrasena { get; set; }

        public bool DniValidado { get; set; } = false;

    }
}
