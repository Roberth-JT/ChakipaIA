using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Banco_Alimentos.Services;
using Banco_Alimentos.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Banco_Alimentos.Controllers
{
    
    public class AccesoController : Controller
    {
        private readonly AppDBContext _appDBContext;
        private readonly AppDBContext _context;
        private readonly AuditoriaService _auditoria;

        public AccesoController(AppDBContext appDBContext, AuditoriaService auditoria)
        {
            _appDBContext = appDBContext;
            _context = appDBContext;
            _auditoria = auditoria;
        }

        private static string HashPassword(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        [HttpGet]
        public IActionResult Registro()
        {
            var model = new UsuarioVM();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Registro(UsuarioVM usuarioVM)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Mensaje"] = "Por favor, complete todos los campos requeridos.";
                return View(usuarioVM);
            }
            if (usuarioVM.DNI_Cuenta == null || usuarioVM.DNI_Cuenta.Length != 8)
            {
                ViewData["Mensaje"] = "El DNI debe contener exactamente 8 dígitos.";
                return View(usuarioVM);
            }
            var existeDni = await _appDBContext.Cuentas
                .AnyAsync(u => u.DNI_Cuenta == usuarioVM.DNI_Cuenta);

            if (existeDni)
            {
                ViewData["Mensaje"] = "El DNI ya está registrado en el sistema.";
                return View(usuarioVM);
            }
            var usuario = new Cuenta()
            {
                DNI_Cuenta = usuarioVM.DNI_Cuenta,
                NombreUsu = usuarioVM.NombreUsu,
                PassUsu = HashPassword(usuarioVM.PassUsu),
            };

            _appDBContext.Cuentas.Add(usuario);
            await _appDBContext.SaveChangesAsync();
            await _auditoria.RegistrarAsync(
                "Seguridad",
                "Crear cuenta",
                $"Se creo la cuenta del usuario {usuario.NombreUsu} con DNI {usuario.DNI_Cuenta}.",
                nameof(Cuenta),
                usuario.Id_Cuenta,
                usuario.Id_Cuenta,
                usuario.DNI_Cuenta,
                usuario.NombreUsu);

            TempData["MensajeExito"] = "Cuenta creada exitosamente.";
            return RedirectToAction("Login", "Acceso");
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVM LVM, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Mensaje"] = "Por favor, complete los campos correctamente.";
                return View(LVM);
            }

            var hashedInput = HashPassword(LVM.PassUsu);
            var usuarioEncontrado = await _appDBContext.Cuentas
                .FirstOrDefaultAsync(u => u.DNI_Cuenta == LVM.DNI_Cuenta && u.PassUsu == hashedInput);

            if (usuarioEncontrado == null)
            {
                await _auditoria.RegistrarAsync(
                    "Seguridad",
                    "Login fallido",
                    $"Intento fallido de inicio de sesion para el DNI {LVM.DNI_Cuenta}.",
                    nameof(Cuenta),
                    null,
                    null,
                    LVM.DNI_Cuenta,
                    "No identificado");
                ViewData["Mensaje"] = "Credenciales incorrectas.";
                return View(LVM);
            }
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuarioEncontrado.Id_Cuenta.ToString()),
                new Claim(ClaimTypes.Name, usuarioEncontrado.NombreUsu),
                new Claim("DNI_Cuenta", usuarioEncontrado.DNI_Cuenta),
            };

            var claimsIdentity = new ClaimsIdentity(
                claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = LVM.MantenerSesion,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
            await _auditoria.RegistrarAsync(
                "Seguridad",
                "Login",
                $"El usuario {usuarioEncontrado.NombreUsu} inicio sesion.",
                nameof(Cuenta),
                usuarioEncontrado.Id_Cuenta,
                usuarioEncontrado.Id_Cuenta,
                usuarioEncontrado.DNI_Cuenta,
                usuarioEncontrado.NombreUsu);
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("MenuPrincipal", "Administrador");
        }
        [Authorize]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        [Authorize]
        public async Task<IActionResult> CerrarSesion()
        {
            await _auditoria.RegistrarAsync(
                "Seguridad",
                "Cerrar sesion",
                "El usuario cerro sesion.");
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Response.Cookies.Delete(".AspNetCore.Cookies");
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Acceso");
        }


        [HttpGet]
        public IActionResult OlvideContrasena()
        {
            return View(new CambioContrasenaVM { DniValidado = false });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OlvideContrasena(CambioContrasenaVM model)
        {
            ModelState.Remove(nameof(model.NuevaContrasena));
            ModelState.Remove(nameof(model.ConfirmarContrasena));

            if (!ModelState.IsValid)
            {
                model.DniValidado = false;
                return View(model);
            }

            var cuenta = await _context.Cuentas
                .FirstOrDefaultAsync(c => c.DNI_Cuenta == model.DNI);

            if (cuenta == null)
            {
                ModelState.AddModelError(nameof(model.DNI), "El DNI ingresado no está registrado.");
                model.DniValidado = false;
                return View(model);
            }

            model.DniValidado = true;
            model.NuevaContrasena = null;
            model.ConfirmarContrasena = null;

            TempData["DNI_Validado"] = model.DNI;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarContrasena(CambioContrasenaVM model)
        {
            if (string.IsNullOrEmpty(model.DNI))
            {
                TempData["MensajeError"] = "Error de flujo: Vuelve a ingresar el DNI.";
                return RedirectToAction(nameof(OlvideContrasena));
            }

            TempData.Keep("DNI_Validado");

            ModelState.Remove(nameof(model.DNI));

            if (!ModelState.IsValid)
            {
                model.DniValidado = true;
                return View(nameof(OlvideContrasena), model);
            }


            var cuenta = await _context.Cuentas
                .FirstOrDefaultAsync(c => c.DNI_Cuenta == model.DNI);

            if (cuenta == null)
            {
                TempData["MensajeError"] = "Error: La cuenta no fue encontrada.";
                return RedirectToAction(nameof(OlvideContrasena));
            }


            cuenta.PassUsu = HashPassword(model.NuevaContrasena!);

            _context.Update(cuenta);
            await _context.SaveChangesAsync();
            await _auditoria.RegistrarAsync(
                "Seguridad",
                "Actualizar contrasena",
                $"Se actualizo la contrasena de la cuenta con DNI {cuenta.DNI_Cuenta}.",
                nameof(Cuenta),
                cuenta.Id_Cuenta,
                cuenta.Id_Cuenta,
                cuenta.DNI_Cuenta,
                cuenta.NombreUsu);

            TempData["MensajeExito"] = "Contraseña actualizada con éxito. Ahora puedes iniciar sesión.";
            return RedirectToAction("Login");
        }
    }
}
