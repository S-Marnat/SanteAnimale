using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using SanteAnimale.Auth.Api.DTOs.Admin;
using SanteAnimale.Auth.Api.Entities;
using SanteAnimale.Auth.Api.Services.Implementations;
using SanteAnimale.Auth.Api.Services.Interfaces;

namespace SanteAnimale.Auth.Tests.UnitTests.Services
{
    public class AdminServiceTests
    {
        private readonly AdminService _adminService;
        private readonly Mock<IAccountService> _mockAccountService;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
        private readonly Mock<ILogger<AdminService>> _mockLogger;

        public AdminServiceTests()
        {
            _mockAccountService = new Mock<IAccountService>();
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _mockUserManager = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            _mockLogger = new Mock<ILogger<AdminService>>();
            _adminService = new AdminService(_mockUserManager.Object, _mockAccountService.Object, _mockLogger.Object);
        }


        // -- Delete User Account --
        [Fact]
        public async Task DeleteUserAccountAsync_DonneesValides_RetourneSuccess()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });

            _mockAccountService.Setup(a => a.DeleteAccountAsync(user.Id))
                .Returns(Task.CompletedTask);

            // Act
            await _adminService.DeleteUserAccountAsync(user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);
            _mockAccountService.Verify(a => a.DeleteAccountAsync(user.Id), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAccountAsync_SuppressionCompteAdmin_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "Admin" });

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _adminService.DeleteUserAccountAsync(user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);
            _mockAccountService.Verify(a => a.DeleteAccountAsync(It.IsAny<int>()), Times.Never);

            Assert.Equal("Impossible de supprimer un compte administrateur.", result.Message);
        }


        // -- Get All Users --
        [Fact]
        public async Task GetAllUsersAsync_DonneesValides_RetourneListeUtilisateurs()
        {
            // Arrange
            var users = new List<ApplicationUser>
            {
                new ApplicationUser
                {
                    Id = 1,
                    Email = "email1@example.com"
                },
                new ApplicationUser
                {
                    Id = 2,
                    Email = "email2@example.com"
                }
            };

            _mockUserManager.Setup(um => um.Users)
                .Returns(users.AsQueryable());

            foreach (var user in users)
            {
                _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });
            }

            // Act
            var result = await _adminService.GetAllUsersAsync();

            // Assert
            _mockUserManager.Verify(um => um.Users, Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()), Times.Exactly(users.Count));

            Assert.NotEmpty(result);
            Assert.Equal(users.Count, result.Count());
            Assert.Contains(result, u => u.Id == 1 && u.Email == "email1@example.com" && u.Role == "User");
            Assert.Contains(result, u => u.Id == 2 && u.Email == "email2@example.com" && u.Role == "User");
        }

        [Fact]
        public async Task GetAllUsersAsync_AucunUtilisateur_RetourneListeVide()
        {
            // Arrange
            var users = new List<ApplicationUser>();

            _mockUserManager.Setup(um => um.Users)
                .Returns(users.AsQueryable());

            // Act
            var result = await _adminService.GetAllUsersAsync();

            // Assert
            _mockUserManager.Verify(um => um.Users, Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()), Times.Exactly(users.Count));

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllUsersAsync_RoleVide_RetourneListeUtilisateursSansRole()
        {
            // Arrange
            var users = new List<ApplicationUser>
            {
                new ApplicationUser
                {
                    Id = 1,
                    Email = "email1@example.com"
                },
                new ApplicationUser
                {
                    Id = 2,
                    Email = "email2@example.com"
                }
            };

            _mockUserManager.Setup(um => um.Users)
                .Returns(users.AsQueryable());

            foreach (var user in users)
            {
                _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>());
            }

            // Act
            var result = await _adminService.GetAllUsersAsync();

            // Assert
            _mockUserManager.Verify(um => um.Users, Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()), Times.Exactly(users.Count));

            Assert.NotEmpty(result);
            Assert.Equal(users.Count, result.Count());
            Assert.Contains(result, u => u.Id == 1 && u.Email == "email1@example.com" && u.Role == string.Empty);
            Assert.Contains(result, u => u.Id == 2 && u.Email == "email2@example.com" && u.Role == string.Empty);
        }


        // -- Get User By Email --
        [Fact]
        public async Task GetUserByEmailAsync_DonneesValides_RetourneUtilisateur()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var userDto = CreerUserDtoTest();

            _mockUserManager.Setup(um => um.FindByEmailAsync(user.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });

            // Act
            var result = await _adminService.GetUserByEmailAsync(user.Email);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(user.Email), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(userDto.Id, result.Id);
            Assert.Equal(userDto.Email, result.Email);
            Assert.Equal(userDto.Role, result.Role);
        }

        [Fact]
        public async Task GetUserByEmailAsync_UtilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByEmailAsync(user.Email))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _adminService.GetUserByEmailAsync(user.Email));

            _mockUserManager.Verify(um => um.FindByEmailAsync(user.Email), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Utilisateur introuvable.", result.Message);
        }

        [Fact]
        public async Task GetUserByEmailAsync_RoleVide_RetourneUtilisateurSansRole()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByEmailAsync(user.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>());

            // Act
            var result = await _adminService.GetUserByEmailAsync(user.Email);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(user.Email), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal(string.Empty, result.Role);
        }

        [Fact]
        public async Task GetUserByEmailAsync_UtilisateurAvecPlusieursRoles_RetournePremierRole()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByEmailAsync(user.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "Admin", "User" });

            // Act
            var result = await _adminService.GetUserByEmailAsync(user.Email);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(user.Email), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal("Admin", result.Role);
        }


        // -- Get User By Id --
        [Fact]
        public async Task GetUserByIdAsync_DonneesValides_RetourneUtilisateur()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var userDto = CreerUserDtoTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });

            // Act
            var result = await _adminService.GetUserByIdAsync(user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(userDto.Id, result.Id);
            Assert.Equal(userDto.Email, result.Email);
            Assert.Equal(userDto.Role, result.Role);
        }

        [Fact]
        public async Task GetUserByIdAsync_UtilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _adminService.GetUserByIdAsync(user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Utilisateur introuvable.", result.Message);
        }

        [Fact]
        public async Task GetUserByIdAsync_RoleVide_RetourneUtilisateurSansRole()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>());

            // Act
            var result = await _adminService.GetUserByIdAsync(user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal(string.Empty, result.Role);
        }

        [Fact]
        public async Task GetUserByIdAsync_UtilisateurAvecPlusieursRoles_RetournePremierRole()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "Admin", "User" });

            // Act
            var result = await _adminService.GetUserByIdAsync(user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal("Admin", result.Role);
        }


        // Méthodes utilitaires
        private static ApplicationUser CreerUtilisateurTest()
        {
            return new ApplicationUser
            {
                Id = 1,
                Email = "email@example.com"
            };
        }

        private static UserReadDTO CreerUserDtoTest()
        {
            return new UserReadDTO
            {
                Id = 1,
                Email = "email@example.com",
                Role = "User"
            };
        }
    }
}
