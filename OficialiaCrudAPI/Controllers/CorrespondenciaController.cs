using Microsoft.EntityFrameworkCore;
using OficialiaCrudAPI.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OficialiaCrudAPI.Interfaces;
using OficialiaCrudAPI.Services;
using System;
using System.Threading.Tasks;

namespace OficialiaCrudAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CorrespondenciaController : ControllerBase
    {
        private readonly ICorrespondenciaService _service;
        private readonly AppDataDbContext _context;
        private readonly IComunidadesService _comunidadesService;
        private readonly IAreaService _areaService;
        private readonly IImportanciaService _importanciaService;
        private readonly IStatusService _statusService;
        private readonly UserManager<IdentityUser> _userManager;


        public CorrespondenciaController(ICorrespondenciaService service, IComunidadesService comunidadesService
            , IAreaService areaService, IImportanciaService importanciaService, IStatusService statusService, UserManager<IdentityUser> userManager, AppDataDbContext context)
        {
            _service = service;
            _context = context;
            _comunidadesService = comunidadesService;
            _areaService = areaService;
            _importanciaService = importanciaService;
            _statusService = statusService;
            _userManager = userManager;

        }

        [HttpOptions("registrar")]
        public IActionResult RegistrarOptions()
        {
            Response.Headers.Add("Access-Control-Allow-Origin", "https://oficialia-frontend-login.vercel.app");
            Response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS");
            Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");
            return Ok();
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("seguimiento")]
        public async Task<IActionResult> ObtenerSeguimiento()
        {
            var nombre = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var usuario = string.IsNullOrEmpty(nombre) ? null : await _userManager.FindByNameAsync(nombre);
            if (usuario == null)
                return Unauthorized();

            var roles = await _userManager.GetRolesAsync(usuario);
            var esSuperAdmin = roles.Contains("SuperAdmin");
            if (!esSuperAdmin && !roles.Contains("Admin"))
                return Forbid(JwtBearerDefaults.AuthenticationScheme);

            var areaId = await _context.UsuarioArea.AsNoTracking().Where(a => a.UserId == usuario.Id)
                .OrderBy(a => a.Id).Select(a => (int?)a.AreaId).FirstOrDefaultAsync();
            var consulta = _context.Correspondencia.AsNoTracking();
            if (!esSuperAdmin && areaId != 2)
                consulta = consulta.Where(c => c.Area == areaId);

            var registros = await consulta
                .OrderByDescending(c => c.Fecha).ThenByDescending(c => c.Id)
                .Select(c => new
                {
                    c.Id, c.Folio, c.Fecha, c.FechaEnvio, c.FechaCambioEstado, c.Dependencia, c.Destinatario, c.Asunto, c.TipoDocumento, c.Calle, c.Telefono,
                    c.Remitente, c.CargoRemitente, c.CargoDestinatario,
                    c.CreadorNombre, c.CreadorArea,
                    c.FechaTerminacion, c.Documento,
                    AreaDescripcion = c.AreaNavigation.NombreArea,
                    ComunidadDescripcion = c.ComunidadNavigation.NombreComunidad,
                    ImportanciaDescripcion = c.ImportanciaNavigation.Nivel,
                    StatusDescripcion = c.StatusNavigation.Estado,
                    c.RespuestaCorrecta,
                    MensajeRespuesta = c.Respuestas == null ? null : c.Respuestas.Mensaje,
                    DocumentoRespuesta = c.Respuestas == null ? null : c.Respuestas.DocumentoRespuesta
                }).ToListAsync();
            return Ok(registros);
        }

        [HttpGet("obtener")]
        public async Task<IActionResult> ObtenerCorrespondencias(string userId)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return NotFound(new { mensaje = "Usuario no encontrado." });
            }

            // Verifica si el usuario es SuperAdmin
            var roles = await _userManager.GetRolesAsync(usuario);
            bool esSuperAdmin = roles.Contains("SuperAdmin");

            var datos = esSuperAdmin
                ? await _service.ObtenerTodasLasCorrespondencias() // Obtiene todo si es SuperAdmin
                : await _service.ObtenerCorrespondencias(userId); // Obtiene solo las del área del usuario

            return Ok(datos);
        }


        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("registrar")]
        public async Task<IActionResult> RegistrarCorrespondencia([FromBody] CorrespondenciaDto correspondenciaDto)
        {
            try
            {
                if (correspondenciaDto == null)
                {
                    return BadRequest("Los datos de la correspondencia son inválidos.");
                }

                var nombre = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var creador = string.IsNullOrEmpty(nombre) ? null : await _userManager.FindByNameAsync(nombre);
                if (creador == null) return Unauthorized();

                var area = await (from asignacion in _context.UsuarioArea
                                  join destino in _context.Area on asignacion.AreaId equals destino.IdArea
                                  where asignacion.UserId == creador.Id
                                  orderby asignacion.Id
                                  select destino.NombreArea).FirstOrDefaultAsync();
                var resultado = await _service.RegistrarCorrespondencia(
                    correspondenciaDto, creador.Id, creador.UserName!, area);

                if (!resultado)
                {
                    return StatusCode(500, "Ocurrió un error al registrar la correspondencia.");
                }

                return Ok(new { mensaje = "Correspondencia registrada exitosamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno: {ex.Message}");
            }
        }

        [HttpGet("obtener-comunidades")]
        public async Task<IActionResult> ObtenerComunidades()
        {
            if (_comunidadesService == null)
            {
                return StatusCode(500, "El servicio de comunidades no está inicializado.");
            }

            var comunidades = await _comunidadesService.ObtenerComunidades();
            return Ok(comunidades);
        }

        [HttpGet("obtener-areas")]
        public async Task<IActionResult> ObtenerAreas()
        {
            if (_areaService == null)
            {
                return StatusCode(500, "El servicio de áreas no está inicializado.");
            }

            var area = await _areaService.ObtenerAreas();
            return Ok(area);
        }

        [HttpGet("obtener-importancia")]
        public async Task<IActionResult> ObtenerImportancias()
        {
            if (_importanciaService == null)
            {
                return StatusCode(500, "El servicio de importancia no está inicializado.");
            }

            var area = await _importanciaService.ObtenerImportancias();
            return Ok(area);
        }

        [HttpGet("obtener-status")]
        public async Task<IActionResult> ObtenerStatus()
        {
            if (_statusService == null)
            {
                return StatusCode(500, "El servicio de status no está inicializado.");
            }

            var area = await _statusService.ObtenerStatus();
            return Ok(area);
        }

        [HttpGet("obtener-asignaciones")]
        public async Task<IActionResult> ObtenerAsignaciones()
        {
            var asignaciones = await _service.ObtenerAsignaciones();
            return Ok(asignaciones);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpDelete("eliminar/{id}")]
        public async Task<IActionResult> EliminarCorrespondencia(int id)
        {
            var userName = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var usuario = string.IsNullOrEmpty(userName) ? null : await _userManager.FindByNameAsync(userName);
            if (usuario == null ||
                (!await _userManager.IsInRoleAsync(usuario, "Admin") &&
                 !await _userManager.IsInRoleAsync(usuario, "SuperAdmin")))
            {
                return Forbid(JwtBearerDefaults.AuthenticationScheme);
            }

            var resultado = await _service.EliminarCorrespondencia(id);

            if (!resultado)
            {
                return NotFound(new { mensaje = "No se encontró la correspondencia con el folio proporcionado." });
            }

            return Ok(new { mensaje = "Correspondencia eliminada exitosamente." });
        }

        [HttpPut("editar/{id}")]
        public async Task<IActionResult> EditarCorrespondencia(int id, [FromBody] CorrespondenciaDto correspondenciaDto)
        {
            if (correspondenciaDto == null || id != correspondenciaDto.Id)
            {
                return BadRequest("Datos inválidos.");
            }

            var resultado = await _service.EditarCorrespondencia(correspondenciaDto);

            if (!resultado)
            {
                return NotFound("No se encontró la correspondencia para actualizar.");
            }

            return Ok(new { mensaje = "Correspondencia actualizada exitosamente" });
        }

        public class ActualizarEstadoDto
        {
            public int Status { get; set; }
        }

        [HttpPut("actualizar-estado/{id}")]
        public async Task<IActionResult> ActualizarEstadoCorrespondencia(int id, [FromBody] ActualizarEstadoDto dto)
        {
            var resultado = await _service.ActualizarEstadoCorrespondencia(id, dto.Status);
            if (!resultado)
            {
                return NotFound(new { mensaje = "Correspondencia no encontrada" });
            }

            return Ok(new { mensaje = "Estado actualizado correctamente" });
        }


        [HttpGet("nuevasCorrespondencias/{ultimaFecha}")]
        public async Task<IActionResult> ObtenerNuevasCorrespondencias(DateTime ultimaFecha)
        {
            var nuevasCorrespondencias = await _service.ObtenerNuevasCorrespondencias(ultimaFecha);
            return Ok(new { nuevasCorrespondencias });
        }
    }
}
