using Microsoft.Identity.Client;

namespace Banco_Alimentos.ViewModels
{
    public class LoginVM
    {
        public string DNI_Cuenta { get; set; } 
        public string PassUsu { get; set; }
        public bool MantenerSesion { get; set; }
    }
}
