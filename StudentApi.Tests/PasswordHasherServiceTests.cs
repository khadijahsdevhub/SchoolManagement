using SchoolManagementASPBackend.Services.Users;

namespace SchoolManagementASPBackend.Tests;

public class PasswordHasherServiceTests
{
    [Fact]
    public void PasswordHasher_ShouldHashAndVerifyPassword()
    {
        // Arrange
        var hasher = new PasswordHasherService();
        var password = "Password123!";

        // Act
        var passwordHash = hasher.HashPassword(password);

        var correctPasswordResult =
            hasher.VerifyPassword(password, passwordHash);

        var wrongPasswordResult =
            hasher.VerifyPassword("WrongPassword", passwordHash);

        // Assert
        Assert.False(string.IsNullOrEmpty(passwordHash));
        Assert.True(correctPasswordResult);
        Assert.False(wrongPasswordResult);
    }

    [Fact]
    public void PasswordHasher_ShouldGenerateDifferentHashesForSamePassword()
    {
        // Arrange
        var hasher = new PasswordHasherService();
        var password = "Password123!";

        // Act
        var hash1 = hasher.HashPassword(password);
        var hash2 = hasher.HashPassword(password);

        // Assert
        Assert.NotEqual(hash1, hash2);

        Assert.True(hasher.VerifyPassword(password, hash1));
        Assert.True(hasher.VerifyPassword(password, hash2));
    }
}