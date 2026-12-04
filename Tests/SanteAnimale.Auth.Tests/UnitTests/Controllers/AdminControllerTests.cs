using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using SanteAnimale.Auth.Api.Controllers;
using SanteAnimale.Auth.Api.DTOs.Admin;
using SanteAnimale.Auth.Api.Services.Interfaces;

namespace SanteAnimale.Auth.Tests.UnitTests.Controllers
{
    public class AdminControllerTests
    {
        private readonly AdminController _adminController;
        private readonly Mock<IAdminService> _mockAdminService;
        private readonly Mock<ILogger<AdminController>> _mockLogger;

        public AdminControllerTests()
        {
            _mockAdminService = new Mock<IAdminService>();
            _mockLogger = new Mock<ILogger<AdminController>>();
            _adminController = new AdminController(_mockAdminService.Object, _mockLogger.Object);
        }


        // -- Get All Users --
        [Fact]
        public async Task GetAllUsersAsync_DonneesValides_RetourneOkEtListeUtilisateurs()
        {
            // Arrange
            var usersDto = new List<UserReadDTO>
            {
                new UserReadDTO
                {
                    Id = 1,
                    Email = "email1@example.com",
                    Role = "Admin"
                },
                new UserReadDTO
                {
                    Id = 2,
                    Email = "email2@example.com",
                    Role = "User"
                }
            };

            _mockAdminService.Setup(s => s.GetAllUsersAsync())
                .ReturnsAsync(usersDto);

            // Act
            var result = await _adminController.GetAllUsersAsync();

            // Assert
            _mockAdminService.Verify(s => s.GetAllUsersAsync(), Times.Once);

            var okResult = Assert.IsType<OkObjectResult>(result);
            var resultUsers = Assert.IsAssignableFrom<IEnumerable<UserReadDTO>>(okResult.Value);

            Assert.Equal(usersDto.Count, resultUsers.Count());
            Assert.Contains(resultUsers, u => u.Id == 1 && u.Email == "email1@example.com" && u.Role == "Admin");
            Assert.Contains(resultUsers, u => u.Id == 2 && u.Email == "email2@example.com" && u.Role == "User");
        }

        [Fact]
        public async Task GetAllUsersAsync_ServiceLanceException_RetourneInternalServerError()
        {
            // Arrange
            _mockAdminService.Setup(s => s.GetAllUsersAsync())
                .ThrowsAsync(new Exception("Erreur inattendue."));

            // Act
            var result = await _adminController.GetAllUsersAsync();

            // Assert
            _mockAdminService.Verify(s => s.GetAllUsersAsync(), Times.Once);

            var internalServerErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, internalServerErrorResult.StatusCode);
            Assert.Equal("Une erreur interne est survenue.", internalServerErrorResult.Value);
        }


