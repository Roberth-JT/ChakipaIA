using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Banco_Alimentos.Services;
using Banco_Alimentos.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.draw;
using ClosedXML.Excel;


namespace Banco_Alimentos.Controllers
{
    [Authorize]
    public class EmpadroController : Controller
    {
        private readonly AppDBContext _context;
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly AuditoriaService _auditoria;

        public EmpadroController(AppDBContext context, IWebHostEnvironment hostingEnvironment, AuditoriaService auditoria)
        {
            _context = context;
            _hostingEnvironment = hostingEnvironment;
            _auditoria = auditoria;
        }
        private bool EmpadronadoExists(int id)
        {
            return _context.Empadronados.Any(e => e.Id_Empadronado == id);
        }
        private async Task ValidateEmpadronado(Empadronados empadronado, bool isEdit = false)
        {

            if (empadronado.DNI_Empadro != null && empadronado.DNI_Empadro.Length != 8)
            {
                ModelState.AddModelError("DNI_Empadro", "El DNI debe tener exactamente 8 dígitos.");
            }
            if (ModelState.GetValidationState("DNI_Empadro") != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid &&
                !string.IsNullOrEmpty(empadronado.DNI_Empadro))
            {
                var isDuplicate = await _context.Empadronados
                    .AsNoTracking()
                    .AnyAsync(e =>
                        e.DNI_Empadro == empadronado.DNI_Empadro &&
                        (isEdit ? e.Id_Empadronado != empadronado.Id_Empadronado : true)
                    );

                if (isDuplicate)
                {
                    ModelState.AddModelError("DNI_Empadro", "Ya existe otro empadronado con este DNI. Debe ser único.");
                }
            }
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MenuEmpa()
        {
            var anosFijosHistorico = new List<int> { 2025, 2026, 2027 };

            var hoy = DateTime.Today;
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            var inicioAnio = new DateTime(hoy.Year, 1, 1);
            var cultura = new CultureInfo("es-ES");
            var dashboardData = new DashboardVM
            {
                TotalJefesRegistrados = await _context.Empadronados.CountAsync(),
                TotalFamiliares = await _context.Empadronados.SumAsync(e => (int?)e.cantiperso_Empadro) ?? 0,
                KitsEntregadosEsteMes = await _context.Entregas.CountAsync(e => e.fecha_Entre >= inicioMes),
                KitsEntregadosEsteAnio = await _context.Entregas.CountAsync(e => e.fecha_Entre >= inicioAnio),
                TotalCategoriasProveedores = await _context.CategoriasAli.CountAsync()
            };
            var proximoAnio = hoy.Year + 1;
            var inicioProximoAnio = new DateTime(proximoAnio, 1, 1);
            var diasRestantes = (inicioProximoAnio - hoy).Days;

            dashboardData.DiasParaNuevoAnio = diasRestantes;
            dashboardData.MostrarAlertaFinAnio = (diasRestantes > 0 && diasRestantes <= 5);
            var kitsPorMesQuery = await _context.Entregas
                .Where(e => e.fecha_Entre.Year == hoy.Year)
                .GroupBy(e => e.fecha_Entre.Month)
                .Select(g => new { Mes = g.Key, Conteo = g.Count() })
                .ToListAsync();

            var kitsPorMesList = new List<DashboardVM.MetricaTemporal>();
            for (int i = 1; i <= 12; i++)
            {
                var nombreMes = cultura.DateTimeFormat.GetMonthName(i);
                var dato = kitsPorMesQuery.FirstOrDefault(q => q.Mes == i);
                kitsPorMesList.Add(new DashboardVM.MetricaTemporal
                {
                    Etiqueta = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1, 3),
                    Valor = dato?.Conteo ?? 0
                });
            }
            dashboardData.KitsPorMes = kitsPorMesList;
            var kitsPorAnioQuery = await _context.Entregas
                .Where(e => anosFijosHistorico.Contains(e.fecha_Entre.Year))
                .GroupBy(e => e.fecha_Entre.Year)
                .Select(g => new { Anio = g.Key, Conteo = g.Count() })
                .ToListAsync();

            dashboardData.KitsPorAnio = anosFijosHistorico.Select(anio => new DashboardVM.MetricaTemporal
            {
                Etiqueta = anio.ToString(),
                Valor = kitsPorAnioQuery.FirstOrDefault(q => q.Anio == anio)?.Conteo ?? 0
            }).ToList();
            var pesoPorMesQuery = await _context.DetalleSalidas
                .Include(d => d.Entrega)
                .Where(d => d.Entrega.fecha_Entre.Year == hoy.Year)
                .GroupBy(d => d.Entrega.fecha_Entre.Month)
                .Select(g => new { Mes = g.Key, Peso = g.Sum(d => d.Peso) })
                .ToListAsync();

            var pesoPorMesList = new List<DashboardVM.MetricaTemporal>();
            for (int i = 1; i <= 12; i++)
            {
                var nombreMes = cultura.DateTimeFormat.GetMonthName(i);
                var dato = pesoPorMesQuery.FirstOrDefault(q => q.Mes == i);
                pesoPorMesList.Add(new DashboardVM.MetricaTemporal
                {
                    Etiqueta = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1, 3),
                    PesoTotal = dato?.Peso ?? 0.0m
                });
            }
            dashboardData.PesoPorMes = pesoPorMesList;
            var pesoPorAnioQuery = await _context.DetalleSalidas
                .Include(d => d.Entrega)
                .Where(d => anosFijosHistorico.Contains(d.Entrega.fecha_Entre.Year))
                .GroupBy(d => d.Entrega.fecha_Entre.Year)
                .Select(g => new { Anio = g.Key, Peso = g.Sum(d => d.Peso) })
                .ToListAsync();

