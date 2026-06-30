using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Microsoft.EntityFrameworkCore;

const string connectionString = "Data Source=localhost; Initial Catalog=BCAJ2025; Integrated Security=True; Trusted_Connection=True; TrustServerCertificate=True";

var seedItems = new[]
{
    new SeedItem("Fideo", "Fideos fortificados", 200, 200m, 3580m),
    new SeedItem("Menestras", "Lentejas secas", 200, 200m, 3360m),
    new SeedItem("Aceite y grasas", "Aceite vegetal", 150, 150m, 8840m),
    new SeedItem("Lacteos", "Leche evaporada", 150, 150m, 610m),
    new SeedItem("Carnes blancas", "Conserva de pollo", 120, 120m, 1650m),
    new SeedItem("Vegetales y hojas", "Mix de verduras", 120, 120m, 250m),
};

var options = new DbContextOptionsBuilder<AppDBContext>()
    .UseSqlServer(connectionString)
    .Options;

await using var context = new AppDBContext(options);

foreach (var item in seedItems)
{
    var categoria = await context.CategoriasAli
        .FirstOrDefaultAsync(c => c.Nombre_Categoria == item.Categoria);

    if (categoria == null)
    {
        categoria = new Categorias { Nombre_Categoria = item.Categoria };
        context.CategoriasAli.Add(categoria);
        await context.SaveChangesAsync();
        Console.WriteLine($"Categoria creada: {categoria.Nombre_Categoria}");
    }
    else
    {
        Console.WriteLine($"Categoria existente: {categoria.Nombre_Categoria}");
    }

    var alimento = await context.Alimentos
        .FirstOrDefaultAsync(a => a.NombreAlimento == item.Alimento && a.ID_Categoria == categoria.ID_Categoria);

    if (alimento == null)
    {
        alimento = new Alimento
        {
            NombreAlimento = item.Alimento,
            ID_Categoria = categoria.ID_Categoria,
            Unidad = item.Unidades,
            Peso = item.PesoKg,
            Calorias = item.Calorias,
            Vencimiento = DateTime.Today.AddMonths(6),
            EsInventario = true
        };

        context.Alimentos.Add(alimento);
        await context.SaveChangesAsync();
        Console.WriteLine($"  Alimento creado: {alimento.NombreAlimento} - {alimento.Peso} kg");
    }
    else
    {
        alimento.Unidad = item.Unidades;
        alimento.Peso = item.PesoKg;
        alimento.Calorias = item.Calorias;
        alimento.Vencimiento = DateTime.Today.AddMonths(6);
        alimento.EsInventario = true;
        await context.SaveChangesAsync();
        Console.WriteLine($"  Alimento actualizado: {alimento.NombreAlimento} - {alimento.Peso} kg");
    }
}

Console.WriteLine("Carga de categorias e inventario completada.");

record SeedItem(string Categoria, string Alimento, int Unidades, decimal PesoKg, decimal Calorias);