        // -- Get User By Id --
        [Fact]
        public async Task GetUserByIdAsync_DonneesValides_RetourneOkEtUtilisateur()
        {
            // Arrange
            var userId = 1;

            var userDto = new UserReadDTO
            {
                Id = userId,
                Email = "email@example.com",
                Role = "User"
            };

            _mockAdminService.Setup(s => s.GetUserByIdAsync(userId))
                .ReturnsAsync(userDto);

            // Act
            var result = await _adminController.GetUserByIdAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByIdAsync(userId), Times.Once);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(userDto, okResult.Value);
        }

        [Fact]
        public async Task GetUserByIdAsync_ServiceLanceInvalidOperationException_RetourneNotFound()
        {
            // Arrange
            var userId = 1;
            
            _mockAdminService.Setup(s => s.GetUserByIdAsync(userId))
                .ThrowsAsync(new InvalidOperationException("Utilisateur non trouvé."));

            // Act
            var result = await _adminController.GetUserByIdAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByIdAsync(userId), Times.Once);

            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Utilisateur non trouvé.", notFoundResult.Value);
        }

        [Fact]
        public async Task GetUserByIdAsync_ServiceLanceException_RetourneInternalServerError()
        {
            // Arrange
            var userId = 1;
            
            _mockAdminService.Setup(s => s.GetUserByIdAsync(userId))
                .ThrowsAsync(new Exception("Erreur inattendue."));

            // Act
            var result = await _adminController.GetUserByIdAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByIdAsync(userId), Times.Once);

            var internalServerErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, internalServerErrorResult.StatusCode);
            Assert.Equal("Une erreur interne est survenue.", internalServerErrorResult.Value);
        }


        // -- Get User By Email --
        [Fact]
        public async Task GetUserByEmailAsync_DonneesValides_RetourneOkEtUtilisateur()
        {
            // Arrange
            var email = "email@example.com";

            var userDto = new UserReadDTO
            {
                Id = 1,
                Email = email,
                Role = "User"
            };

            _mockAdminService.Setup(s => s.GetUserByEmailAsync(email))
                .ReturnsAsync(userDto);

            // Act
            var result = await _adminController.GetUserByEmailAsync(email);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByEmailAsync(email), Times.Once);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(userDto, okResult.Value);
        }

        [Fact]
        public async Task GetUserByEmailAsync_ServiceLanceInvalidOperationException_RetourneNotFound()
        {
            // Arrange
            var email = "email@example.com";

            _mockAdminService.Setup(s => s.GetUserByEmailAsync(email))
                .ThrowsAsync(new InvalidOperationException("Utilisateur non trouvé."));

            // Act
            var result = await _adminController.GetUserByEmailAsync(email);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByEmailAsync(email), Times.Once);

            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Utilisateur non trouvé.", notFoundResult.Value);
        }

        [Fact]
        public async Task GetUserByEmailAsync_ServiceLanceException_RetourneInternalServerError()
        {
            // Arrange
            var email = "email@example.com";
            
            _mockAdminService.Setup(s => s.GetUserByEmailAsync(email))
                .ThrowsAsync(new Exception("Erreur inattendue."));

            // Act
            var result = await _adminController.GetUserByEmailAsync(email);

            // Assert
            _mockAdminService.Verify(s => s.GetUserByEmailAsync(email), Times.Once);

            var internalServerErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, internalServerErrorResult.StatusCode);
            Assert.Equal("Une erreur interne est survenue.", internalServerErrorResult.Value);
        }


        // -- Delete User Account --
        [Fact]
        public async Task DeleteUserAccountAsync_DonneesValides_RetourneNoContent()
        {
            // Arrange
            var userId = 1;

            _mockAdminService.Setup(s => s.DeleteUserAccountAsync(userId))
                    .Returns(Task.CompletedTask);

            // Act
            var result = await _adminController.DeleteUserAccountAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.DeleteUserAccountAsync(userId), Times.Once);

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task DeleteUserAccountAsync_ServiceLanceInvalidOperationException_RetourneBadRequest()
        {
            // Arrange
            var userId = 1;

            _mockAdminService.Setup(s => s.DeleteUserAccountAsync(userId))
                .ThrowsAsync(new InvalidOperationException("Impossible de supprimer un compte administrateur."));

            // Act
            var result = await _adminController.DeleteUserAccountAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.DeleteUserAccountAsync(userId), Times.Once);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Impossible de supprimer un compte administrateur.", badRequestResult.Value);
        }

        [Fact]
        public async Task DeleteUserAccountAsync_ServiceLanceException_RetourneInternalServerError()
        {
            // Arrange
            var userId = 1;

            _mockAdminService.Setup(s => s.DeleteUserAccountAsync(userId))
                .ThrowsAsync(new Exception("Erreur inattendue."));

            // Act
            var result = await _adminController.DeleteUserAccountAsync(userId);

            // Assert
            _mockAdminService.Verify(s => s.DeleteUserAccountAsync(userId), Times.Once);

            var internalServerErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, internalServerErrorResult.StatusCode);
            Assert.Equal("Une erreur interne est survenue.", internalServerErrorResult.Value);
        }
    }
}
