using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Banco_Alimentos.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace Banco_Alimentos.Services
{
    public class ChakipaIntelligenceService
    {
        private const int KitSize = 6;
        private readonly AppDBContext _context;

        private static readonly Dictionary<string, Nutrientes> TablaNutricional = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Aceite y grasas"] = new(8840m, 0m, 0m, 1000m, 0m),
            ["Azucar y dulce"] = new(3870m, 0m, 999m, 0m, 0m),
            ["Fideo"] = new(3580m, 125m, 738m, 16m, 25m),
            ["Panaderia"] = new(2650m, 79m, 519m, 34m, 26m),
            ["Menestras"] = new(3360m, 214m, 616m, 12m, 155m),
            ["Carnes rojas"] = new(2180m, 206m, 0m, 148m, 0m),
            ["Carnes blancas"] = new(1650m, 215m, 0m, 87m, 0m),
            ["Lacteos"] = new(610m, 32m, 48m, 36m, 0m),
            ["Salsas"] = new(800m, 20m, 150m, 10m, 30m),
            ["Vegetales y hojas"] = new(250m, 20m, 55m, 3m, 35m),
            ["Otros almidones"] = new(3620m, 67m, 794m, 9m, 55m),
        };

        private static readonly Dictionary<string, decimal> RequerimientosMinimos = new(StringComparer.OrdinalIgnoreCase)
        {
            ["kcal"] = 8000m,
            ["proteina"] = 150m,
            ["carbohidrato"] = 800m,
            ["grasa"] = 100m,
            ["fibra"] = 50m,
        };

        public ChakipaIntelligenceService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<InteligenciaChakipaVM> CrearVistaInicialAsync(DateTime? fechaObjetivo = null)
        {
            var inventario = await ObtenerInventarioPorCategoriaAsync();
            var historico = await ObtenerHistoricoDemandaAsync();

            return new InteligenciaChakipaVM
            {
                FechaObjetivo = fechaObjetivo?.Date ?? DateTime.Today.AddDays(3),
                TotalCategoriasInventario = inventario.Count,
                TotalEntregasHistoricas = historico.Sum(h => h.Entregas),
                TotalJornadasHistoricas = historico.Count,
                CategoriasSinTablaNutricional = inventario
                    .Where(i => !TieneTablaNutricional(i.Categoria))
                    .Select(i => i.Categoria)
                    .OrderBy(i => i)
                    .ToList()
            };
        }

        public async Task<InteligenciaChakipaVM> EjecutarAsync(DateTime fechaObjetivo)
        {
            var vm = await CrearVistaInicialAsync(fechaObjetivo);
            var inventario = await ObtenerInventarioPorCategoriaAsync();
            var historico = await ObtenerHistoricoDemandaAsync();
            var totalPersonasRegistradas = await _context.Empadronados.SumAsync(e => (int?)e.cantiperso_Empadro) ?? 0;

            var prediccion = CalcularPrediccion(historico, fechaObjetivo.Date, totalPersonasRegistradas);
            var resultado = ConstruirRecomendacion(inventario, prediccion);
            resultado.FechaObjetivo = fechaObjetivo.Date;

            vm.Resultado = resultado;
            return vm;
        }

        private ChakipaResultadoVM ConstruirRecomendacion(List<InventarioCategoria> inventario, PrediccionDemanda prediccion)
        {
            var candidatos = inventario
                .Where(i => TieneTablaNutricional(i.Categoria))
                .Select(i => new CandidatoCategoria(
                    CategoriaCanonica(i.Categoria),
                    i.Categoria,
                    i.StockKg,
                    i.Items,
                    TablaNutricional[CategoriaCanonica(i.Categoria)],
                    PuntajeCategoria(CategoriaCanonica(i.Categoria))))
                .GroupBy(i => i.CategoriaCanonica)
                .Select(g => g.OrderByDescending(x => x.StockKg).First())
                .OrderByDescending(i => i.Puntaje)
                .ToList();

            var advertencias = new List<string>();
            if (candidatos.Count < KitSize)
            {
                advertencias.Add($"Solo hay {candidatos.Count} categorias con tabla nutricional. Se requieren {KitSize} para un kit completo.");
            }

            var requeridoKg = Math.Max(1, prediccion.BeneficiariosEstimados);
            var ideal = SeleccionarMejorCombo(candidatos, false, requeridoKg);
            var disponible = SeleccionarMejorCombo(candidatos, true, requeridoKg);

            var baseItems = ideal?.Items ?? disponible?.Items ?? candidatos.Take(KitSize).ToList();
            var finalItems = new List<CandidatoCategoria>();
            var sustituciones = new List<ChakipaSustitucionVM>();

            foreach (var item in baseItems)
            {
                if (item.StockKg >= requeridoKg)
                {
                    finalItems.Add(item);
                    continue;
                }

                var sustituto = BuscarSustituto(item, candidatos, finalItems, baseItems, requeridoKg);
                if (sustituto == null)
                {
                    finalItems.Add(item);
                    sustituciones.Add(new ChakipaSustitucionVM
                    {
                        CategoriaOriginal = item.NombreCategoria,
                        StockOriginalKg = item.StockKg,
                        CategoriaSustituta = null,
                        Similitud = 0m,
                        Motivo = "Stock insuficiente y sin sustituto disponible."
                    });
                    continue;
                }

                finalItems.Add(sustituto);
                sustituciones.Add(new ChakipaSustitucionVM
                {
                    CategoriaOriginal = item.NombreCategoria,
                    StockOriginalKg = item.StockKg,
                    CategoriaSustituta = sustituto.NombreCategoria,
                    Similitud = CalcularSimilitud(item.CategoriaCanonica, sustituto.CategoriaCanonica),
                    Motivo = "Stock insuficiente para la demanda estimada."
                });
            }

            foreach (var extra in candidatos.Where(c => c.StockKg >= requeridoKg && finalItems.All(f => f.CategoriaCanonica != c.CategoriaCanonica)))
            {
                if (finalItems.Count >= KitSize) break;
                finalItems.Add(extra);
            }

            finalItems = finalItems
                .GroupBy(i => i.CategoriaCanonica)
                .Select(g => g.First())
                .Take(KitSize)
                .ToList();

            var cobertura = CalcularCobertura(finalItems);
            var todosConStock = finalItems.Count == KitSize && finalItems.All(i => i.StockKg >= requeridoKg);
            var nutricionOk = cobertura.Any() && cobertura.All(c => c.Cumple);

            if (!todosConStock)
            {
                advertencias.Add("El inventario actual no cubre completamente la demanda estimada para todas las categorias del kit.");
            }
            if (!nutricionOk)
            {
                advertencias.Add("La cobertura nutricional minima no se alcanza con las categorias disponibles.");
            }

            var capacidadKits = finalItems.Count == KitSize
                ? Math.Max(0, (int)Math.Floor(finalItems.Min(i => i.StockKg)))
                : 0;
            var categoriaLimitante = finalItems.Count == KitSize
                ? finalItems.OrderBy(i => i.StockKg).FirstOrDefault()?.NombreCategoria
                : null;

            return new ChakipaResultadoVM
            {
                BeneficiariosEstimados = prediccion.BeneficiariosEstimados,
                CapacidadKitsPorInventario = capacidadKits,
                DemandaCubiertaPorInventario = capacidadKits >= prediccion.BeneficiariosEstimados,
                CategoriaLimitanteInventario = categoriaLimitante,
                MetodoPrediccion = prediccion.Metodo,
                MuestrasHistoricas = prediccion.MuestrasHistoricas,
                Mae = prediccion.Mae,
                Rmse = prediccion.Rmse,
                R2 = prediccion.R2,
                EstadoOptimizacion = todosConStock && nutricionOk
                    ? "Kit factible con inventario actual"
                    : "Kit con restricciones pendientes",
                PuntajeNutricional = Math.Round(finalItems.Sum(i => i.Puntaje), 4),
                KitIdeal = ConvertirKit(baseItems, requeridoKg, finalItems),
                KitFinal = ConvertirKit(finalItems, requeridoKg, finalItems, sustituciones),
                Sustituciones = sustituciones,
                CoberturaNutricional = cobertura,
                Advertencias = advertencias
            };
        }

        private async Task<List<InventarioCategoria>> ObtenerInventarioPorCategoriaAsync()
        {
            var alimentos = await _context.Alimentos
                .AsNoTracking()
                .Where(a => a.EsInventario)
                .Include(a => a.CategoriasAli)
                .Include(a => a.DetalleSalidas)
                .ToListAsync();

            var items = alimentos
                .Select(a =>
                {
                    var usado = a.DetalleSalidas?.Sum(d => d.Peso) ?? 0m;
                    var disponible = Math.Max(0m, a.Peso - usado);
                    return new InventarioItem(
                        a.Id_Alimento,
                        a.NombreAlimento,
                        a.CategoriasAli?.Nombre_Categoria ?? "Sin categoria",
                        disponible,
                        a.Vencimiento);
                })
                .Where(i => i.DisponibleKg > 0)
                .ToList();

            return items
                .GroupBy(i => i.Categoria)
                .Select(g => new InventarioCategoria(
                    g.Key,
                    g.Sum(i => i.DisponibleKg),
                    g.OrderByDescending(i => i.DisponibleKg).ThenBy(i => i.Vencimiento).ToList()))
                .OrderBy(i => i.Categoria)
                .ToList();
        }

        private async Task<List<PuntoDemanda>> ObtenerHistoricoDemandaAsync()
        {
            var entregas = await _context.Entregas
                .AsNoTracking()
                .Include(e => e.Empadronados)
                .ToListAsync();

            return entregas
                .GroupBy(e => e.fecha_Entre.Date)
                .Select(g => new PuntoDemanda(
                    g.Key,
                    g.Sum(e => Math.Max(1, e.Empadronados?.cantiperso_Empadro ?? 1)),
                    g.Count()))
                .OrderBy(p => p.Fecha)
                .ToList();
        }

        private static PrediccionDemanda CalcularPrediccion(List<PuntoDemanda> historico, DateTime fechaObjetivo, int totalPersonasRegistradas)
        {
            if (!historico.Any())
            {
                return new PrediccionDemanda(
                    Math.Max(1, totalPersonasRegistradas),
                    "Sin historial: total de personas registradas",
                    0, 0m, 0m, 0m);
            }

            if (historico.Count < 4)
            {
                var promedio = historico.Average(h => h.Beneficiarios);
                return new PrediccionDemanda(
                    Math.Max(1, (int)Math.Round(promedio)),
                    "Promedio historico simple",
                    historico.Count, 0m, 0m, 0m);
            }

            var estimado = PredecirDesdeHistorial(historico, fechaObjetivo);
            var metricas = CalcularMetricas(historico);

            return new PrediccionDemanda(
                estimado,
                "Modelo operacional ponderado por historial, dia de semana y tendencia",
                historico.Count,
                metricas.Mae,
                metricas.Rmse,
                metricas.R2);
        }

        private static int PredecirDesdeHistorial(List<PuntoDemanda> historico, DateTime fechaObjetivo)
        {
            var ordenado = historico.OrderBy(h => h.Fecha).ToList();
            var ultimos3 = ordenado.TakeLast(Math.Min(3, ordenado.Count)).Average(h => h.Beneficiarios);
            var desde30 = fechaObjetivo.AddDays(-30);
            var ventana30 = ordenado.Where(h => h.Fecha >= desde30).ToList();
            var promedio30 = ventana30.Any() ? ventana30.Average(h => h.Beneficiarios) : ordenado.Average(h => h.Beneficiarios);
            var mismoDia = ordenado.Where(h => h.Fecha.DayOfWeek == fechaObjetivo.DayOfWeek).ToList();
            var promedioDia = mismoDia.Any() ? mismoDia.Average(h => h.Beneficiarios) : ultimos3;
            var tendencia = CalcularTendencia(ordenado, fechaObjetivo);

            var estimado = (0.45 * ultimos3) + (0.25 * promedio30) + (0.20 * promedioDia) + (0.10 * tendencia);
            return Math.Max(1, (int)Math.Round(estimado));
        }

        private static double CalcularTendencia(List<PuntoDemanda> historico, DateTime fechaObjetivo)
        {
            var ventana = historico.TakeLast(Math.Min(10, historico.Count)).ToList();
            if (ventana.Count < 2) return historico.Last().Beneficiarios;

            var xProm = ventana.Average(p => (p.Fecha - ventana.First().Fecha).TotalDays);
            var yProm = ventana.Average(p => (double)p.Beneficiarios);
            var numerador = ventana.Sum(p => ((p.Fecha - ventana.First().Fecha).TotalDays - xProm) * ((double)p.Beneficiarios - yProm));
            var denominador = ventana.Sum(p => Math.Pow((p.Fecha - ventana.First().Fecha).TotalDays - xProm, 2));

            if (denominador == 0) return yProm;

            var pendiente = numerador / denominador;
            var diasObjetivo = (fechaObjetivo - ventana.First().Fecha).TotalDays;
            return Math.Max(1, yProm + pendiente * (diasObjetivo - xProm));
        }

        private static MetricasPrediccion CalcularMetricas(List<PuntoDemanda> historico)
        {
            var errores = new List<double>();
            var reales = new List<double>();
            var predichos = new List<double>();

            for (var i = 4; i < historico.Count; i++)
            {
                var entrenamiento = historico.Take(i).ToList();
                var pred = PredecirDesdeHistorial(entrenamiento, historico[i].Fecha);
                var real = historico[i].Beneficiarios;
                errores.Add(real - pred);
                reales.Add(real);
                predichos.Add(pred);
            }

            if (!errores.Any()) return new MetricasPrediccion(0m, 0m, 0m);

            var mae = errores.Average(e => Math.Abs(e));
            var rmse = Math.Sqrt(errores.Average(e => e * e));
            var promedioReal = reales.Average();
            var ssTot = reales.Sum(r => Math.Pow(r - promedioReal, 2));
            var ssRes = reales.Zip(predichos, (r, p) => Math.Pow(r - p, 2)).Sum();
            var r2 = ssTot == 0 ? 0 : 1 - (ssRes / ssTot);

            return new MetricasPrediccion(
                Math.Round((decimal)mae, 2),
                Math.Round((decimal)rmse, 2),
                Math.Round((decimal)r2, 4));
        }

        private static ComboResultado? SeleccionarMejorCombo(List<CandidatoCategoria> candidatos, bool exigirStock, int requeridoKg)
        {
            if (candidatos.Count < KitSize) return null;

            ComboResultado? mejorNutricional = null;
            ComboResultado? mejorGeneral = null;

            foreach (var combo in Combinar(candidatos, KitSize))
            {
                if (exigirStock && combo.Any(c => c.StockKg < requeridoKg)) continue;

                var cobertura = CalcularCobertura(combo);
                var cumpleNutricion = cobertura.All(c => c.Cumple);
                var score = combo.Sum(c => c.Puntaje);
                var resultado = new ComboResultado(combo, score, cumpleNutricion);

                if (mejorGeneral == null || resultado.Score > mejorGeneral.Score)
                {
                    mejorGeneral = resultado;
                }

                if (cumpleNutricion && (mejorNutricional == null || resultado.Score > mejorNutricional.Score))
                {
                    mejorNutricional = resultado;
                }
            }

            return mejorNutricional ?? mejorGeneral;
        }

        private static IEnumerable<List<T>> Combinar<T>(List<T> items, int cantidad)
        {
            var resultado = new List<T>();

            IEnumerable<List<T>> Recurse(int inicio, int restantes)
            {
                if (restantes == 0)
                {
                    yield return resultado.ToList();
                    yield break;
                }

                for (var i = inicio; i <= items.Count - restantes; i++)
                {
                    resultado.Add(items[i]);
                    foreach (var combo in Recurse(i + 1, restantes - 1))
                    {
                        yield return combo;
                    }
                    resultado.RemoveAt(resultado.Count - 1);
                }
            }

            return Recurse(0, cantidad);
        }

        private static List<ChakipaCoberturaNutricionalVM> CalcularCobertura(List<CandidatoCategoria> items)
        {
            if (!items.Any()) return new List<ChakipaCoberturaNutricionalVM>();

            var totales = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                ["kcal"] = items.Sum(i => i.Nutrientes.Kcal),
                ["proteina"] = items.Sum(i => i.Nutrientes.Proteina),
                ["carbohidrato"] = items.Sum(i => i.Nutrientes.Carbohidrato),
                ["grasa"] = items.Sum(i => i.Nutrientes.Grasa),
                ["fibra"] = items.Sum(i => i.Nutrientes.Fibra),
            };

            return RequerimientosMinimos.Select(r => new ChakipaCoberturaNutricionalVM
            {
                Nutriente = r.Key,
                Total = Math.Round(totales[r.Key], 1),
                Minimo = r.Value,
                Unidad = r.Key == "kcal" ? "kcal" : "g",
                Cumple = totales[r.Key] >= r.Value
            }).ToList();
        }

        private static CandidatoCategoria? BuscarSustituto(
            CandidatoCategoria original,
            List<CandidatoCategoria> candidatos,
            List<CandidatoCategoria> finalItems,
            List<CandidatoCategoria> baseItems,
            int requeridoKg)
        {
            var ocupados = finalItems.Select(i => i.CategoriaCanonica)
                .Concat(baseItems.Where(i => i.CategoriaCanonica != original.CategoriaCanonica).Select(i => i.CategoriaCanonica))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return candidatos
                .Where(c => c.StockKg >= requeridoKg)
                .Where(c => c.CategoriaCanonica != original.CategoriaCanonica)
                .Where(c => !ocupados.Contains(c.CategoriaCanonica))
                .OrderByDescending(c => CalcularSimilitud(original.CategoriaCanonica, c.CategoriaCanonica))
                .ThenByDescending(c => c.Puntaje)
                .FirstOrDefault();
        }

        private static List<ChakipaKitItemVM> ConvertirKit(
            List<CandidatoCategoria> items,
            int requeridoKg,
            List<CandidatoCategoria> finalItems,
            List<ChakipaSustitucionVM>? sustituciones = null)
        {
            return items.Select(i =>
            {
                var alimento = i.Items.OrderByDescending(a => a.DisponibleKg).ThenBy(a => a.Vencimiento).FirstOrDefault();
                var sustitucion = sustituciones?.FirstOrDefault(s => s.CategoriaSustituta == i.NombreCategoria);
                return new ChakipaKitItemVM
                {
                    Categoria = i.NombreCategoria,
                    IdAlimento = alimento?.IdAlimento,
                    NombreAlimento = alimento?.NombreAlimento,
                    StockKg = Math.Round(i.StockKg, 2),
                    RequeridoKg = requeridoKg,
                    StockSuficiente = i.StockKg >= requeridoKg,
                    EsSustituto = sustitucion != null,
                    SustituyeA = sustitucion?.CategoriaOriginal
                };
            }).ToList();
        }

        private static decimal PuntajeCategoria(string categoria)
        {
            var nutrientes = TablaNutricional[categoria];
            var kcalMax = TablaNutricional.Values.Max(n => n.Kcal);
            var protMax = TablaNutricional.Values.Max(n => n.Proteina);
            var fibraMax = TablaNutricional.Values.Max(n => n.Fibra);

            return Math.Round(
                (0.40m * nutrientes.Kcal / kcalMax) +
                (0.40m * nutrientes.Proteina / protMax) +
                (0.20m * nutrientes.Fibra / fibraMax),
                4);
        }

        private static decimal CalcularSimilitud(string categoriaA, string categoriaB)
        {
            var a = TablaNutricional[categoriaA];
            var b = TablaNutricional[categoriaB];
            var max = new Nutrientes(
                TablaNutricional.Values.Max(n => n.Kcal),
                TablaNutricional.Values.Max(n => n.Proteina),
                TablaNutricional.Values.Max(n => n.Carbohidrato),
                TablaNutricional.Values.Max(n => n.Grasa),
                TablaNutricional.Values.Max(n => n.Fibra));

            double Dist(decimal x, decimal y, decimal m)
            {
                if (m == 0) return 0;
                return Math.Pow((double)((x - y) / m), 2);
            }

            var distancia = Math.Sqrt(
                Dist(a.Kcal, b.Kcal, max.Kcal) +
                Dist(a.Proteina, b.Proteina, max.Proteina) +
                Dist(a.Carbohidrato, b.Carbohidrato, max.Carbohidrato) +
                Dist(a.Grasa, b.Grasa, max.Grasa) +
                Dist(a.Fibra, b.Fibra, max.Fibra));

            return Math.Round((decimal)(1.0 / (1.0 + distancia)), 4);
        }

        private static bool TieneTablaNutricional(string categoria)
        {
            return TablaNutricional.ContainsKey(CategoriaCanonica(categoria));
        }

        private static string CategoriaCanonica(string categoria)
        {
            var normalizada = Normalizar(categoria);
            return TablaNutricional.Keys.FirstOrDefault(k => Normalizar(k) == normalizada) ?? categoria;
        }

        private static string Normalizar(string valor)
        {
            var formD = valor.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }

            return sb.ToString()
                .Normalize(NormalizationForm.FormC)
                .Replace("á", "a")
                .Replace("é", "e")
                .Replace("í", "i")
                .Replace("ó", "o")
                .Replace("ú", "u")
                .Replace("ñ", "n");
        }

        private record Nutrientes(decimal Kcal, decimal Proteina, decimal Carbohidrato, decimal Grasa, decimal Fibra);
        private record InventarioItem(int IdAlimento, string NombreAlimento, string Categoria, decimal DisponibleKg, DateTime Vencimiento);
        private record InventarioCategoria(string Categoria, decimal StockKg, List<InventarioItem> Items);
        private record PuntoDemanda(DateTime Fecha, int Beneficiarios, int Entregas);
        private record PrediccionDemanda(int BeneficiariosEstimados, string Metodo, int MuestrasHistoricas, decimal Mae, decimal Rmse, decimal R2);
        private record MetricasPrediccion(decimal Mae, decimal Rmse, decimal R2);
        private record CandidatoCategoria(string CategoriaCanonica, string NombreCategoria, decimal StockKg, List<InventarioItem> Items, Nutrientes Nutrientes, decimal Puntaje);
        private record ComboResultado(List<CandidatoCategoria> Items, decimal Score, bool CumpleNutricion);
    }
}
