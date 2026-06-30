using Banco_Alimentos.Data;
using Banco_Alimentos.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

const string dni = "72366194";
const string nombre = "Administrador";
const string password = "123456";
const string connectionString = "Data Source=localhost; Initial Catalog=BCAJ2025; Integrated Security=True; Trusted_Connection=True; TrustServerCertificate=True";

static string HashPassword(string value)
{
    var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
    return Convert.ToBase64String(bytes);
}

var options = new DbContextOptionsBuilder<AppDBContext>()
    .UseSqlServer(connectionString)
    .Options;

await using var context = new AppDBContext(options);
var hash = HashPassword(password);
var cuenta = await context.Cuentas.FirstOrDefaultAsync(c => c.DNI_Cuenta == dni);

if (cuenta == null)
{
    cuenta = new Cuenta
    {
        DNI_Cuenta = dni,
        NombreUsu = nombre,
        PassUsu = hash
    };

    context.Cuentas.Add(cuenta);
    await context.SaveChangesAsync();
    Console.WriteLine($"Usuario creado: Id={cuenta.Id_Cuenta}, DNI={cuenta.DNI_Cuenta}, Nombre={cuenta.NombreUsu}");
}
else
{
    cuenta.NombreUsu = nombre;
    cuenta.PassUsu = hash;
    await context.SaveChangesAsync();
    Console.WriteLine($"Usuario actualizado: Id={cuenta.Id_Cuenta}, DNI={cuenta.DNI_Cuenta}, Nombre={cuenta.NombreUsu}");
}

Console.WriteLine($"Password temporal: {password}");