            dashboardData.PesoPorAnio = anosFijosHistorico.Select(anio => new DashboardVM.MetricaTemporal
            {
                Etiqueta = anio.ToString(),
                PesoTotal = pesoPorAnioQuery.FirstOrDefault(q => q.Anio == anio)?.Peso ?? 0.0m
            }).ToList();
            var jefesPorMesQuery = await _context.Entregas
                .Where(e => e.fecha_Entre.Year == hoy.Year)
                .GroupBy(e => e.fecha_Entre.Month)
                .Select(g => new { Mes = g.Key, JefesUnicos = g.Select(e => e.Id_Empadronados).Distinct().Count() })
                .ToListAsync();

            var jefesPorMesList = new List<DashboardVM.MetricaTemporal>();
            for (int i = 1; i <= 12; i++)
            {
                var nombreMes = cultura.DateTimeFormat.GetMonthName(i);
                var dato = jefesPorMesQuery.FirstOrDefault(q => q.Mes == i);
                jefesPorMesList.Add(new DashboardVM.MetricaTemporal
                {
                    Etiqueta = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1, 3),
                    Valor = dato?.JefesUnicos ?? 0
                });
            }
            dashboardData.JefesRecibieronPorMes = jefesPorMesList;
            ViewData["NombreUsuario"] = User.FindFirstValue(ClaimTypes.Name) ?? "Usuario Desconocido";
            ViewData["RolUsuario"] = User.FindFirstValue(ClaimTypes.Role) ?? "Sin Rol";

