using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SanteAnimale.Auth.Api.Services.Interfaces;

namespace SanteAnimale.Auth.Api.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IAdminService adminService, ILogger<AdminController> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsersAsync()
        {
            _logger.LogInformation("Tentative d'affichage de tous les comptes utilisateurs.");

            try
            {
                var users = await _adminService.GetAllUsersAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'affichage de tous les comptes utilisateurs.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Une erreur interne est survenue.");
            }
        }

        [HttpGet("user/id/{id:int}")]
        public async Task<IActionResult> GetUserByIdAsync(int id)
        {
            _logger.LogInformation("Tentative d'affichage du compte utilisateur {UserId}.",
                id);

            try
            {
                var user = await _adminService.GetUserByIdAsync(id);
                return Ok(user);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'affichage du compte utilisateur {UserId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError, "Une erreur interne est survenue.");
            }
        }

        [HttpGet("user/email/{email}")]
        public async Task<IActionResult> GetUserByEmailAsync(string email)
        {
            _logger.LogInformation("Tentative d'affichage du compte utilisateur {Email}.",
                email);

            try
            {
                var user = await _adminService.GetUserByEmailAsync(email);
                return Ok(user);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'affichage du compte utilisateur {Email}.",
                    email);
                return StatusCode(StatusCodes.Status500InternalServerError, "Une erreur interne est survenue.");
            }
        }

        [HttpDelete("user/{id}")]
        public async Task<IActionResult> DeleteUserAccountAsync(int id)
        {
            _logger.LogInformation("Tentative de suppression d'un compte utilisateur avec l'ID {UserId}.", id);

            try
            {
                await _adminService.DeleteUserAccountAsync(id);
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de la suppression du compte utilisateur {UserId}.",
                    id);
                return StatusCode(StatusCodes.Status500InternalServerError, "Une erreur interne est survenue.");
            }
        }
    }
}
