using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Banco_Alimentos.Services;
using Banco_Alimentos.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;


namespace Banco_Alimentos.Controllers
{
    [Authorize]
    public class AdministradorController : Controller
    {
        private readonly AppDBContext _context;
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly AuditoriaService _auditoria;

        public AdministradorController(AppDBContext context, IWebHostEnvironment hostingEnvironment, AuditoriaService auditoria)
        {
            _context = context;
            _hostingEnvironment = hostingEnvironment;
            _auditoria = auditoria;
        }

        [Authorize]
        [HttpGet]
        public IActionResult MenuPrincipal()
        {
            string nombreUsuario = User.FindFirstValue(ClaimTypes.Name) ?? "Usuario Desconocido";
            string rolUsuario = User.FindFirstValue(ClaimTypes.Role) ?? "Sin Rol";
            ViewData["NombreUsuario"] = nombreUsuario;
            ViewData["RolUsuario"] = rolUsuario;
            return View("MenuPrincipal");
        }

        // =====================================================================
        // CATEGORÍAS
        // =====================================================================

        [HttpGet]
        public async Task<IActionResult> VerCategorias()
        {
            var categorias = await _context.CategoriasAli.ToListAsync();
            return View(categorias);
        }

        [HttpGet]
        public IActionResult RegistrarCategoria()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RegistrarCategoria(Categorias categoria)
        {
            if (ModelState.IsValid)
            {
                var categoriaExistente = await _context.CategoriasAli
                    .FirstOrDefaultAsync(c => c.Nombre_Categoria.ToLower() == categoria.Nombre_Categoria.ToLower());
                if (categoriaExistente != null)
                {
                    ModelState.AddModelError("Nombre_Categoria", "Ya existe una categoría con este nombre.");
                    TempData["MensajeError"] = "El nombre de la categoría ya está registrado.";
                    return View(categoria);
                }
                _context.CategoriasAli.Add(categoria);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Categorias",
                    "Crear",
                    $"Se registro la categoria {categoria.Nombre_Categoria}.",
                    nameof(Categorias),
                    categoria.ID_Categoria);
                TempData["MensajeExito"] = "Categoría registrada correctamente.";
                return RedirectToAction("VerCategorias");
            }
            return View(categoria);
        }

        [HttpGet]
        public async Task<IActionResult> EditarCategoria(int id)
        {
            var categoria = await _context.CategoriasAli.FindAsync(id);
            if (categoria == null) return NotFound();
            return View(categoria);
        }

