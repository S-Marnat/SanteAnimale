using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using SanteAnimale.Auth.Api.DTOs.Account;
using SanteAnimale.Auth.Api.Entities;
using SanteAnimale.Auth.Api.Services.Implementations;

namespace SanteAnimale.Auth.Tests.UnitTests.Services
{
    public class AccountServiceTests
    {
        private readonly AccountService _accountService;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
        private readonly Mock<ILogger<AccountService>> _mockLogger;

        public AccountServiceTests()
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _mockUserManager = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            _mockLogger = new Mock<ILogger<AccountService>>();
            _accountService = new AccountService(_mockUserManager.Object, _mockLogger.Object);
        }


        // -- Change Email --
        [Fact]
        public async Task ChangeEmailAsync_DonneesValide_RetourneSuccess()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "new@example.com",
                ConfirmNewEmail = "new@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.FindByEmailAsync(changeEmailDto.NewEmail))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.SetEmailAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Success);

            _mockUserManager.Setup(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            await _accountService.ChangeEmailAsync(changeEmailDto, user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail), Times.Once);
        }

        [Fact]
        public async Task ChangeEmailAsync_UtilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "new@example.com",
                ConfirmNewEmail = "new@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangeEmailAsync(changeEmailDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(It.IsAny<string>()), Times.Never);
            _mockUserManager.Verify(um => um.SetEmailAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
            _mockUserManager.Verify(um => um.SetUserNameAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Utilisateur introuvable.", result.Message);
        }

        [Fact]
        public async Task ChangeEmailAsync_EmailExistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user1 = new ApplicationUser
            {
                Id = 1,
                Email = "user1@example.com"
            };

            var user2 = new ApplicationUser
            {
                Id = 2,
                Email = "user2@example.com"
            };

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "user2@example.com",
                ConfirmNewEmail = "user2@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user1.Id.ToString()))
                .ReturnsAsync(user1);

            _mockUserManager.Setup(um => um.FindByEmailAsync(changeEmailDto.NewEmail))
                .ReturnsAsync(user2);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangeEmailAsync(changeEmailDto, user1.Id));

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user1.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
            _mockUserManager.Verify(um => um.SetUserNameAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("L'adresse e-mail est déjà utilisée.", result.Message);
        }

        [Fact]
        public async Task ChangeEmailAsync_ErreurMiseAJourEmail_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "new@example.com",
                ConfirmNewEmail = "new@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.FindByEmailAsync(changeEmailDto.NewEmail))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.SetEmailAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de mise à jour de l'email."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangeEmailAsync(changeEmailDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetUserNameAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Erreur lors de la modification de l'adresse e-mail : Erreur de mise à jour de l'email.",
                result.Message);
        }

        [Fact]
        public async Task ChangeEmailAsync_ErreurMiseAJourNomUtilisateur_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "new@example.com",
                ConfirmNewEmail = "new@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.FindByEmailAsync(changeEmailDto.NewEmail))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.SetEmailAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Success);

            _mockUserManager.Setup(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de mise à jour du nom d'utilisateur."
                    }));

            _mockUserManager.Setup(um => um.SetEmailAsync(user, user.Email))
                .ReturnsAsync(IdentityResult.Success);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangeEmailAsync(changeEmailDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, user.Email), Times.Once);

            Assert.Equal("Erreur lors de la modification du nom d'utilisateur : Erreur de mise à jour du nom d'utilisateur.",
                result.Message);
        }

        [Fact]
        public async Task ChangeEmailAsync_ErreurRestaurationEmail_RetourneInvalidOperationExceptionEtNePlantePas()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changeEmailDto = new ChangeEmailDTO
            {
                NewEmail = "new@example.com",
                ConfirmNewEmail = "new@example.com"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.FindByEmailAsync(changeEmailDto.NewEmail))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.SetEmailAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Success);

            _mockUserManager.Setup(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de mise à jour du nom d'utilisateur."
                    }));

            _mockUserManager.Setup(um => um.SetEmailAsync(user, user.Email))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de restauration de l'adresse e-mail."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangeEmailAsync(changeEmailDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.FindByEmailAsync(changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetUserNameAsync(user, changeEmailDto.NewEmail), Times.Once);
            _mockUserManager.Verify(um => um.SetEmailAsync(user, user.Email), Times.Once);

            Assert.Equal("Erreur lors de la modification du nom d'utilisateur : Erreur de mise à jour du nom d'utilisateur.",
                result.Message);
        }


        // -- Change Password --
        [Fact]
        public async Task ChangePasswordAsync_DonneesValides_RetourneSuccess()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "oldPassword123!",
                NewPassword = "newPassword123!",
                ConfirmNewPassword = "newPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword))
                .ReturnsAsync(true);

            _mockUserManager.Setup(um => um.ChangePasswordAsync(user, changePasswordDto.OldPassword, changePasswordDto.NewPassword))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            await _accountService.ChangePasswordAsync(changePasswordDto, user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword), Times.Once);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(user, changePasswordDto.OldPassword, changePasswordDto.NewPassword), Times.Once);
        }

        [Fact]
        public async Task ChangePasswordAsync_UtilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "oldPassword123!",
                NewPassword = "newPassword123!",
                ConfirmNewPassword = "newPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangePasswordAsync(changePasswordDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Utilisateur introuvable.", result.Message);
        }

        [Fact]
        public async Task ChangePasswordAsync_OldPasswordInvalide_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "oldPassword123!",
                NewPassword = "newPassword123!",
                ConfirmNewPassword = "newPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword))
                .ReturnsAsync(false);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangePasswordAsync(changePasswordDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword), Times.Once);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Ancien mot de passe incorrect.", result.Message);
        }

        [Fact]
        public async Task ChangePasswordAsync_NewPasswordsDifferents_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "oldPassword123!",
                NewPassword = "newPassword123!",
                ConfirmNewPassword = "newPassword456!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword))
                .ReturnsAsync(true);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangePasswordAsync(changePasswordDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword), Times.Once);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Les nouveaux mots de passe ne correspondent pas.", result.Message);
        }

        [Fact]
        public async Task ChangePasswordAsync_OldPasswordIdentiqueANewPassword_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "Password123!",
                NewPassword = "Password123!",
                ConfirmNewPassword = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword))
                .ReturnsAsync(true);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangePasswordAsync(changePasswordDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword), Times.Once);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Le nouveau mot de passe est identique à l'ancien.", result.Message);
        }

        [Fact]
        public async Task ChangePasswordAsync_ErreurMiseAJourPassword_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var changePasswordDto = new ChangePasswordDTO
            {
                OldPassword = "oldPassword123!",
                NewPassword = "newPassword123!",
                ConfirmNewPassword = "newPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword))
                .ReturnsAsync(true);

            _mockUserManager.Setup(um => um.ChangePasswordAsync(user, changePasswordDto.OldPassword, changePasswordDto.NewPassword))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de mise à jour du mot de passe."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.ChangePasswordAsync(changePasswordDto, user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.CheckPasswordAsync(user, changePasswordDto.OldPassword), Times.Once);
            _mockUserManager.Verify(um => um.ChangePasswordAsync(user, changePasswordDto.OldPassword, changePasswordDto.NewPassword), Times.Once);

            Assert.Equal("Erreur lors de la modification du mot de passe : Erreur de mise à jour du mot de passe.",
                result.Message);
        }


        // -- Delete Account --
        [Fact]
        public async Task DeleteAccountAsync_DonneesValides_RetourneSuccess()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.DeleteAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            await _accountService.DeleteAccountAsync(user.Id);

            // Assert
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.DeleteAsync(user), Times.Once);
        }

        [Fact]
        public async Task DeleteAccountAsync_utilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.DeleteAccountAsync(user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.DeleteAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Utilisateur introuvable.", result.Message);
        }

        [Fact]
        public async Task DeleteAccountAsync_ErreurSuppressionCompte_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.DeleteAsync(user))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de suppression du compte."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _accountService.DeleteAccountAsync(user.Id));

            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockUserManager.Verify(um => um.DeleteAsync(user), Times.Once);

            Assert.Equal("Erreur lors de la suppression du compte : Erreur de suppression du compte.", result.Message);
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
    }
}