            return View("MenuEmpa", dashboardData);
        }
        [HttpGet]
        public async Task<IActionResult> ListEmpadro(string searchString)
        {
            var empadronados = _context.Empadronados.AsQueryable();
            if (!string.IsNullOrEmpty(searchString))
            {
                var lowerSearch = searchString.ToLower();

                empadronados = empadronados.Where(e =>
                    e.nombre_Empadro.ToLower().Contains(lowerSearch) ||
                    e.apellido_Empadro.ToLower().Contains(lowerSearch) ||
                    e.DNI_Empadro.ToLower().Contains(lowerSearch)
                );
            }
            ViewData["CurrentFilter"] = searchString;
            return View(await empadronados
                .OrderBy(e => e.apellido_Empadro)
                .ThenBy(e => e.nombre_Empadro)
                .ToListAsync());
        }
        [HttpGet]
        public IActionResult RegistroEmpadro()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> RegistroEmpadro(
            [Bind("nombre_Empadro,apellido_Empadro,DNI_Empadro,cantiperso_Empadro,fechaNaci_Empadro,fechaemp_Empadro")] Empadronados empadronado)
        {
            await ValidateEmpadronado(empadronado, isEdit: false);
            if (ModelState.IsValid)
            {
                empadronado.fechaemp_Empadro = DateTime.Now;
                _context.Add(empadronado);
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Beneficiarios",
                    "Crear",
                    $"Se registro al empadronado {empadronado.nombre_Empadro} {empadronado.apellido_Empadro} con DNI {empadronado.DNI_Empadro}.",
                    nameof(Empadronados),
                    empadronado.Id_Empadronado);
                TempData["MensajeExito"] = "Empadronado registrado correctamente.";
                return RedirectToAction(nameof(ListEmpadro));
            }
            return View(empadronado);
        }
        [HttpGet]
        public async Task<IActionResult> EditarEmpadro(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var empadronado = await _context.Empadronados.FindAsync(id);
            if (empadronado == null)
            {
                return NotFound();
            }
            return View(empadronado);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarEmpadro(int id,
            [Bind("Id_Empadronado,nombre_Empadro,apellido_Empadro,DNI_Empadro,cantiperso_Empadro,fechaNaci_Empadro,fechaemp_Empadro")] Empadronados empadronado)
        {
            if (id != empadronado.Id_Empadronado)
            {
                return NotFound();
            }
            await ValidateEmpadronado(empadronado, isEdit: true);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(empadronado);
                    await _context.SaveChangesAsync();
                    await _auditoria.RegistrarAsync(
                        "Beneficiarios",
                        "Editar",
                        $"Se actualizo al empadronado {empadronado.nombre_Empadro} {empadronado.apellido_Empadro} con DNI {empadronado.DNI_Empadro}.",
                        nameof(Empadronados),
                        empadronado.Id_Empadronado);
                    TempData["MensajeExito"] = "El registro del empadronado ha sido actualizado correctamente.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmpadronadoExists(empadronado.Id_Empadronado))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(ListEmpadro));
            }
            return View(empadronado);
        }
        [HttpGet]
        public async Task<IActionResult> EliminarEmpadro(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var empadronado = await _context.Empadronados
                .FirstOrDefaultAsync(m => m.Id_Empadronado == id);

            if (empadronado == null)
            {
                return NotFound();
            }

            return View(empadronado);
        }
        [HttpPost, ActionName("EliminarEmpadro")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarEmpadroConfirmada(int id)
        {
            var empadronado = await _context.Empadronados.FindAsync(id);

            if (empadronado != null)
            {
                var nombreCompleto = $"{empadronado.nombre_Empadro} {empadronado.apellido_Empadro}";
                try
                {
                    _context.Empadronados.Remove(empadronado);
                    await _context.SaveChangesAsync();
                    await _auditoria.RegistrarAsync(
                        "Beneficiarios",
                        "Eliminar",
                        $"Se elimino al empadronado {nombreCompleto} con DNI {empadronado.DNI_Empadro}.",
                        nameof(Empadronados),
                        id);
                    TempData["MensajeExito"] = $"El empadronado '{nombreCompleto}' ha sido eliminado correctamente.";
                }
                catch (DbUpdateException)
                {
                    TempData["MensajeError"] = $"Error al eliminar a {nombreCompleto}. El registro tiene dependencias (Ej. entregas de alimentos).";
                    return RedirectToAction(nameof(ListEmpadro));
                }
            }
            else
            {
                TempData["MensajeError"] = "El empadronado que intentaste eliminar ya no existe.";
            }
            return RedirectToAction(nameof(ListEmpadro));
        }

        [HttpGet]
        public async Task<IActionResult> ControlEntrega(string DniBusqueda, string ApellidoBusqueda)
        {
            var dniNormalizado = DniBusqueda?.Trim().ToLower();
            var apellidoNormalizado = ApellidoBusqueda?.Trim().ToLower();

            var viewModel = new EntregaVM { DniBusqueda = DniBusqueda, ApellidoBusqueda = ApellidoBusqueda };

            Empadronados empadronado = null;

            bool busquedaMultiple = false;


            if (!string.IsNullOrEmpty(dniNormalizado))
            {
                empadronado = await _context.Empadronados
                    .FirstOrDefaultAsync(e => e.DNI_Empadro.ToLower() == dniNormalizado);
            }
            else if (!string.IsNullOrEmpty(apellidoNormalizado))
            {
                var resultadosBusquedaApellido = await _context.Empadronados
                    .Where(e => e.apellido_Empadro.ToLower().StartsWith(apellidoNormalizado))
                    .OrderBy(e => e.apellido_Empadro)
                    .ThenBy(e => e.nombre_Empadro)
                    .ToListAsync();

                if (resultadosBusquedaApellido.Count == 1)
                {
                    empadronado = resultadosBusquedaApellido.First();
                }
                else if (resultadosBusquedaApellido.Count > 1)
                {
                    var hoyLocal = DateTime.Today;
                    var listaConEstado = new List<BeneficiarioEstadoVM>();
                    foreach (var emp in resultadosBusquedaApellido)
                    {
                        var ultimaEnt = await _context.Entregas
                            .Where(e => e.Id_Empadronados == emp.Id_Empadronado)
                            .OrderByDescending(e => e.fecha_Entre)
                            .Select(e => (DateTime?)e.fecha_Entre)
                            .FirstOrDefaultAsync();

                        bool puedeRec = !ultimaEnt.HasValue ||
                            ultimaEnt.Value.Year != hoyLocal.Year ||
                            ultimaEnt.Value.Month != hoyLocal.Month;

                        listaConEstado.Add(new BeneficiarioEstadoVM
                        {
                            Id_Empadronado = emp.Id_Empadronado,
                            Nombre = emp.nombre_Empadro,
                            Apellido = emp.apellido_Empadro,
                            DNI = emp.DNI_Empadro,
                            CantidadPersonas = emp.cantiperso_Empadro,
                            UltimaEntrega = ultimaEnt,
                            PuedeRecibir = puedeRec
                        });
                    }
                    viewModel.ListaBeneficiariosConEstado = listaConEstado;
                    viewModel.MensajeValidacion = $"Se encontraron {resultadosBusquedaApellido.Count} beneficiarios con el apellido '{ApellidoBusqueda}'. Seleccione quién recibió sus alimentos.";
                    busquedaMultiple = true;
                }
                else
                {
                    viewModel.MensajeValidacion = $" No se encontró ningún empadronado con el Apellido '{ApellidoBusqueda}'.";
                }
            }
            else
            {
                viewModel.MensajeValidacion = "Ingrese el DNI o el Apellido del empadronado para iniciar la búsqueda.";
            }
            if (empadronado != null && !busquedaMultiple)
            {
                viewModel.Empadronado = empadronado;
                var ultimaEntrega = await _context.Entregas
                    .Where(e => e.Id_Empadronados == empadronado.Id_Empadronado)
                    .OrderByDescending(e => e.fecha_Entre)
                    .Select(e => (DateTime?)e.fecha_Entre)
                    .FirstOrDefaultAsync();

                viewModel.UltimaEntrega = ultimaEntrega;
                bool puedeRecibir = true;
                var hoy = DateTime.Today;

                if (ultimaEntrega.HasValue && ultimaEntrega.Value.Year == hoy.Year && ultimaEntrega.Value.Month == hoy.Month)
                {
                    puedeRecibir = false;
                    string nombreMes = hoy.ToString("MMMM", new CultureInfo("es-ES"));
                    nombreMes = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1);

                    viewModel.MensajeValidacion = $"¡Advertencia! Ya recibió alimentos en {nombreMes} {hoy.Year}. La última entrega fue el {ultimaEntrega.Value.ToShortDateString()}. Regresa el próximo mes.";
                }
                else
                {
                    viewModel.MensajeValidacion = ultimaEntrega.HasValue
                        ? $"Última entrega: {ultimaEntrega.Value.ToShortDateString()}. Puede recibir este mes."
                        : "No hay entregas registradas. Puede recibir alimentos.";
                }

                viewModel.PuedeRecibir = puedeRecibir;
            }
            else if (empadronado == null && !string.IsNullOrEmpty(dniNormalizado))
            {
                viewModel.MensajeValidacion = $"No se encontró ningún empadronado con el DNI {DniBusqueda} ¡No empadronado!";
            }
            if (!busquedaMultiple)
            {
                viewModel.ListaEmpadronados = await _context.Empadronados
                    .OrderBy(e => e.apellido_Empadro)
                    .ThenBy(e => e.nombre_Empadro)
                    .ThenBy(e => e.DNI_Empadro)
                    .ToListAsync();
            }


            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarEntregaControl(int Id_Empadronado, bool Recibio)
        {
            if (!Recibio)
            {
                TempData["MensajeInfo"] = "No se registró la entrega, ya que no se marcó Recibido";
                return RedirectToAction(nameof(ControlEntrega));
            }

            var ultimaEntrega = await _context.Entregas
                .Where(e => e.Id_Empadronados == Id_Empadronado)
                .OrderByDescending(e => e.fecha_Entre)
                .Select(e => (DateTime?)e.fecha_Entre)
                .FirstOrDefaultAsync();
            bool puedeRecibir = true;
            var hoy = DateTime.Today;

            if (ultimaEntrega.HasValue && ultimaEntrega.Value.Year == hoy.Year && ultimaEntrega.Value.Month == hoy.Month)
            {
                puedeRecibir = false;
            }
            if (puedeRecibir)
            {
                var nuevaEntrega = new Entregas
                {
                    Id_Empadronados = Id_Empadronado,
                    fecha_Entre = hoy
                };
                _context.Entregas.Add(nuevaEntrega);
                await _context.SaveChangesAsync();
                var empadronado = await _context.Empadronados.FindAsync(Id_Empadronado);
                await _auditoria.RegistrarAsync(
                    "Entregas",
                    "Crear",
                    $"Se registro entrega para {empadronado?.nombre_Empadro} {empadronado?.apellido_Empadro} el {hoy:dd/MM/yyyy}.",
                    nameof(Entregas),
                    nuevaEntrega.Id_Entre);
                TempData["MensajeExito"] = $"¡Entrega registrada con éxito! {empadronado?.nombre_Empadro} {empadronado?.apellido_Empadro} recibió alimentos el {hoy.ToShortDateString()}.";
            }
            else
            {
                TempData["MensajeError"] = "El empadronado ya recibió alimentos este mes";
            }
            return RedirectToAction(nameof(ControlEntrega));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarEntregasMultiples([FromForm] List<int> IdsEmpadronados)
        {
            if (IdsEmpadronados == null || !IdsEmpadronados.Any())
            {
                TempData["MensajeInfo"] = "No se seleccionó ningún beneficiario para registrar.";
                return RedirectToAction(nameof(ControlEntrega));
            }

            var hoy = DateTime.Today;
            int registradas = 0;
            int yaRecibieron = 0;

            foreach (var idEmp in IdsEmpadronados.Distinct())
            {
                var ultimaEntrega = await _context.Entregas
                    .Where(e => e.Id_Empadronados == idEmp)
                    .OrderByDescending(e => e.fecha_Entre)
                    .Select(e => (DateTime?)e.fecha_Entre)
                    .FirstOrDefaultAsync();

                bool puedeRecibir = !ultimaEntrega.HasValue ||
                    ultimaEntrega.Value.Year != hoy.Year ||
                    ultimaEntrega.Value.Month != hoy.Month;

                if (!puedeRecibir)
                {
                    yaRecibieron++;
                    continue;
                }

                _context.Entregas.Add(new Entregas
                {
                    Id_Empadronados = idEmp,
                    fecha_Entre = hoy
                });
                registradas++;
            }

            if (registradas > 0)
            {
                await _context.SaveChangesAsync();
                await _auditoria.RegistrarAsync(
                    "Entregas",
                    "Crear multiple",
                    $"Se registraron {registradas} entregas multiples para la fecha {hoy:dd/MM/yyyy}.",
                    nameof(Entregas));
            }

            if (registradas > 0)
                TempData["MensajeExito"] = $"Se registraron {registradas} entrega(s) exitosamente para la fecha {hoy:dd/MM/yyyy}.";
            if (yaRecibieron > 0)
                TempData["MensajeInfo"] = $"{yaRecibieron} beneficiario(s) ya habían recibido alimentos este mes y no se registraron.";
            if (registradas == 0 && yaRecibieron == 0)
                TempData["MensajeInfo"] = "No se realizó ningún registro.";

            return RedirectToAction(nameof(ControlEntrega));
        }

        [HttpGet]
        public async Task<IActionResult> MenuRecibido()
        {
            var entregasAgrupadas = await _context.Entregas
                .GroupBy(e => e.fecha_Entre.Date)
                .Select(g => new FechaEntregaVM
                {
                    FechaEntrega = g.Key,
                    TotalEntregas = g.Count()
                })
                .OrderByDescending(vm => vm.FechaEntrega)
                .ToListAsync();
            return View(entregasAgrupadas);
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
        public async Task<IActionResult> SeleccionarFechaReporte(string fechaFiltro)
        {
            var query = _context.Entregas.AsQueryable();

            if (!string.IsNullOrEmpty(fechaFiltro))
            {
                if (DateTime.TryParse(fechaFiltro, out DateTime fechaSeleccionada))
                {
                    query = query.Where(e => e.fecha_Entre.Date == fechaSeleccionada.Date);
                }
            }
            var vmFechas = await query
                .GroupBy(e => e.fecha_Entre.Date)
                .Select(g => new FechaEntregaVM
                {
                    FechaEntrega = g.Key,
                    TotalEntregas = g.Count()
                })
                .OrderByDescending(vm => vm.FechaEntrega)
                .ToListAsync();
            return View(vmFechas);
        }

        [HttpGet]
        public async Task<IActionResult> VerReporteEntrega(string fecha)
        {
            if (string.IsNullOrEmpty(fecha) || !DateTime.TryParse(fecha, out DateTime fechaSeleccionada))
            {
                TempData["ErrorMessage"] = "La fecha de reporte es inválida o no fue seleccionada.";
                return RedirectToAction("SeleccionarFechaReporte");
            }
            var entregasFiltradas = await _context.Entregas
                .Include(e => e.Empadronados)
                .Where(e => e.fecha_Entre.Date == fechaSeleccionada.Date)
                .Select(e => new ReporteEntregasVM
                {
                    Nombre = e.Empadronados.nombre_Empadro,
                    Apellido = e.Empadronados.apellido_Empadro,
                    DNI = e.Empadronados.DNI_Empadro,
                    CantidadPersonas = e.Empadronados.cantiperso_Empadro,
                    FechaEntrega = e.fecha_Entre
                })
                .ToListAsync();
            ViewData["FechaReporte"] = fechaSeleccionada.ToString("dd MMMM yyyy");
            return View(entregasFiltradas);
        }
        private static PdfPCell GetCell(string content, Font font, int hAlignment = Element.ALIGN_LEFT, float padding = 5f, BaseColor? backgroundColor = null, BaseColor? borderColor = null, float borderWidth = 0.5f, float minHeight = 0f, int colSpan = 1)
        {
            var finalBorderColor = borderColor ?? BaseColor.Black;
            var cell = new PdfPCell(new Phrase(content, font))
            {
                HorizontalAlignment = hAlignment,
                VerticalAlignment = Element.ALIGN_MIDDLE,
                PaddingLeft = 3f,
                PaddingRight = 3f,
                PaddingTop = padding * 0.5f,
                PaddingBottom = padding * 0.5f,
                BorderColor = finalBorderColor,
                BorderWidth = borderWidth,
                MinimumHeight = minHeight,
                Colspan = colSpan,
                UseBorderPadding = true
            };

            if (backgroundColor != null)
            {
                cell.BackgroundColor = backgroundColor;
            }
            return cell;
        }
        [HttpGet]
        public IActionResult PedirResolucionPDF(DateTime fecha)
        {
            ViewBag.FechaReporte = fecha.ToString("yyyy-MM-dd");
            ViewBag.FechaReporteFormateada = fecha.ToString("dd MMMM yyyy");

            return View("PedirResolucionPDF");
        }


        [HttpPost]

        public async Task<IActionResult> GenerarPDFConResolucion(string fechaString, string resolucion)
        {
            if (string.IsNullOrEmpty(fechaString) || !DateTime.TryParse(fechaString, out DateTime fecha))
            {
                TempData["MensajeError"] = "Error: La fecha del reporte es inválida.";
                return RedirectToAction("VerReporteEntrega"); 
            }

            if (string.IsNullOrWhiteSpace(resolucion))
            {
                TempData["MensajeError"] = "Debe ingresar el número de la Resolución Jefatural.";
                return RedirectToAction(nameof(PedirResolucionPDF), new { fecha = fechaString });
            }

            return await GenerarPDFEntrega(fecha, resolucion.Trim());
        }
        [HttpGet]
        public async Task<IActionResult> GenerarExcelKitsChakipa(DateTime fecha)
        {
            try
            {
                var entregasDelDia = await _context.Entregas
                    .Include(e => e.Empadronados)
                    .Where(e => e.fecha_Entre.Date == fecha.Date)
                    .ToListAsync();
                if (!entregasDelDia.Any())
                {
                    TempData["MensajeError"] = $"No se encontraron entregas para la fecha {fecha:dd/MM/yyyy}.";
                    return RedirectToAction("VerReporteEntrega", "Reporte", new { fecha = fecha.ToString("yyyy-MM-dd") });
                }
                var entregaIds = entregasDelDia.Select(e => e.Id_Entre).ToList();

                var detalleSalidasConFamilia = await _context.DetalleSalidas
                    .Include(ds => ds.SalidaAlimento)
                    .Include(ds => ds.Alimento).ThenInclude(a => a.CategoriasAli)
                    .Where(ds => entregaIds.Contains(ds.Id_Entre))
                    .ToListAsync();
                var totalJefesUnicos = entregasDelDia.Count;
                var totalFamiliaresAyudados = entregasDelDia.Sum(e => e.Empadronados.cantiperso_Empadro);
                var datosAgrupados = new List<ReporteKitsAgregadoVM>();
                decimal pesoTotalGlobal = 0m;
                decimal totalToneladas = 0m;

                if (detalleSalidasConFamilia.Any())
                {
                    datosAgrupados = detalleSalidasConFamilia
                        .GroupBy(ds => new
                        {
                            Categoria = ds.Alimento.CategoriasAli.Nombre_Categoria,
                            Alimento = ds.Alimento.NombreAlimento,
                            PesoUnitario = ds.Peso
                        })
                        .Select(g =>
                        {
                            var pesoTotalCalculado = g.Key.PesoUnitario * totalJefesUnicos;

                            return new ReporteKitsAgregadoVM
                            {
                                Categoria = g.Key.Categoria,
                                Alimento = g.Key.Alimento,
                                PesoPorUnidad = g.Key.PesoUnitario,
                                PesoTotalConsolidado = pesoTotalCalculado,
                            };
                        })
                        .OrderBy(k => k.Categoria)
                        .ThenBy(k => k.Alimento)
                        .ToList();

                    pesoTotalGlobal = datosAgrupados.Sum(item => item.PesoTotalConsolidado);
                    totalToneladas = pesoTotalGlobal / 1000m;
                }
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Reporte");
                    int row = 1;
                    int col;
                    worksheet.Cell(row, 1).Value = "Reporte : Entrega Kits Chakipa";
                    worksheet.Range(row, 1, row, 4).Merge();
                    worksheet.Cell(row, 1).Style.Font.Bold = true;
                    worksheet.Cell(row, 1).Style.Font.FontSize = 14;
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    row++;
                    worksheet.Cell(row, 1).Value = $"Fecha: {fecha:dd/MM/yyyy}";
                    worksheet.Range(row, 1, row, 4).Merge();
                    worksheet.Cell(row, 1).Style.Font.Bold = true;
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    row++;
                    row++;
                    int startMetricRow = row;
                    worksheet.Cell(row, 1).Value = "ENTREGAS FAMILIAS";
                    worksheet.Range(row, 1, row, 4).Merge();
                    worksheet.Cell(row, 1).Style.Font.Bold = true;
                    worksheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D3D3D3");
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                    worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    row++;
                    col = 1;
                    worksheet.Cell(row, col).Value = "JEFES DE FAMILIA";
                    worksheet.Range(row, 1, row, 3).Merge();
                    worksheet.Cell(row, 4).Value = totalJefesUnicos;
                    worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                    worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    row++;
                    col = 1;
                    worksheet.Cell(row, col).Value = "TOTAL DE PERSONAS BENEFICIADAS";
                    worksheet.Range(row, 1, row, 3).Merge();
                    worksheet.Cell(row, 4).Value = totalFamiliaresAyudados;
                    worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                    worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    var metricTableRange = worksheet.Range(startMetricRow, 1, row, 4);
                    metricTableRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    row++;
                    row++;

                    if (datosAgrupados.Any())
                    {
                        var headerRange = worksheet.Range(row, 1, row, 4);
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#A52A2A");
                        headerRange.Style.Font.FontColor = XLColor.White;
                        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        headerRange.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                        headerRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                        worksheet.Cell(row, 1).Value = "CATEGORIA O PROVEEDOR";
                        worksheet.Cell(row, 2).Value = "ALIMENTO";
                        worksheet.Cell(row, 3).Value = "PESO POR UNIDAD";
                        worksheet.Cell(row, 4).Value = "PESO TOTAL ENTREGADO (Kg)";
                        int startDataRow = row + 1;
                        foreach (var item in datosAgrupados)
                        {
                            row++;
                            worksheet.Cell(row, 1).Value = item.Categoria;
                            worksheet.Cell(row, 2).Value = item.Alimento;
                            worksheet.Cell(row, 3).Value = item.PesoPorUnidad;
                            worksheet.Cell(row, 4).Value = item.PesoTotalConsolidado;
                            worksheet.Cell(row, 3).Style.NumberFormat.Format = "0.00";
                            worksheet.Cell(row, 4).Style.NumberFormat.Format = "0.00";
                            worksheet.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                            worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                        }
                        var dataRange = worksheet.Range(startDataRow, 1, row, 4);
                        dataRange.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                        row++;
                        row++;
                        var totalPesoRange = worksheet.Range(row, 1, row, 4);
                        worksheet.Cell(row, 1).Value = "TOTAL DE ALIMENTOS ENTREGADOS (KG)";
                        worksheet.Cell(row, 1).Style.Font.Bold = true;
                        worksheet.Cell(row, 4).Value = pesoTotalGlobal;
                        worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Cell(row, 4).Style.NumberFormat.Format = "0.00";
                        worksheet.Range(row, 1, row, 3).Merge();
                        worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                        worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                        worksheet.Range(row, 1, row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F0F0");
                        row++;
                        var totalToneladasRange = worksheet.Range(row, 1, row, 4);
                        worksheet.Cell(row, 1).Value = "TOTAL DE ALIMENTOS ENTREGADOS (TN)";
                        worksheet.Cell(row, 1).Style.Font.Bold = true;
                        worksheet.Cell(row, 4).Value = totalToneladas;
                        worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Cell(row, 4).Style.NumberFormat.Format = "0.000";
                        worksheet.Range(row, 1, row, 3).Merge();
                        worksheet.Range(row, 1, row, 4).Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
                        worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                        worksheet.Range(row, 1, row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#E0E0E0");
                    }
                    else
                    {
                        worksheet.Cell(row, 1).Value = "ADVERTENCIA: No se encontraron DetalleSalidas (Kits) para las entregas de este día.";
                        worksheet.Range(row, 1, row, 4).Merge();
                        worksheet.Range(row, 1, row, 4).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    }
                    worksheet.Columns().AdjustToContents();
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        var fileName = $"Entrega_Kits_Chakipa_Consolidado_{fecha:yyyy-MM-dd}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al generar el Excel nativo consolidado: {ex.Message}");
                TempData["MensajeError"] = "Ocurrió un error al generar el reporte de Excel. Verifique la inyección del DbContext y las relaciones de la base de datos.";
                return RedirectToAction("VerReporteEntrega", "Reporte", new { fecha = fecha.ToString("yyyy-MM-dd") });
            }
        }

        public async Task<IActionResult> GenerarPDFEntrega(DateTime fecha, string resolucion)
        {
            const int RowsPerPage = 13;
            var entregasDelDia = await _context.Entregas
                .Include(e => e.Empadronados)
                .Where(e => e.fecha_Entre.Date == fecha.Date)
                .OrderBy(e => e.Id_Entre)
                .Select(e => new ReporteEntregasVM
                {
                    DNI = e.Empadronados.DNI_Empadro,
                    Nombre = e.Empadronados.nombre_Empadro,
                    Apellido = e.Empadronados.apellido_Empadro,
                    CantidadPersonas = e.Empadronados.cantiperso_Empadro,
                    FechaEntrega = e.fecha_Entre
                })
                .ToListAsync();
            if (!entregasDelDia.Any())
            {
                TempData["MensajeError"] = "No se encontraron entregas para la fecha seleccionada.";
                return RedirectToAction("VerReporteEntrega", new { fecha = fecha.ToString("yyyy-MM-dd") });
            }
            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4.Rotate(), 20, 20, 15, 10);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();
                var rojoBanco = new BaseColor(192, 0, 0);
                var negro = BaseColor.Black;
                var amarilloEncabezado = new BaseColor(255, 220, 0);
                var azulCorreo = new BaseColor(5, 98, 193);
                var fontTituloSmall = FontFactory.GetFont("Arial", 10f, Font.BOLD, negro);
                var fontTituloMedium = FontFactory.GetFont("Arial", 11f, Font.BOLD, negro);
                var fontTituloLarge = FontFactory.GetFont("Arial", 13f, Font.BOLD, rojoBanco);
                var fontTituloLarge2 = FontFactory.GetFont("Arial", 13f, Font.BOLD, negro);
                var fontSubTituloHeader = FontFactory.GetFont("Arial", 9, Font.NORMAL, negro);
                var fontTituloVulnerable = FontFactory.GetFont("Arial", 9, Font.BOLD, negro);
                var fontTablaHeader = FontFactory.GetFont("Arial", 10f, Font.BOLD, negro);
                var fontTablaCelda = FontFactory.GetFont("Arial", 12f, Font.NORMAL, negro);
                var fontContactoRojo = FontFactory.GetFont("Arial", 8, Font.NORMAL, rojoBanco);
                var fontEmailAzul = FontFactory.GetFont("Arial", 8, Font.UNDERLINE, azulCorreo);
                var separadorEntrega = new LineSeparator(1.5f, 50f, rojoBanco, Element.ALIGN_LEFT, 0f);
                float minHeightForDataRows = 31f;
                float firmaMinHeight = 33f;
                float dataPadding = 1f;
                int totalRecords = entregasDelDia.Count;
                int totalPages = (int)Math.Ceiling((double)totalRecords / RowsPerPage);
                for (int page = 0; page < totalPages; page++)
                {
                    if (page > 0)
                    {
                        doc.NewPage();
                    }
                    int startIndex = page * RowsPerPage;
                    int endIndex = Math.Min(startIndex + RowsPerPage, totalRecords);
                    int currentRecordsCount = endIndex - startIndex;
                    PdfPTable headerTable = new PdfPTable(3);
                    headerTable.WidthPercentage = 100;
                    headerTable.SetWidths(new float[] { 0.37f, 1.0f, 3.43f });
                    headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
                    headerTable.DefaultCell.VerticalAlignment = Element.ALIGN_TOP;
                    headerTable.SpacingAfter = 3f;

                    headerTable.AddCell(new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER, Padding = 0f });

                    PdfPCell logoDateCell = new PdfPCell()
                    {
                        Border = Rectangle.NO_BORDER,
                        Padding = 1f,
                        VerticalAlignment = Element.ALIGN_TOP
                    };
                    string imagePath = Path.Combine(_hostingEnvironment.WebRootPath, "imagen", "Log_Ban_Ali.jpg");
                    if (System.IO.File.Exists(imagePath))
                    {
                        iTextSharp.text.Image logo = iTextSharp.text.Image.GetInstance(imagePath);
                        logo.ScaleAbsolute(120f, 52.5f);
                        logo.Alignment = Element.ALIGN_LEFT;
                        logoDateCell.AddElement(logo);
                    }
                    else
                    {
                        logoDateCell.AddElement(new Phrase("Banco de Alimentos Cajamarca", fontTituloMedium));
                    }
                    logoDateCell.AddElement(new Phrase("FECHA: " + fecha.ToString("dd/MM/yyyy"), fontSubTituloHeader));
                    headerTable.AddCell(logoDateCell);
                    PdfPCell titleCell = new PdfPCell()
                    {
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_LEFT,
                        Padding = 2f,
                        VerticalAlignment = Element.ALIGN_TOP
                    };
                    float indent1 = 44f;
                    float indent2 = 30f;
                    float indent3 = -25f;
                    Paragraph pTitulo1 = new Paragraph();
                    Chunk chunk1 = new Chunk("ENTREGA DE DONACIÓN POR JEFE DE FAMILIA ", fontTituloSmall);
                    Chunk chunk2 = new Chunk("-PROGRAMA CHAKIPA", fontTituloLarge2);
                    pTitulo1.Add(chunk1);
                    pTitulo1.Add(chunk2);
                    pTitulo1.FirstLineIndent = indent1;
                    pTitulo1.Alignment = Element.ALIGN_LEFT;
                    titleCell.AddElement(pTitulo1);

                    // 🛑 MODIFICACIÓN CLAVE 2:
                    // Usar el parámetro 'resolucion' en el título.
                    Paragraph pTitulo2 = new Paragraph($"{resolucion} ", fontTituloMedium);

                    pTitulo2.FirstLineIndent = indent2;
                    pTitulo2.Alignment = Element.ALIGN_LEFT;
                    titleCell.AddElement(pTitulo2);

                    Paragraph pEntrega = new Paragraph();
                    pEntrega.SpacingBefore = 2f;
                    pEntrega.IndentationLeft = indent3;
                    pEntrega.Add(new Chunk("ENTREGA DE ", fontTituloLarge));
                    pEntrega.Add(new Chunk(separadorEntrega));
                    titleCell.AddElement(pEntrega);
                    headerTable.AddCell(titleCell);
                    doc.Add(headerTable);
                    PdfPTable dataTable = new PdfPTable(5);
                    dataTable.WidthPercentage = 85;
                    dataTable.HorizontalAlignment = Element.ALIGN_CENTER;
                    dataTable.SpacingBefore = 5f;
                    dataTable.SetWidths(new float[] { 0.10f, 0.6f, 0.6f, 0.5f, 0.5f });
                    PdfPCell cellNo = GetCell("Nº", fontTablaHeader, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f);
                    cellNo.Rowspan = 2;
                    dataTable.AddCell(cellNo);
                    dataTable.AddCell(GetCell("POBLACIÓN VULNERABLE", fontTituloVulnerable, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f, 0f, 2));
                    PdfPCell cellDni = GetCell("DNI", fontTablaHeader, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f);
                    cellDni.Rowspan = 2;
                    dataTable.AddCell(cellDni);
                    PdfPCell cellFirma = GetCell("FIRMA O HUELLA", fontTablaHeader, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f);
                    cellFirma.Rowspan = 2;
                    dataTable.AddCell(cellFirma);
                    dataTable.AddCell(GetCell("APELLIDOS", fontTablaHeader, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f));
                    dataTable.AddCell(GetCell("NOMBRES", fontTablaHeader, Element.ALIGN_CENTER, 5f, amarilloEncabezado, negro, 0.5f));
                    for (int i = 0; i < RowsPerPage; i++)
                    {
                        int globalIndex = startIndex + i;
                        int displayCounter = globalIndex + 1;

                        if (globalIndex < totalRecords)
                        {
                            var item = entregasDelDia[globalIndex];
                            dataTable.AddCell(GetCell(displayCounter.ToString(), fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(item.Apellido, fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(item.Nombre, fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(item.DNI, fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, firmaMinHeight));
                        }
                        else
                        {
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, minHeightForDataRows));
                            dataTable.AddCell(GetCell(" ", fontTablaCelda, Element.ALIGN_CENTER, dataPadding, BaseColor.White, BaseColor.Black, 0.5f, firmaMinHeight));
                        }
                    }
                    doc.Add(dataTable);
                    Paragraph spaceBeforeSolid = new Paragraph();
                    spaceBeforeSolid.SpacingBefore = 8f;
                    doc.Add(spaceBeforeSolid);
                    var solid = new LineSeparator(1f, 40f, rojoBanco, Element.ALIGN_CENTER, 0f);
                    doc.Add(solid);
                    var pDireccion = new Paragraph("Pasaje El Molino 150 (Altura de Cdra. 8 de Jr. Apurímac)", fontContactoRojo);
                    pDireccion.SpacingBefore = 2f;
                    pDireccion.SetLeading(8f, 0f);
                    pDireccion.Alignment = Element.ALIGN_CENTER;
                    doc.Add(pDireccion);

                    var pContacto = new Paragraph();
                    pContacto.Alignment = Element.ALIGN_CENTER;
                    pContacto.SetLeading(8f, 0f);
                    pContacto.Add(new Chunk("Cel. 915187565 Email: ", fontContactoRojo));
                    pContacto.Add(new Chunk("contactanos@bacajamarca.org.pe", fontEmailAzul));
                    doc.Add(pContacto);
                }
                doc.Close();
                byte[] bytes = ms.ToArray();

                return File(bytes, "application/pdf", $"Reporte_Entregas_{fecha:yyyy-MM-dd}_{resolucion.Replace(" ", "_")}.pdf");
            }
        }
    }
}
