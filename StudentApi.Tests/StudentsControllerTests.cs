using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolManagementASPBackend.Controllers.Students;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Services.Students;

namespace SchoolManagementASPBackend.Tests
{
    public class StudentsControllerTests
    {
        private readonly Mock<IStudentService> _serviceMock = new();

        private StudentsController CreateController()
        {
            var controller = new StudentsController(_serviceMock.Object);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            return controller;
        }

        private static CreateStudentRequest ValidRequest() => new()
        {
            UserId = 10,
            ProgrammeId = 2,
            AdmissionYear = DateTime.UtcNow.Year,
            Level = 100
        };

        private static StudentResponse ValidResponse() => new()
        {
            Id = 15,
            UserId = 10,
            ProgrammeId = 2,
            Level = 100,
            MatricNumber = "U-CS/2026/0023",
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com",
            ProgrammeName = "Computer Science"
        };

        [Fact]
        public async Task GetStudentById_ExistingStudent_ReturnsOk()
        {
            var response = ValidResponse();

            _serviceMock
                .Setup(s => s.GetStudentByIdAsync(
                    15, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var controller = CreateController();

            var result = await controller.GetStudentById(15);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedStudent =
                Assert.IsType<StudentResponse>(okResult.Value);

            Assert.Equal(15, returnedStudent.Id);
            Assert.Equal("John", returnedStudent.FirstName);
            Assert.Equal("Doe", returnedStudent.LastName);
            Assert.Equal("john@example.com", returnedStudent.Email);
            Assert.Equal("U-CS/2026/0023", returnedStudent.MatricNumber);

            _serviceMock.Verify(
                s => s.GetStudentByIdAsync(
                    15, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetStudentById_StudentNotFound_ReturnsNotFound()
        {
            _serviceMock
                .Setup(s => s.GetStudentByIdAsync(
                    999, It.IsAny<CancellationToken>()))
                .ReturnsAsync((StudentResponse?)null);

            var controller = CreateController();

            var result = await controller.GetStudentById(999);

            Assert.IsType<NotFoundResult>(result.Result);

            _serviceMock.Verify(
                s => s.GetStudentByIdAsync(
                    999, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateStudent_ValidRequest_ReturnsCreated()
        {
            var request = ValidRequest();
            var response = ValidResponse();

            _serviceMock
                .Setup(s => s.CreateStudentAsync(
                    request, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var controller = CreateController();

            var result = await controller.CreateStudent(request);

            var createdResult =
                Assert.IsType<CreatedAtActionResult>(result.Result);

            Assert.Equal(201, createdResult.StatusCode);

            var returnedStudent =
                Assert.IsType<StudentResponse>(createdResult.Value);

            Assert.Equal(15, returnedStudent.Id);
            Assert.Equal("John", returnedStudent.FirstName);
            Assert.Equal("john@example.com", returnedStudent.Email);
            Assert.Equal("U-CS/2026/0023", returnedStudent.MatricNumber);

            Assert.Equal(
                nameof(StudentsController.GetStudentById),
                createdResult.ActionName);

            Assert.Equal(15, createdResult.RouteValues!["id"]);

            _serviceMock.Verify(
                s => s.CreateStudentAsync(
                    request, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateStudent_ValidRequest_ReturnsOk()
        {
            var request = ValidRequest();
            request.Level = 200;

            var response = ValidResponse();
            response.Level = 200;

            _serviceMock
                .Setup(s => s.UpdateStudentAsync(
                    15, request, It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);

            var controller = CreateController();

            var result = await controller.UpdateStudent(15, request);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedStudent =
                Assert.IsType<StudentResponse>(okResult.Value);

            Assert.Equal(15, returnedStudent.Id);
            Assert.Equal(200, returnedStudent.Level);

            _serviceMock.Verify(
                s => s.UpdateStudentAsync(
                    15, request, It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}