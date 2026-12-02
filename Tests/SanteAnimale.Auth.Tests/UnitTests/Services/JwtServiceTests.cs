using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using SanteAnimale.Auth.Api.Entities;
using SanteAnimale.Auth.Api.Services.Implementations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SanteAnimale.Auth.Tests.UnitTests.Services
{
    public class JwtServiceTests
    {
        private readonly JwtService _jwtService;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
        private readonly Mock<IConfiguration> _mockConfiguration;

        public JwtServiceTests()
        {
            _mockUserManager = new Mock<UserManager<ApplicationUser>>(
                Mock.Of<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);

            _mockConfiguration = new Mock<IConfiguration>();

            _jwtService = new JwtService(_mockConfiguration.Object, _mockUserManager.Object);
        }


        // -- Generate Token --
        [Fact]
        public async Task GenerateTokenAsync_DonneesValides_RetourneToken()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            ConfigurerConfigurationValide();

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>{ "User" });

            // Act
            var result = await _jwtService.GenerateTokenAsync(user);

            // Assert
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.False(string.IsNullOrWhiteSpace(result));
        }

        [Fact]
        public async Task GenerateTokenAsync_EmailNull_RetourneToken()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = 1,
                Email = null
            };

            ConfigurerConfigurationValide();

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>());

            // Act
            var result = await _jwtService.GenerateTokenAsync(user);

            // Assert
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.False(string.IsNullOrWhiteSpace(result));
        }

        [Fact]
        public async Task GenerateTokenAsync_DureeInvalide_RetourneInvalidOperationException()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            _mockConfiguration.Setup(c => c["Jwt:Key"])
                .Returns("UneCleJwtSuperLonguePourLesTests123456789");

            _mockConfiguration.Setup(c => c["Jwt:DurationInMinutes"])
                .Returns("abc");

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string>());

            // Act & Assert
            var result = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _jwtService.GenerateTokenAsync(user));

            _mockConfiguration.Verify(c => c["Jwt:Key"], Times.Once);
            _mockConfiguration.Verify(c => c["Jwt:DurationInMinutes"], Times.Once);
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.Equal("La durée du JWT est invalide.", result.Message);
        }

        [Fact]
        public async Task GenerateTokenAsync_AvecRole_GenereClaimRole()
        {
            // Arrange
            var user = CreerUtilisateurTest();

            ConfigurerConfigurationValide();

            _mockUserManager.Setup(um => um.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "Admin" });

            // Act
            var tokenString = await _jwtService.GenerateTokenAsync(user);

            var handler = new JwtSecurityTokenHandler();

            var token = handler.ReadJwtToken(tokenString);

            // Assert
            _mockUserManager.Verify(um => um.GetRolesAsync(user), Times.Once);

            Assert.Contains(token.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        }


        // Méthodes utilitaires
        private void ConfigurerConfigurationValide()
        {
            _mockConfiguration
                .Setup(c => c["Jwt:Key"])
                .Returns("UneCleJwtSuperLonguePourLesTests123456789");

            _mockConfiguration
                .Setup(c => c["Jwt:Issuer"])
                .Returns("SanteAnimale");

            _mockConfiguration
                .Setup(c => c["Jwt:Audience"])
                .Returns("SanteAnimale");

            _mockConfiguration
                .Setup(c => c["Jwt:DurationInMinutes"])
                .Returns("60");
        }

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
