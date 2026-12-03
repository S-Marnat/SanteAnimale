using SanteAnimale.Auth.Api.DTOs.Admin;

namespace SanteAnimale.Auth.Api.Services.Interfaces
{
    public interface IAdminService
    {
        Task<IEnumerable<UserReadDTO>> GetAllUsersAsync();
        Task<UserReadDTO> GetUserByIdAsync(int id);
        Task<UserReadDTO> GetUserByEmailAsync(string email);
        Task DeleteUserAccountAsync(int id);
    }
}