        [HttpPost]
        public async Task<IActionResult> EditarCategoria(Categorias categoria)
        {
            if (ModelState.IsValid)
            {
                var categoriaExistente = await _context.CategoriasAli
                    .FirstOrDefaultAsync(c =>
                        c.Nombre_Categoria.ToLower() == categoria.Nombre_Categoria.ToLower() &&
                        c.ID_Categoria != categoria.ID_Categoria);

                if (categoriaExistente != null)
                {
                    ModelState.AddModelError("Nombre_Categoria", "Ya existe otra categoría con ese nombre.");
                    TempData["MensajeError"] = "El nombre de la categoría ya está registrado en otro registro.";
                    return View(categoria);
                }
                try
                {
                    _context.Update(categoria);
                    await _context.SaveChangesAsync();
                    await _auditoria.RegistrarAsync(
                        "Categorias",
                        "Editar",
                        $"Se actualizo la categoria {categoria.Nombre_Categoria}.",
                        nameof(Categorias),
                        categoria.ID_Categoria);
                    TempData["MensajeExito"] = "Categoría actualizada correctamente.";
                    return RedirectToAction("VerCategorias");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.CategoriasAli.Any(c => c.ID_Categoria == categoria.ID_Categoria))
                        return NotFound();
                    else
                        throw;
                }
            }
            return View(categoria);
        }

        [HttpPost]
        public async Task<IActionResult> EliminarCategoria(int id)
        {
            var categoria = await _context.CategoriasAli.FindAsync(id);
            if (categoria == null)
            {
                TempData["MensajeError"] = "Categoría no encontrada.";
                return RedirectToAction("VerCategorias");
            }
            try
            {
                var nombreCategoria = categoria.Nombre_Categoria;
                _context.CategoriasAli.Remove(categoria);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Categorias",
                    "Eliminar",
                    $"Se elimino la categoria {nombreCategoria}.",
                    nameof(Categorias),
                    id);
                TempData["MensajeExito"] = "Categoría eliminada correctamente.";
            }
            catch (DbUpdateException)
            {
                TempData["MensajeError"] = "No se puede eliminar la categoría porque tiene alimentos asociados.";
            }
            return RedirectToAction("VerCategorias");
        }

        // =====================================================================
        // INVENTARIO DE ALIMENTOS
        // =====================================================================

        [HttpGet]
        public async Task<IActionResult> VerInventario()
        {
            var alimentos = await _context.Alimentos
                .Where(a => a.EsInventario)
                .Include(a => a.CategoriasAli)
                .Include(a => a.DetalleSalidas)
                .OrderBy(a => a.Vencimiento)
                .ToListAsync();

            var hoy = DateTime.Today;
            var en5Dias = hoy.AddDays(5);

            var listado = alimentos.Select(a =>
            {
                var kgUsados = a.DetalleSalidas?.Sum(d => d.Peso) ?? 0m;
                return new InventarioListadoVM
                {
                    Id_Alimento = a.Id_Alimento,
                    NombreAlimento = a.NombreAlimento,
                    FechaVencimiento = a.Vencimiento,
                    Unidad = a.Unidad,
                    CantidadKgTotal = a.Peso,
                    CantidadKgUsada = kgUsados,
                    CantidadKgDisponible = a.Peso - kgUsados,
                    Calorias = a.Calorias,
                    NombreCategoria = a.CategoriasAli?.Nombre_Categoria ?? "Sin Categoría",
                    PorVencer = a.Vencimiento.Date >= hoy && a.Vencimiento.Date <= en5Dias,
                    Vencido = a.Vencimiento.Date < hoy
                };
            }).ToList();

            return View(listado);
        }

        [HttpGet]
        public async Task<IActionResult> IngresarAlimento()
        {
            var categorias = await _context.CategoriasAli
                .OrderBy(c => c.Nombre_Categoria)
                .Select(c => new SelectListItem
                {
                    Value = c.ID_Categoria.ToString(),
                    Text = c.Nombre_Categoria
                })
                .ToListAsync();

            var model = new InventarioAlimentoVM
            {
                FechaVencimiento = DateTime.Today.AddDays(30),
                CategoriasDisponibles = categorias
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IngresarAlimento(InventarioAlimentoVM model)
        {
            if (ModelState.IsValid)
            {
                var alimento = new Alimento
                {
                    NombreAlimento = model.NombreAlimento,
                    Vencimiento = model.FechaVencimiento,
                    Unidad = model.Unidad,
                    Peso = model.CantidadKg,
                    Calorias = model.Calorias,
                    ID_Categoria = model.ID_Categoria,
                    EsInventario = true
                };
                _context.Alimentos.Add(alimento);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Inventario",
                    "Crear",
                    $"Se ingreso el alimento {alimento.NombreAlimento} con {alimento.Peso:F2} kg y {alimento.Unidad} unidades.",
                    nameof(Alimento),
                    alimento.Id_Alimento);
                TempData["MensajeExito"] = $"Alimento '{model.NombreAlimento}' ingresado al inventario correctamente.";
                return RedirectToAction("VerInventario");
            }

            model.CategoriasDisponibles = await _context.CategoriasAli
                .OrderBy(c => c.Nombre_Categoria)
                .Select(c => new SelectListItem { Value = c.ID_Categoria.ToString(), Text = c.Nombre_Categoria })
                .ToListAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditarAlimento(int id)
        {
            var alimento = await _context.Alimentos
                .Include(a => a.CategoriasAli)
                .FirstOrDefaultAsync(a => a.Id_Alimento == id && a.EsInventario);

            if (alimento == null) return NotFound();

            var categorias = await _context.CategoriasAli
                .OrderBy(c => c.Nombre_Categoria)
                .Select(c => new SelectListItem
                {
                    Value = c.ID_Categoria.ToString(),
                    Text = c.Nombre_Categoria
                })
                .ToListAsync();

            var model = new InventarioAlimentoVM
            {
                Id_Alimento = alimento.Id_Alimento,
                NombreAlimento = alimento.NombreAlimento,
                FechaVencimiento = alimento.Vencimiento,
                Unidad = alimento.Unidad,
                CantidadKg = alimento.Peso,
                Calorias = alimento.Calorias,
                ID_Categoria = alimento.ID_Categoria,
                CategoriasDisponibles = categorias
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarAlimento(InventarioAlimentoVM model)
        {
            if (ModelState.IsValid)
            {
                var alimento = await _context.Alimentos.FindAsync(model.Id_Alimento);
                if (alimento == null || !alimento.EsInventario) return NotFound();

                alimento.NombreAlimento = model.NombreAlimento;
                alimento.Vencimiento = model.FechaVencimiento;
                alimento.Unidad = model.Unidad;
                alimento.Peso = model.CantidadKg;
                alimento.Calorias = model.Calorias;
                alimento.ID_Categoria = model.ID_Categoria;

                _context.Update(alimento);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Inventario",
                    "Editar",
                    $"Se actualizo el alimento {alimento.NombreAlimento} con {alimento.Peso:F2} kg.",
                    nameof(Alimento),
                    alimento.Id_Alimento);
                TempData["MensajeExito"] = $"Alimento '{model.NombreAlimento}' actualizado correctamente.";
                return RedirectToAction("VerInventario");
            }

            model.CategoriasDisponibles = await _context.CategoriasAli
                .OrderBy(c => c.Nombre_Categoria)
                .Select(c => new SelectListItem { Value = c.ID_Categoria.ToString(), Text = c.Nombre_Categoria })
                .ToListAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarAlimento(int id)
        {
            var alimento = await _context.Alimentos
                .Include(a => a.DetalleSalidas)
                .FirstOrDefaultAsync(a => a.Id_Alimento == id && a.EsInventario);

            if (alimento == null)
            {
                TempData["MensajeError"] = "Alimento no encontrado en el inventario.";
                return RedirectToAction("VerInventario");
            }

            if (alimento.DetalleSalidas != null && alimento.DetalleSalidas.Any())
            {
                // Soft delete: quitar de inventario sin borrar el registro (referencias históricas)
                alimento.EsInventario = false;
                _context.Update(alimento);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Inventario",
                    "Remover",
                    $"Se removio del inventario el alimento {alimento.NombreAlimento}. El historial se conserva.",
                    nameof(Alimento),
                    alimento.Id_Alimento);
                TempData["MensajeExito"] = $"'{alimento.NombreAlimento}' removido del inventario. El historial de salidas se conserva.";
            }
            else
            {
                var nombreAlimento = alimento.NombreAlimento;
                _context.Alimentos.Remove(alimento);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Inventario",
                    "Eliminar",
                    $"Se elimino del inventario el alimento {nombreAlimento}.",
                    nameof(Alimento),
                    id);
                TempData["MensajeExito"] = $"Alimento '{alimento.NombreAlimento}' eliminado correctamente.";
            }
            return RedirectToAction("VerInventario");
        }

        // =====================================================================
        // SALIDAS / KITS (modificado para usar inventario)
        // =====================================================================

        private async Task<List<SelectListItem>> ObtenerAlimentosInventarioSelect()
        {
            var alimentos = await _context.Alimentos
                .Where(a => a.EsInventario)
                .Include(a => a.CategoriasAli)
                .Include(a => a.DetalleSalidas)
                .OrderBy(a => a.CategoriasAli.Nombre_Categoria)
                .ThenBy(a => a.NombreAlimento)
                .ToListAsync();

            return alimentos.Select(a =>
            {
                var kgUsado = a.DetalleSalidas?.Sum(d => d.Peso) ?? 0m;
                var kgDisp = a.Peso - kgUsado;
                return new SelectListItem
                {
                    Value = a.Id_Alimento.ToString(),
                    Text = $"{a.NombreAlimento} ({kgDisp:F2} kg disponibles)",
                    Group = new SelectListGroup { Name = a.CategoriasAli?.Nombre_Categoria ?? "Sin Categoría" }
                };
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> RegistrarSalidaCompleta(string? fechaConsolidacion)
        {
            DateTime fechaSeleccionada = DateTime.Today;
            if (!string.IsNullOrEmpty(fechaConsolidacion) &&
                DateTime.TryParse(fechaConsolidacion, out DateTime parsedDate))
            {
                fechaSeleccionada = parsedDate.Date;
            }

            var salidaExistente = await _context.SalidasAlimentos
                .Where(s => s.FechaHora.Date == fechaSeleccionada.Date)
                .OrderByDescending(s => s.Id_Salida)
                .FirstOrDefaultAsync();

            if (salidaExistente != null)
            {
                TempData["MensajeInfo"] = $"Ya existe una salida registrada para el {fechaSeleccionada:dd/MM/yyyy} (ID: {salidaExistente.Id_Salida}). Puede editarla o registrar una nueva.";
            }

            var alimentosSelect = await ObtenerAlimentosInventarioSelect();

            if (!alimentosSelect.Any())
            {
                TempData["MensajeInfo"] = "No hay alimentos disponibles en el inventario. Ingrese alimentos antes de registrar una salida.";
            }

            var model = new RegistroSalidaCompletaVM
            {
                FechaSalida = fechaSeleccionada,
                Items = new List<ItemSalidaVM>()
            };

            var kitJson = TempData["KitInteligente"]?.ToString();
            if (!string.IsNullOrWhiteSpace(kitJson))
            {
                try
                {
                    var recomendacion = JsonSerializer.Deserialize<RecomendacionSalidaVM>(kitJson);
                    if (recomendacion?.Items != null && recomendacion.Items.Any())
                    {
                        model.FechaSalida = recomendacion.FechaSalida.Date;
                        model.ObservacionSalida = "Kit sugerido por Modulo Inteligente Chakipa.";
                        model.Items = recomendacion.Items.Select(i => new ItemSalidaVM
                        {
                            Id_Alimento = i.IdAlimento,
                            Peso = i.Peso
                        }).ToList();

                        if (TempData["MensajeInfo"] == null)
                        {
                            TempData["MensajeInfo"] = "Kit inteligente cargado. Revise los alimentos y pesos antes de guardar.";
                        }
                    }
                }
                catch (JsonException)
                {
                    TempData["MensajeError"] = "No se pudo cargar el kit inteligente. Genere la recomendacion nuevamente.";
                }
            }

            ViewBag.AlimentosInventario = alimentosSelect;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarSalidaCompleta(RegistroSalidaCompletaVM model)
        {
            var alimentosSelect = await ObtenerAlimentosInventarioSelect();

            async Task RecargarVista()
            {
                ViewBag.AlimentosInventario = alimentosSelect;
            }

            if (model.Items == null || !model.Items.Any())
            {
                ModelState.AddModelError("", "Debe agregar al menos un alimento al kit.");
                await RecargarVista();
                return View(model);
            }

            // Validar que todos los items tengan Id_Alimento del inventario
            foreach (var item in model.Items)
            {
                if (!item.Id_Alimento.HasValue || item.Id_Alimento.Value <= 0)
                {
                    ModelState.AddModelError("", "Todos los alimentos deben seleccionarse del inventario.");
                    await RecargarVista();
                    return View(model);
                }
            }

            if (!ModelState.IsValid)
            {
                await RecargarVista();
                return View(model);
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int idCuenta))
            {
                TempData["MensajeError"] = "Sesión expirada. Inicie sesión nuevamente.";
                return RedirectToAction("MenuPrincipal");
            }

            var entregasDelDia = await _context.Entregas
                .Where(e => e.fecha_Entre.Date == model.FechaSalida.Date)
                .ToListAsync();

            if (!entregasDelDia.Any())
            {
                TempData["MensajeError"] = $"No se encontraron entregas registradas para el {model.FechaSalida:dd/MM/yyyy}.";
                await RecargarVista();
                return View(model);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var nuevaSalida = new SalidaAlimento
                {
                    FechaHora = model.FechaSalida.Date,
                    Observacion = model.ObservacionSalida,
                    Id_Cuenta = idCuenta,
                };
                _context.SalidasAlimentos.Add(nuevaSalida);
                await _context.SaveChangesAsync();

                var detallesAInsertar = new List<DetalleSalida>();
                foreach (var item in model.Items)
                {
                    foreach (var entrega in entregasDelDia)
                    {
                        detallesAInsertar.Add(new DetalleSalida
                        {
                            Id_Salida = nuevaSalida.Id_Salida,
                            Id_Alimento = item.Id_Alimento!.Value,
                            Peso = item.Peso,
                            Id_Entre = entrega.Id_Entre
                        });
                    }
                }
                _context.DetalleSalidas.AddRange(detallesAInsertar);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Salidas de kits",
                    "Crear",
                    $"Se registro la salida #{nuevaSalida.Id_Salida} para {entregasDelDia.Count} entregas con {model.Items.Count} items.",
                    nameof(SalidaAlimento),
                    nuevaSalida.Id_Salida);
                await transaction.CommitAsync();

                TempData["MensajeExito"] = $"Salida (ID: {nuevaSalida.Id_Salida}) con {model.Items.Count} ítems registrada para {entregasDelDia.Count} entregas.";
                return RedirectToAction("ReporteSalidas");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["MensajeError"] = "Error al guardar los datos: " + ex.InnerException?.Message ?? ex.Message;
                await RecargarVista();
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditarSalida(int idSalida)
        {
            var salida = await _context.SalidasAlimentos
                .FirstOrDefaultAsync(s => s.Id_Salida == idSalida);

            if (salida == null) return NotFound();

            var alimentosEnSalida = await _context.DetalleSalidas
                .Where(d => d.Id_Salida == idSalida)
                .GroupBy(d => d.Id_Alimento)
                .Select(g => new { Id_Alimento = g.Key, Peso = g.First().Peso })
                .ToListAsync();

            var alimentoIds = alimentosEnSalida.Select(a => a.Id_Alimento).ToList();
            var alimentos = await _context.Alimentos
                .Include(a => a.CategoriasAli)
                .Where(a => alimentoIds.Contains(a.Id_Alimento))
                .ToListAsync();

            var alimentosSelect = await ObtenerAlimentosInventarioSelect();

            var items = alimentosEnSalida.Select(a =>
            {
                var alim = alimentos.FirstOrDefault(x => x.Id_Alimento == a.Id_Alimento);
                return new ItemSalidaVM
                {
                    Id_Alimento = a.Id_Alimento,
                    NombreAlimento = alim?.NombreAlimento ?? "Alimento Eliminado",
                    NombreCategoria = alim?.CategoriasAli?.Nombre_Categoria ?? "N/A",
                    ID_Categoria = alim?.ID_Categoria ?? 0,
                    Peso = a.Peso,
                    AlimentosDisponibles = alimentosSelect
                };
            }).ToList();

            var model = new EditarSalidaVM
            {
                Id_Salida = salida.Id_Salida,
                FechaSalida = salida.FechaHora,
                ObservacionSalida = salida.Observacion,
                Items = items
            };

            ViewBag.AlimentosInventario = alimentosSelect;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarSalida(EditarSalidaVM model)
        {
            var alimentosSelect = await ObtenerAlimentosInventarioSelect();

            async Task RecargarListas(EditarSalidaVM vm)
            {
                ViewBag.AlimentosInventario = alimentosSelect;
                foreach (var it in vm.Items)
                    it.AlimentosDisponibles = alimentosSelect;
            }

            if (!ModelState.IsValid || model.Items == null || !model.Items.Any())
            {
                await RecargarListas(model);
                ViewData["MensajeError"] = "Debe mantener al menos un alimento. Corrija los errores e intente de nuevo.";
                return View(model);
            }

            var salida = await _context.SalidasAlimentos
                .FirstOrDefaultAsync(s => s.Id_Salida == model.Id_Salida);

            if (salida == null) return NotFound();

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                salida.Observacion = model.ObservacionSalida;
                _context.Update(salida);

                var entregasEnSalida = await _context.DetalleSalidas
                    .Where(d => d.Id_Salida == model.Id_Salida)
                    .Select(d => d.Id_Entre)
                    .Distinct()
                    .ToListAsync();

                var existingAlimentoIds = await _context.DetalleSalidas
                    .Where(d => d.Id_Salida == model.Id_Salida)
                    .Select(d => d.Id_Alimento)
                    .Distinct()
                    .ToListAsync();

                var submittedIds = model.Items
                    .Where(i => i.Id_Alimento.HasValue)
                    .Select(i => i.Id_Alimento!.Value)
                    .Distinct()
                    .ToList();

                // Eliminar solo DetalleSalidas para items removidos (NO eliminar el Alimento del inventario)
                var toRemoveIds = existingAlimentoIds.Except(submittedIds).ToList();
                foreach (var alimId in toRemoveIds)
                {
                    var details = await _context.DetalleSalidas
                        .Where(d => d.Id_Salida == model.Id_Salida && d.Id_Alimento == alimId)
                        .ToListAsync();
                    _context.DetalleSalidas.RemoveRange(details);
                }
                await _context.SaveChangesAsync();

                // Actualizar peso para items existentes
                foreach (var item in model.Items.Where(i => i.Id_Alimento.HasValue && existingAlimentoIds.Contains(i.Id_Alimento!.Value)))
                {
                    var details = await _context.DetalleSalidas
                        .Where(d => d.Id_Salida == model.Id_Salida && d.Id_Alimento == item.Id_Alimento!.Value)
                        .ToListAsync();
                    foreach (var detail in details)
                        detail.Peso = item.Peso;
                }
                await _context.SaveChangesAsync();

                // Agregar nuevos items (seleccionados del inventario)
                foreach (var item in model.Items.Where(i => i.Id_Alimento.HasValue && !existingAlimentoIds.Contains(i.Id_Alimento!.Value)))
                {
                    foreach (var entregaId in entregasEnSalida)
                    {
                        _context.DetalleSalidas.Add(new DetalleSalida
                        {
                            Id_Salida = model.Id_Salida,
                            Id_Alimento = item.Id_Alimento!.Value,
                            Peso = item.Peso,
                            Id_Entre = entregaId
                        });
                    }
                }
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Salidas de kits",
                    "Editar",
                    $"Se actualizo la salida #{model.Id_Salida} con {model.Items.Count} items.",
                    nameof(SalidaAlimento),
                    model.Id_Salida);
                await transaction.CommitAsync();

                TempData["MensajeExito"] = $"Salida #{model.Id_Salida} actualizada correctamente.";
                return RedirectToAction("ReporteSalidas");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["MensajeError"] = "Error al actualizar la salida: " + ex.Message;
                await RecargarListas(model);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> VerSalidasCompletas()
        {
            var detalles = await _context.DetalleSalidas
                .Include(d => d.SalidaAlimento)
                    .ThenInclude(s => s.Cuenta)
                .Include(d => d.Alimento)
                    .ThenInclude(a => a.CategoriasAli)
                .Include(d => d.Entrega)
                    .ThenInclude(e => e.Empadronados)
                .ToListAsync();

            var listado = detalles.Select(d => new ListadoSalidasVM
            {
                Id_Salida = d.Id_Salida,
                FechaHoraSalida = d.SalidaAlimento.FechaHora,
                ObservacionSalida = d.SalidaAlimento.Observacion,
                NombreUsuario = d.SalidaAlimento.Cuenta != null ? d.SalidaAlimento.Cuenta.NombreUsu : "N/A",
                Peso = d.Peso,
                NombreAlimento = d.Alimento != null ? d.Alimento.NombreAlimento : "Alimento Eliminado",
                NombreCategoria = d.Alimento?.CategoriasAli != null ? d.Alimento.CategoriasAli.Nombre_Categoria : "N/A",
                Id_Entre = d.Id_Entre,
                NombreEmpadronado = d.Entrega?.Empadronados != null ?
                                    $"{d.Entrega.Empadronados.nombre_Empadro} {d.Entrega.Empadronados.apellido_Empadro}" :
                                    "Empadronado Eliminado"
            }).ToList();

            return View(listado);
        }

        [HttpGet]
        public async Task<IActionResult> ReporteSalidas()
        {
            var reporte = await _context.SalidasAlimentos
                .Select(s => new ReporteSalidasVM
                {
                    FechaHora = s.FechaHora,
                    Observacion = s.Observacion,
                    TotalItems = s.DetalleSalidas.Count(),
                    Id_Salida = s.Id_Salida
                })
                .OrderByDescending(s => s.FechaHora)
                .ToListAsync();

            return View(reporte);
        }

        [HttpGet]
        public async Task<IActionResult> VerLogs(string? modulo, string? accion, DateTime? fechaDesde, DateTime? fechaHasta)
        {
            var query = _context.LogsAuditoria
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(modulo))
            {
                query = query.Where(l => l.Modulo == modulo);
            }

            if (!string.IsNullOrWhiteSpace(accion))
            {
                query = query.Where(l => l.Accion == accion);
            }

            if (fechaDesde.HasValue)
            {
                query = query.Where(l => l.FechaHora.Date >= fechaDesde.Value.Date);
            }

            if (fechaHasta.HasValue)
            {
                query = query.Where(l => l.FechaHora.Date <= fechaHasta.Value.Date);
            }

            ViewBag.Modulos = await _context.LogsAuditoria
                .AsNoTracking()
                .Select(l => l.Modulo)
                .Distinct()
                .OrderBy(m => m)
                .ToListAsync();

            ViewBag.Acciones = await _context.LogsAuditoria
                .AsNoTracking()
                .Select(l => l.Accion)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            ViewBag.ModuloSeleccionado = modulo;
            ViewBag.AccionSeleccionada = accion;
            ViewBag.FechaDesde = fechaDesde.HasValue ? fechaDesde.Value.ToString("yyyy-MM-dd") : null;
            ViewBag.FechaHasta = fechaHasta.HasValue ? fechaHasta.Value.ToString("yyyy-MM-dd") : null;

            var logs = await query
                .OrderByDescending(l => l.FechaHora)
                .Take(300)
                .ToListAsync();

            return View(logs);
        }

        [HttpGet]
        public async Task<IActionResult> DetalleSalida(int idSalida)
        {
            var salida = await _context.SalidasAlimentos
                .FirstOrDefaultAsync(s => s.Id_Salida == idSalida);

            if (salida == null) return NotFound();

            var idsEntregasEnSalida = await _context.DetalleSalidas
                .AsNoTracking()
                .Where(ds => ds.Id_Salida == idSalida)
                .Select(ds => ds.Id_Entre)
                .Distinct()
                .ToListAsync();

            var jefesIdEncontrados = await _context.Entregas
                .AsNoTracking()
                .Where(e => idsEntregasEnSalida.Contains(e.Id_Entre))
                .Select(e => e.Id_Empadronados)
                .Distinct()
                .ToListAsync();

            int totalJefesFamilia = jefesIdEncontrados.Count;
            var totalPersonas = await _context.Empadronados
                 .AsNoTracking()
                 .Where(p => jefesIdEncontrados.Contains(p.Id_Empadronado))
                 .SumAsync(c => (int?)c.cantiperso_Empadro) ?? 0;

            var itemsAgregados = await _context.DetalleSalidas
                .AsNoTracking()
                .Where(ds => ds.Id_Salida == idSalida)
                .GroupBy(ds => ds.Id_Alimento)
                .Select(g => new
                {
                    Id_Alimento = g.Key,
                    PesoUnitarioRegistrado = g.Average(ds => ds.Peso)
                })
                .Join(_context.Alimentos.Include(a => a.CategoriasAli).AsNoTracking(),
                      g => g.Id_Alimento,
                      a => a.Id_Alimento,
                      (g, a) => new
                      {
                          g.PesoUnitarioRegistrado,
                          a.NombreAlimento,
                          NombreCategoria = a.CategoriasAli != null ? a.CategoriasAli.Nombre_Categoria : "N/A"
                      })
                .ToListAsync();

            decimal pesoTotalGeneral = 0;

            var itemsViewModel = itemsAgregados.Select(temp =>
            {
                decimal pesoTotalCalculado = temp.PesoUnitarioRegistrado * totalJefesFamilia;
                pesoTotalGeneral += pesoTotalCalculado;
                return new ItemSalidaDetalleVM
                {
                    NombreAlimento = temp.NombreAlimento,
                    Categoria = temp.NombreCategoria,
                    PesoUnitarioRegistrado = temp.PesoUnitarioRegistrado,
                    PesoTotalCalculado = pesoTotalCalculado
                };
            }).ToList();

            var model = new DetalleSalidaVM
            {
                Id_Salida = salida.Id_Salida,
                FechaHora = salida.FechaHora,
                Observacion = salida.Observacion,
                TotalPersonasServidas = totalPersonas,
                TotalJefesFamilia = totalJefesFamilia,
                PesoTotalGeneral = pesoTotalGeneral,
                ItemsAgregados = itemsViewModel
            };

            return View(model);
        }
    }
}
