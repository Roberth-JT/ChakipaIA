using Banco_Alimentos.Services;
using Banco_Alimentos.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Banco_Alimentos.Controllers
{
    [Authorize]
    public class InteligenciaController : Controller
    {
        private readonly ChakipaIntelligenceService _chakipaService;
        private readonly AuditoriaService _auditoria;

        public InteligenciaController(ChakipaIntelligenceService chakipaService, AuditoriaService auditoria)
        {
            _chakipaService = chakipaService;
            _auditoria = auditoria;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? fechaObjetivo)
        {
            var model = await _chakipaService.CrearVistaInicialAsync(fechaObjetivo);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ejecutar(InteligenciaChakipaVM model)
        {
            if (!ModelState.IsValid)
            {
                var inicial = await _chakipaService.CrearVistaInicialAsync(model.FechaObjetivo);
                return View("Index", inicial);
            }

            try
            {
                var resultado = await _chakipaService.EjecutarAsync(model.FechaObjetivo);
                await _auditoria.RegistrarAsync(
                    "Chakipa IA",
                    "Ejecutar",
                    $"Se ejecuto Chakipa IA para la fecha objetivo {model.FechaObjetivo:dd/MM/yyyy}. Beneficiarios estimados: {resultado.Resultado?.BeneficiariosEstimados ?? 0}.");
                return View("Index", resultado);
            }
            catch (Exception ex)
            {
                var inicial = await _chakipaService.CrearVistaInicialAsync(model.FechaObjetivo);
                TempData["MensajeError"] = "No se pudo ejecutar el modulo inteligente: " + ex.Message;
                return View("Index", inicial);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PrepararSalida(RecomendacionSalidaVM model)
        {
            if (model.Items == null || !model.Items.Any())
            {
                TempData["MensajeError"] = "La recomendacion no contiene alimentos disponibles para registrar.";
                return RedirectToAction(nameof(Index), new { fechaObjetivo = model.FechaSalida.ToString("yyyy-MM-dd") });
            }

            TempData["KitInteligente"] = JsonSerializer.Serialize(model);
            TempData["MensajeInfo"] = "Kit inteligente cargado. Revise los pesos y confirme la salida.";
            await _auditoria.RegistrarAsync(
                "Chakipa IA",
                "Cargar kit",
                $"Se cargo el kit inteligente con {model.Items.Count} alimentos para la fecha {model.FechaSalida:dd/MM/yyyy}.");

            return RedirectToAction("RegistrarSalidaCompleta", "Administrador", new
            {
                fechaConsolidacion = model.FechaSalida.ToString("yyyy-MM-dd")
            });
        }
    }
}
