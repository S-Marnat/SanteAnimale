using SanteAnimale.Auth.Api.Services.Interfaces;
using SanteAnimale.Auth.Api.DTOs.Admin;
using Microsoft.AspNetCore.Identity;
using SanteAnimale.Auth.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace SanteAnimale.Auth.Api.Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAccountService _accountService;
        private readonly ILogger<AdminService> _logger;

        public AdminService(UserManager<ApplicationUser> userManager, IAccountService accountService, ILogger<AdminService> logger)
        {
            _userManager = userManager;
            _accountService = accountService;
            _logger = logger;
        }

        public async Task DeleteUserAccountAsync(int id)
        {
            var user = await GetUserByIdAsync(id);

            if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Échec de la suppression du compte administrateur avec l'ID {UserId} : l'utilisateur est un administrateur.",
                    id);
                throw new InvalidOperationException("Impossible de supprimer un compte administrateur.");
            }

            await _accountService.DeleteAccountAsync(id);
        }

        public async Task<IEnumerable<UserReadDTO>> GetAllUsersAsync()
        {
            var users = await _userManager.Users.ToListAsync();
            var result = new List<UserReadDTO>();

            foreach (var user in users)
            {
                var userReadDto = await MapUserEnDtoAsync(user);
                result.Add(userReadDto);
            }

            return result;
        }

        public async Task<UserReadDTO> GetUserByEmailAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                _logger.LogWarning("Échec de l'affichage de l'utilisateur {Email} : utilisateur introuvable.",
                    email);
                throw new InvalidOperationException("Utilisateur introuvable.");
            }

            var userReadDto = await MapUserEnDtoAsync(user);

            return userReadDto;
        }

        public async Task<UserReadDTO> GetUserByIdAsync(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
            {
                _logger.LogWarning("Échec de l'affichage de l'utilisateur {UserId} : utilisateur introuvable.",
                    id);
                throw new InvalidOperationException("Utilisateur introuvable.");
            }

            var userReadDto = await MapUserEnDtoAsync(user);

            return userReadDto;
        }


        // Méthodes utilitaires
        private async Task<UserReadDTO> MapUserEnDtoAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            return new UserReadDTO
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? string.Empty
            };
        }
    }
}
