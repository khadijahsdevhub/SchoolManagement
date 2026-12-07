using Microsoft.Extensions.Logging;
using Moq;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Students;
using SchoolManagementASPBackend.Services.Students;

namespace SchoolManagementASPBackend.Tests
{
    public class StudentServiceTests
    {

        private readonly Mock<IStudentRepository> _repositoryMock = new();
        private readonly Mock<ILogger<StudentService>> _loggerMock = new();

        private StudentService CreateService() =>
       new(_repositoryMock.Object, _loggerMock.Object);

        private static CreateStudentRequest ValidRequest() => new()
        {
            UserId = 10,
            ProgrammeId = 2,
            AdmissionYear = DateTime.UtcNow.Year,
            Level = 100
        };

        private static Student CreateStudent() => new()
        {
            Id = 15,
            UserId = 10,
            ProgrammeId = 2,
            AdmissionYear = DateTime.UtcNow.Year,
            Level = 100,
            MatricNumber = "U-CS/2026/0023",
            User = new User
            {
                Id = 10,
                FirstName = "John",
                LastName = "Doe",
                Email = "john@example.com"
            },
            Programme = new Programme
            {
                Id = 2,
                Name = "Computer Science"
            }
        };

        [Fact]
        public async Task GetStudentByIdAsync_ValidId_ReturnsStudent()
        {
            // Arrange
            var student = CreateStudent();

            _repositoryMock
           .Setup(r => r.GetStudentByIdAsync(
               15, It.IsAny<CancellationToken>()))
           .ReturnsAsync(student);

            var service = CreateService();

            var result = await service.GetStudentByIdAsync(
                15, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(15, result.Id);
            Assert.Equal(10, result.UserId);
            Assert.Equal("John", result.FirstName);
            Assert.Equal("Doe", result.LastName);
            Assert.Equal("john@example.com", result.Email);
            Assert.Equal("U-CS/2026/0023", result.MatricNumber);
            Assert.Equal("Computer Science", result.ProgrammeName);

        }

        [Fact]
        public async Task GetStudentByIdAsync_InvalidId_ThrowsException()
        {
            var service = CreateService();

            var exception = await Assert.ThrowsAsync<InvalidResourceIdException>(
                () => service.GetStudentByIdAsync(
                    0, CancellationToken.None));

            Assert.Equal(
                "Student ID must be greater than zero.",
                exception.Message);

            _repositoryMock.Verify(
                r => r.GetStudentByIdAsync(
                    It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetStudentByIdAsync_UnknownId_ReturnsNull()
        {
            _repositoryMock
                .Setup(r => r.GetStudentByIdAsync(
                    999, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Student?)null);

            var service = CreateService();

            var result = await service.GetStudentByIdAsync(
                999, CancellationToken.None);

            Assert.Null(result);
        }

        [Fact]
        public async Task CreateStudentAsync_ValidRequest_ReturnsStudentResponse()
        {
            var request = ValidRequest();
            var student = CreateStudent();

            _repositoryMock
                .Setup(r => r.UserExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _repositoryMock
                .Setup(r => r.StudentProfileExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _repositoryMock
                .Setup(r => r.ProgrammeExistsAsync(
                    request.ProgrammeId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _repositoryMock
                .Setup(r => r.CreateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(student.Id);

            _repositoryMock
                .Setup(r => r.GetStudentByIdAsync(
                    student.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(student);

            var service = CreateService();

            var result = await service.CreateStudentAsync(
                request, CancellationToken.None);

            Assert.Equal(student.Id, result.Id);
            Assert.Equal(student.UserId, result.UserId);
            Assert.Equal(student.MatricNumber, result.MatricNumber);

            _repositoryMock.Verify(
                r => r.CreateStudentAsync(
                    It.Is<Student>(s =>
                        s.UserId == request.UserId &&
                        s.ProgrammeId == request.ProgrammeId &&
                        s.AdmissionYear == request.AdmissionYear &&
                        s.Level == request.Level),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateStudentAsync_UnknownUser_ThrowsResourceNotFoundException()
        {
            var request = ValidRequest();

            _repositoryMock
                .Setup(r => r.UserExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var service = CreateService();

            await Assert.ThrowsAsync<ResourceNotFoundException>(
                () => service.CreateStudentAsync(
                    request, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.CreateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateStudentAsync_ExistingStudentProfile_ThrowsDuplicateResourceException()
        {
            var request = ValidRequest();

            _repositoryMock
                .Setup(r => r.UserExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _repositoryMock
                .Setup(r => r.StudentProfileExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var service = CreateService();

            await Assert.ThrowsAsync<DuplicateResourceException>(
                () => service.CreateStudentAsync(
                    request, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.CreateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Theory]
        [InlineData(1999)]
        [InlineData(2100)]
        public async Task CreateStudentAsync_InvalidAdmissionYear_ThrowsArgumentException(
            int year)
        {
            var request = ValidRequest();
            request.AdmissionYear = year;

            var service = CreateService();

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateStudentAsync(
                    request, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.CreateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Theory]
        [InlineData(50)]
        [InlineData(150)]
        [InlineData(1000)]
        public async Task CreateStudentAsync_InvalidLevel_ThrowsArgumentException(
            int level)
        {
            var request = ValidRequest();
            request.Level = level;

            _repositoryMock
                .Setup(r => r.UserExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _repositoryMock
                .Setup(r => r.StudentProfileExistsAsync(
                    request.UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _repositoryMock
                .Setup(r => r.ProgrammeExistsAsync(
                    request.ProgrammeId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var service = CreateService();

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateStudentAsync(
                    request, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.CreateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateStudentAsync_ValidLevel_UpdatesStudent()
        {
            var existing = CreateStudent();
            var request = ValidRequest();
            request.Level = 200;

            _repositoryMock
                .Setup(r => r.GetStudentByIdAsync(
                    existing.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);

            _repositoryMock
                .Setup(r => r.UpdateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Student student, CancellationToken _) => student);

            var service = CreateService();

            var result = await service.UpdateStudentAsync(
                existing.Id, request, CancellationToken.None);

            Assert.Equal(200, result.Level);

            _repositoryMock.Verify(
                r => r.UpdateStudentAsync(
                    It.Is<Student>(s => s.Level == 200),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateStudentAsync_UnknownStudent_ThrowsResourceNotFoundException()
        {
            _repositoryMock
                .Setup(r => r.GetStudentByIdAsync(
                    999, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Student?)null);

            var service = CreateService();

            await Assert.ThrowsAsync<ResourceNotFoundException>(
                () => service.UpdateStudentAsync(
                    999, ValidRequest(), CancellationToken.None));

            _repositoryMock.Verify(
                r => r.UpdateStudentAsync(
                    It.IsAny<Student>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetStudentsAsync_InvalidPage_ThrowsArgumentException()
        {
            var parameters = new StudentQueryParameters { Page = 0 };

            var service = CreateService();

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.GetStudentsAsync(
                    parameters, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.GetStudentsAsync(
                    It.IsAny<StudentQueryParameters>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetStudentsAsync_InvalidSortField_ThrowsArgumentException()
        {
            var parameters = new StudentQueryParameters
            {
                Page = 1,
                PageSize = 10,
                SortBy = "password"
            };

            var service = CreateService();

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.GetStudentsAsync(
                    parameters, CancellationToken.None));

            _repositoryMock.Verify(
                r => r.GetStudentsAsync(
                    It.IsAny<StudentQueryParameters>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }

    }
