using Microsoft.AspNetCore.Identity;
using Moq;
using SanteAnimale.Auth.Api.Entities;
using SanteAnimale.Auth.Api.Repositories.Interfaces;
using SanteAnimale.Auth.Api.Services.Implementations;
using SanteAnimale.Auth.Api.Services.Interfaces;

namespace SanteAnimale.Auth.Tests.UnitTests.Services
{
    public class RefreshTokenServiceTests
    {
        private readonly RefreshTokenService _refreshTokenService;
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly Mock<IJwtService> _mockJwtService;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;

        public RefreshTokenServiceTests()
        {
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();

            _mockJwtService = new Mock<IJwtService>();

            _mockUserManager = new Mock<UserManager<ApplicationUser>>(
                Mock.Of<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);

            _refreshTokenService = new RefreshTokenService(
                _mockRefreshTokenRepository.Object,
                _mockJwtService.Object,
                _mockUserManager.Object);
        }


        // -- Generate Token --

        [Fact]
        public async Task GenerateTokenAsync_UtilisateurValide_RetourneJwtEtRefreshToken()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockJwtService.Setup(j => j.GenerateTokenAsync(user))
                .ReturnsAsync(token);

            _mockRefreshTokenRepository.Setup(rt => rt.CreateAsync(It.IsAny<RefreshToken>()))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _refreshTokenService.GenerateTokenAsync(user);

            // Assert
            _mockJwtService.Verify(j => j.GenerateTokenAsync(user), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Once);

            Assert.Equal("example-jwt-token", result.jwt);
            Assert.False(string.IsNullOrEmpty(result.refreshToken));
        }


        // -- Refresh Token --
        [Fact]
        public async Task RefreshTokenAsync_DonneesValides_RetourneNouveauJwtEtRefreshToken()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";
            var newToken = "new-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = 1,
                IsRevoked = false
            };

            var newRefreshToken = new RefreshToken
            {
                Token = newToken,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync(refreshToken);

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _mockRefreshTokenRepository.Setup(rt => rt.RevokeAsync(refreshToken))
                .Returns(Task.CompletedTask);

            _mockJwtService.Setup(j => j.GenerateTokenAsync(user))
                .ReturnsAsync(newToken);

            _mockRefreshTokenRepository.Setup(rt => rt.CreateAsync(It.IsAny<RefreshToken>()))
                .ReturnsAsync(newRefreshToken);

            // Act
            var result = await _refreshTokenService.RefreshTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(refreshToken), Times.Once);
            _mockJwtService.Verify(j => j.GenerateTokenAsync(user), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Once);

            Assert.NotNull(result);
            Assert.Equal("new-jwt-token", result.Value.jwt);
            Assert.False(string.IsNullOrEmpty(result.Value.refreshToken));
        }

        [Fact]
        public async Task RefreshTokenAsync_TokenInexistant_RetourneNull()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _refreshTokenService.RefreshTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockUserManager.Verify(um => um.FindByIdAsync(It.IsAny<string>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(It.IsAny<RefreshToken>()), Times.Never);
            _mockJwtService.Verify(j => j.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Never);

            Assert.Null(result);
        }

        [Fact]
        public async Task RefreshTokenAsync_TokenExpire_RetourneNull()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(-1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _refreshTokenService.RefreshTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockUserManager.Verify(um => um.FindByIdAsync(It.IsAny<string>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(It.IsAny<RefreshToken>()), Times.Never);
            _mockJwtService.Verify(j => j.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Never);

            Assert.Null(result);
        }

        [Fact]
        public async Task RefreshTokenAsync_TokenRevoque_RetourneNull()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = true
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _refreshTokenService.RefreshTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockUserManager.Verify(um => um.FindByIdAsync(It.IsAny<string>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(It.IsAny<RefreshToken>()), Times.Never);
            _mockJwtService.Verify(j => j.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Never);

            Assert.Null(result);
        }

        [Fact]
        public async Task RefreshTokenAsync_UtilisateurInexistant_RetourneNull()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync(refreshToken);

            _mockUserManager.Setup(um => um.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _refreshTokenService.RefreshTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockUserManager.Verify(um => um.FindByIdAsync(user.Id.ToString()), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(It.IsAny<RefreshToken>()), Times.Never);
            _mockJwtService.Verify(j => j.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
            _mockRefreshTokenRepository.Verify(rt => rt.CreateAsync(It.Is<RefreshToken>(
                rt => rt.UserId == user.Id)), Times.Never);

            Assert.Null(result);
        }


        // -- Revoke Token --
        [Fact]
        public async Task RevokeTokenAsync_DonneesValides_RetourneTrue()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync(refreshToken);

            _mockRefreshTokenRepository.Setup(rt => rt.RevokeAsync(refreshToken))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _refreshTokenService.RevokeTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(refreshToken), Times.Once);

            Assert.True(result);
        }

        [Fact]
        public async Task RevokeTokenAsync_TokenInexistant_RetourneFalse()
        {
            // Arrange
            var user = CreerUtilisateurTest();
            var token = "example-jwt-token";

            var refreshToken = new RefreshToken
            {
                Token = token,
                Expiration = DateTime.UtcNow.AddDays(1),
                UserId = user.Id,
                IsRevoked = false
            };

            _mockRefreshTokenRepository.Setup(rt => rt.GetByTokenAsync(token))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _refreshTokenService.RevokeTokenAsync(token);

            // Assert
            _mockRefreshTokenRepository.Verify(rt => rt.GetByTokenAsync(token), Times.Once);
            _mockRefreshTokenRepository.Verify(rt => rt.RevokeAsync(It.IsAny<RefreshToken>()), Times.Never);

            Assert.False(result);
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
