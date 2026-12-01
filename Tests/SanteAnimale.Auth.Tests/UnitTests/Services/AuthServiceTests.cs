using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using SanteAnimale.Auth.Api.DTOs.Auth;
using SanteAnimale.Auth.Api.DTOs.JWT;
using SanteAnimale.Auth.Api.Entities;
using SanteAnimale.Auth.Api.Services.Implementations;
using SanteAnimale.Auth.Api.Services.Interfaces;

namespace SanteAnimale.Auth.Tests.UnitTests.Services
{
    public class AuthServiceTests
    {
        private readonly AuthService _authService;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
        private readonly Mock<SignInManager<ApplicationUser>> _mockSignInManager;
        private readonly Mock<IRefreshTokenService> _mockRefreshTokenService;
        private readonly Mock<ILogger<AuthService>> _mockLogger;

        public AuthServiceTests()
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _mockUserManager = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null, null, null, null, null, null, null, null);

            _mockSignInManager = new Mock<SignInManager<ApplicationUser>>(_mockUserManager.Object,
                new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>().Object,
                new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>().Object,
                null, null, null, null);

            _mockRefreshTokenService = new Mock<IRefreshTokenService>();

            _mockLogger = new Mock<ILogger<AuthService>>();

            _authService = new AuthService(
                _mockUserManager.Object,
                _mockSignInManager.Object,
                _mockRefreshTokenService.Object,
                _mockLogger.Object);
        }


        // -- Forgot Password --
        [Fact]
        public async Task ForgotPasswordAsync_DonneesValides_GenereToken()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var forgotPasswordDto = new ForgotPasswordDTO
            {
                Email = "email@example.com",
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(forgotPasswordDto.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.GeneratePasswordResetTokenAsync(user))
                .ReturnsAsync("example-jwt-token");

            // Act
            await _authService.ForgotPasswordAsync(forgotPasswordDto);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(forgotPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.GeneratePasswordResetTokenAsync(user), Times.Once);
        }

        [Fact]
        public async Task ForgotPasswordAsync_UtilisateurInexistant_RetourneRienMaisNePlantePas()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var forgotPasswordDto = new ForgotPasswordDTO
            {
                Email = "email@example.com",
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(forgotPasswordDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            await _authService.ForgotPasswordAsync(forgotPasswordDto);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(forgotPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.GeneratePasswordResetTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
        }


        // -- Login --
        [Fact]
        public async Task LoginAsync_DonneesValides_RetourneTokenResponse()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var loginDto = new LoginDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            var jwt = "example-jwt-token";
            var refreshToken = "example-refresh-token";

            _mockUserManager.Setup(um => um.FindByEmailAsync(loginDto.Email))
                .ReturnsAsync(user);

            _mockSignInManager.Setup(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true))
                .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);

            _mockRefreshTokenService.Setup(um => um.GenerateTokenAsync(user))
                .ReturnsAsync((jwt, refreshToken));

            // Act
            var result = await _authService.LoginAsync(loginDto);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(loginDto.Email), Times.Once);
            _mockSignInManager.Verify(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true), Times.Once);
            _mockRefreshTokenService.Verify(um => um.GenerateTokenAsync(user), Times.Once);

            Assert.NotNull(result);
            Assert.Equal("example-jwt-token", result.Token);
            Assert.Equal("example-refresh-token", result.RefreshToken);
        }

        [Fact]
        public async Task LoginAsync_UtilisateurInexistant_RetourneUnauthorizedAccessException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var loginDto = new LoginDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(loginDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authService.LoginAsync(loginDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(loginDto.Email), Times.Once);
            _mockSignInManager.Verify(um => um.CheckPasswordSignInAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
            _mockRefreshTokenService.Verify(um => um.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Identifiants incorrects.", result.Message);
        }

        [Fact]
        public async Task LoginAsync_PasswordInvalide_RetourneUnauthorizedAccessException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var loginDto = new LoginDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(loginDto.Email))
                .ReturnsAsync(user);

            _mockSignInManager.Setup(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true))
                .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);

            // Act et Assert
            var result = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authService.LoginAsync(loginDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(loginDto.Email), Times.Once);
            _mockSignInManager.Verify(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true), Times.Once);
            _mockRefreshTokenService.Verify(um => um.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Identifiants incorrects.", result.Message);
        }

        [Fact]
        public async Task LoginAsync_CompteVerrouille_RetourneUnauthorizedAccessException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var loginDto = new LoginDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(loginDto.Email))
                .ReturnsAsync(user);

            _mockSignInManager.Setup(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true))
                .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.LockedOut);

            // Act et Assert
            var result = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authService.LoginAsync(loginDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(loginDto.Email), Times.Once);
            _mockSignInManager.Verify(um => um.CheckPasswordSignInAsync(user, loginDto.Password, true), Times.Once);
            _mockRefreshTokenService.Verify(um => um.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Compte verrouillé. Veuillez réessayer plus tard.", result.Message);
        }


        // -- Logout --
        [Fact]
        public async Task LogoutAsync_DonneesValides_TokenRevoque()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var refreshToken = "example-refresh-token";

            _mockRefreshTokenService.Setup(rts => rts.RevokeTokenAsync(refreshToken))
                .ReturnsAsync(true);

            // Act
            await _authService.LogoutAsync(refreshToken);

            // Assert
            _mockRefreshTokenService.Verify(rts => rts.RevokeTokenAsync(refreshToken), Times.Once);
        }

        [Fact]
        public async Task LogoutAsync_DonneesInvalides_RetourneUnauthorizedAccessException()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var refreshToken = "example-refresh-token";

            _mockRefreshTokenService.Setup(rts => rts.RevokeTokenAsync(refreshToken))
                .ReturnsAsync(false);

            // Act et Assert
            var result = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authService.LogoutAsync(refreshToken));

            _mockRefreshTokenService.Verify(rts => rts.RevokeTokenAsync(refreshToken), Times.Once);

            Assert.Equal("Token de rafraîchissement invalide.", result.Message);
        }


        // -- Refresh Token --
        [Fact]
        public async Task RefreshTokenAsync_DonneesValides_TokenActualise()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var refreshTokenDto = new RefreshTokenDTO
            {
                RefreshToken = "example-refresh-token"
            };

            var jwt = "example-jwt-token";
            var refreshToken = "example-refresh-token";

            _mockRefreshTokenService.Setup(rts => rts.RefreshTokenAsync(refreshTokenDto.RefreshToken))
                .ReturnsAsync((jwt, refreshToken));

            // Act
            var result = await _authService.RefreshTokenAsync(refreshTokenDto);

            // Assert
            _mockRefreshTokenService.Verify(rts => rts.RefreshTokenAsync(refreshTokenDto.RefreshToken), Times.Once);

            Assert.NotNull(result);
            Assert.Equal("example-jwt-token", result.Token);
            Assert.Equal("example-refresh-token", result.RefreshToken);
        }

        [Fact]
        public async Task RefreshTokenAsync_DonneesInvalides_RetourneUnauthorizedAccessException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var refreshTokenDto = new RefreshTokenDTO
            {
                RefreshToken = "example-refresh-token"
            };

            _mockRefreshTokenService.Setup(rts => rts.RefreshTokenAsync(refreshTokenDto.RefreshToken))
                .ReturnsAsync(((string jwt, string refreshToken)?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authService.RefreshTokenAsync(refreshTokenDto));

            _mockRefreshTokenService.Verify(rts => rts.RefreshTokenAsync(refreshTokenDto.RefreshToken), Times.Once);

            Assert.Equal("Token de rafraîchissement invalide.", result.Message);
        }


        // -- Register --
        [Fact]
        public async Task RegisterAsync_DonneesValides_RetourneTokenResponse()
        {
            // Arrange
            var registerDto = new RegisterDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            var jwt = "example-jwt-token";
            var refreshToken = "example-refresh-token";

            _mockUserManager.Setup(um => um.FindByEmailAsync(registerDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.CreateAsync(It.IsAny<ApplicationUser>(), registerDto.Password))
                .ReturnsAsync(IdentityResult.Success);

            _mockUserManager.Setup(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
                .ReturnsAsync(IdentityResult.Success);

            _mockRefreshTokenService.Setup(rts => rts.GenerateTokenAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync((jwt, refreshToken));

            // Act
            var result = await _authService.RegisterAsync(registerDto);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(registerDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.CreateAsync(It.Is<ApplicationUser>(
                u => u.Email == registerDto.Email), registerDto.Password), Times.Once);
            _mockUserManager.Verify(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Once);
            _mockRefreshTokenService.Verify(rts => rts.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Once);

            Assert.NotNull(result);
            Assert.Equal("example-jwt-token", result.Token);
            Assert.Equal("example-refresh-token", result.RefreshToken);
        }

        [Fact]
        public async Task RegisterAsync_EmailDejaUtilise_RetourneInvalidOperationException()
        {
            // Arrange
            var registerDto = new RegisterDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(registerDto.Email))
                .ReturnsAsync(new ApplicationUser());

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.RegisterAsync(registerDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(registerDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
            _mockUserManager.Verify(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Never);
            _mockRefreshTokenService.Verify(rts => rts.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Cette adresse e-mail est déjà utilisée.", result.Message);
        }

        [Fact]
        public async Task RegisterAsync_ErreurCreationUtilisateur_RetourneInvalidOperationException()
        {
            // Arrange
            var registerDto = new RegisterDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(registerDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.CreateAsync(It.IsAny<ApplicationUser>(), registerDto.Password))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de création de l'utilisateur."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.RegisterAsync(registerDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(registerDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.CreateAsync(It.Is<ApplicationUser>(
                u => u.Email == registerDto.Email), registerDto.Password), Times.Once);
            _mockUserManager.Verify(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Never);
            _mockRefreshTokenService.Verify(rts => rts.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Impossible de créer l'utilisateur : Erreur de création de l'utilisateur.",
                result.Message);
        }

        [Fact]
        public async Task RegisterAsync_ErreurAjoutRole_RetourneInvalidOperationException()
        {
            // Arrange
            var registerDto = new RegisterDTO
            {
                Email = "email@example.com",
                Password = "Password123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(registerDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _mockUserManager.Setup(um => um.CreateAsync(It.IsAny<ApplicationUser>(), registerDto.Password))
                .ReturnsAsync(IdentityResult.Success);

            _mockUserManager.Setup(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur d'ajout du rôle de l'utilisateur."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.RegisterAsync(registerDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(registerDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.CreateAsync(It.Is<ApplicationUser>(
                u => u.Email == registerDto.Email), registerDto.Password), Times.Once);
            _mockUserManager.Verify(um => um.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Once);
            _mockRefreshTokenService.Verify(rts => rts.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);

            Assert.Equal("Impossible d'assigner le rôle à l'utilisateur : Erreur d'ajout du rôle de l'utilisateur.",
                result.Message);
        }


        // -- Reset Password --
        [Fact]
        public async Task ResetPasswordAsync_DonneesValides_RetourneSuccess()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var resetPasswordDto = new ResetPasswordDTO
            {
                Email = "email@example.com",
                Token = "example-reset-token",
                NewPassword = "NewPassword123!",
                ConfirmNewPassword = "NewPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(resetPasswordDto.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.NewPassword))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            await _authService.ResetPasswordAsync(resetPasswordDto);

            // Assert
            _mockUserManager.Verify(um => um.FindByEmailAsync(resetPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.NewPassword), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_UtilisateurInexistant_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var resetPasswordDto = new ResetPasswordDTO
            {
                Email = "email_inexistant@example.com",
                Token = "example-reset-token",
                NewPassword = "NewPassword123!",
                ConfirmNewPassword = "NewPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(resetPasswordDto.Email))
                .ReturnsAsync((ApplicationUser?)null);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.ResetPasswordAsync(resetPasswordDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(resetPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.ResetPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Utilisateur non trouvé.", result.Message);
        }

        [Fact]
        public async Task ResetPasswordAsync_PasswordsDifferents_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var resetPasswordDto = new ResetPasswordDTO
            {
                Email = "email_inexistant@example.com",
                Token = "example-reset-token",
                NewPassword = "NewPassword123!",
                ConfirmNewPassword = "NewPassword456!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(resetPasswordDto.Email))
                .ReturnsAsync(user);

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.ResetPasswordAsync(resetPasswordDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(resetPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.ResetPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);

            Assert.Equal("Les mots de passe ne correspondent pas.", result.Message);
        }

        [Fact]
        public async Task ResetPasswordAsync_ErreurReinitialisationPassword_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            var resetPasswordDto = new ResetPasswordDTO
            {
                Email = "email@example.com",
                Token = "example-reset-token",
                NewPassword = "NewPassword123!",
                ConfirmNewPassword = "NewPassword123!"
            };

            _mockUserManager.Setup(um => um.FindByEmailAsync(resetPasswordDto.Email))
                .ReturnsAsync(user);

            _mockUserManager.Setup(um => um.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.NewPassword))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Erreur de réinitialisation du mot de passe."
                    }));

            // Act et Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authService.ResetPasswordAsync(resetPasswordDto));

            _mockUserManager.Verify(um => um.FindByEmailAsync(resetPasswordDto.Email), Times.Once);
            _mockUserManager.Verify(um => um.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.NewPassword), Times.Once);

            Assert.Equal("Impossible de réinitialiser le mot de passe : Erreur de réinitialisation du mot de passe.", result.Message);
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
