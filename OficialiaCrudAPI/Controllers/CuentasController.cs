using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using OficialiaCrudAPI.Data;
﻿using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using OficialiaCrudAPI.Models;
using System.Security.Claims;
using System.Text;
using OficialiaCrudAPI.Interfaces;

namespace OficialiaCrudAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class CuentasController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IUsuarioService _service;
        private IConfiguration _config;
        private readonly AppDataDbContext _context;


        public CuentasController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, 
            RoleManager<IdentityRole> roleManager, IUsuarioService service, IConfiguration config, AppDataDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _service = service;
            _config = config;
            _context = context;
        }

        [Route("UserNuevo")]
        [HttpPost]
        public async Task<IActionResult> Registration(UserRegistrationModel model)
        {
            var user = new IdentityUser { UserName = model.UserName, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                if (!await _roleManager.RoleExistsAsync("Admin"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("Admin"));
                }

                if (!await _roleManager.RoleExistsAsync("User"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("User"));
                }

                if (!await _roleManager.RoleExistsAsync("SuperAdmin"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("SuperAdmin"));
                }


                var anyUsers = _userManager.Users.Count();

                if (anyUsers == 1)
                {
                    await _userManager.AddToRoleAsync(user, "Admin");
                }
                else
                {
                    await _userManager.AddToRoleAsync(user, "User");
                }
                //else
                //{
                //    await _userManager.AddToRoleAsync(user, "SuperAdmin");
                //}

                    return Ok(new { Status = "Success", Message = "Usuario registrado!", UserId = user.Id });
            }

            return BadRequest(new { Status = "Error", Message = "Error, fallo al registrar!", Errors = result.Errors });

        }


        [Route("UserLogin")]
        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model)
        {

            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null) return Unauthorized();
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, false, false);
            if (result.Succeeded)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var token = GenerateJwtToken(user, roles);

                var areaId = await _context.UsuarioArea.AsNoTracking().Where(a => a.UserId == user.Id)
                    .OrderBy(a => a.Id).Select(a => (int?)a.AreaId).FirstOrDefaultAsync();
                return Ok(new { token, user = new { user.Id, user.UserName, user.Email, Roles = roles, AreaId = areaId } });
            }

            return Unauthorized();
        }

        [HttpDelete("EliminarUsuario/{id}")]
        public async Task<IActionResult> EliminarUsuario(string id)
        {
            // This controller allows anonymous login, so validate this operation explicitly.
            var authentication = await HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            if (!authentication.Succeeded) return Unauthorized();

            var nombre = authentication.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var editor = string.IsNullOrEmpty(nombre) ? null : await _userManager.FindByNameAsync(nombre);
            if (editor == null || !await _userManager.IsInRoleAsync(editor, "SuperAdmin"))
                return StatusCode(403, new { mensaje = "Solo un superadministrador puede eliminar usuarios." });

            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                return NotFound(new { mensaje = "No se encontró el usuario con el ID proporcionado." });
            }

            if (string.Equals(usuario.Id, "417493d5-22e7-4f57-97a6-c3ed43964dad", StringComparison.OrdinalIgnoreCase))
                return StatusCode(403, new { mensaje = "La cuenta de Ramón está protegida y no se puede eliminar." });

            try
            {
                // Eliminar registros relacionados en UsuarioArea
                await _service.EliminarUsuarioAreaPorUsuarioId(id);

                // Ahora eliminar el usuario
                var resultado = await _userManager.DeleteAsync(usuario);

                if (!resultado.Succeeded)
                {
                    return BadRequest(new { mensaje = "No se pudo eliminar el usuario.", errores = resultado.Errors });
                }

                return Ok(new { mensaje = "Usuario eliminado exitosamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error interno.", error = ex.Message });
            }
        }

        [HttpGet("GetUserId/{userName}")]
        public async Task<IActionResult> GetUserId(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);

            if (user == null)
            {
                return NotFound(new { mensaje = "No se encontró el usuario con el nombre proporcionado." });
            }

            return Ok(new { UserId = user.Id });
        }

        private string GenerateJwtToken(IdentityUser user, IList<string> roles)
        {
            var role = roles.FirstOrDefault();
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier,user.UserName),
                new Claim(ClaimTypes.Role,role)
            };
            var token = new JwtSecurityToken(_config["Jwt:Issuer"],
                _config["Jwt:Audience"],
                claims,
                expires: DateTime.Now.AddMinutes(15),
                signingCredentials: credentials);


            return new JwtSecurityTokenHandler().WriteToken(token);

        }

    }
}
