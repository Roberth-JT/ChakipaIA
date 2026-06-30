using Banco_Alimentos.Models;
using System.Globalization;

namespace Banco_Alimentos.ViewModels
{
    public class UsuarioVM
    {
        public string DNI_Cuenta { get; set; }
        public string NombreUsu { get; set; }
        public string PassUsu { get; set; }

        public int Id_Rol { get; set; }

    }
}
