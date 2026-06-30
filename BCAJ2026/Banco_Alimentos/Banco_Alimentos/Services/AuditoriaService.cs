using System.Security.Claims;
using Banco_Alimentos.Data;
using Banco_Alimentos.Models;

namespace Banco_Alimentos.Services
{
    public class AuditoriaService
    {
        private readonly AppDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditoriaService(AppDBContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task RegistrarAsync(
            string modulo,
            string accion,
            string descripcion,
            string? entidad = null,
            int? entidadId = null,
            int? idCuenta = null,
            string? dniUsuario = null,
            string? nombreUsuario = null)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            var user = httpContext?.User;

            if (!idCuenta.HasValue)
            {
                var idClaim = user?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(idClaim, out var parsedId))
                {
                    idCuenta = parsedId;
                }
            }

            dniUsuario ??= user?.FindFirstValue("DNI_Cuenta");
            nombreUsuario ??= user?.FindFirstValue(ClaimTypes.Name);

            var log = new LogAuditoria
            {
                FechaHora = DateTime.Now,
                Id_Cuenta = idCuenta,
                DniUsuario = dniUsuario,
                NombreUsuario = nombreUsuario ?? "Usuario no identificado",
                Modulo = modulo,
                Accion = accion,
                Descripcion = descripcion,
                Entidad = entidad,
                EntidadId = entidadId,
                DireccionIp = httpContext?.Connection.RemoteIpAddress?.ToString(),
                Navegador = httpContext?.Request.Headers.UserAgent.ToString()
            };

            _context.LogsAuditoria.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}
