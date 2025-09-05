using FluentValidation.TestHelper;
using TechSub.Identity.Api.Application.DTOs;
using TechSub.Identity.Api.Application.Validators;

namespace TechSub.Tests.Unit.Identity;

public class AuthValidatorsTests
{
    private readonly RegisterDtoValidator _registerValidator;
    private readonly LoginDtoValidator _loginValidator;
    private readonly ChangePasswordDtoValidator _changePasswordValidator;

    public AuthValidatorsTests()
    {
        _registerValidator = new RegisterDtoValidator();
        _loginValidator = new LoginDtoValidator();
        _changePasswordValidator = new ChangePasswordDtoValidator();
    }

    #region RegisterDtoValidator Tests

    [Fact]
    public void RegisterValidator_WithValidData_ShouldPass()
    {
        // Arrange
        var model = new RegisterDto
        {
            Email = "test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        // Act
        var result = _registerValidator.TestValidate(model);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RegisterValidator_WithEmptyEmail_ShouldFail()
    {
        // Arrange
        var model = new RegisterDto
        {
            Email = "",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        // Act
        var result = _registerValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void RegisterValidator_WithInvalidEmail_ShouldFail()
    {
        // Arrange
        var model = new RegisterDto
        {
            Email = "invalid-email",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        // Act
        var result = _registerValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("short")] // Too short
    [InlineData("nouppercase123!")] // No uppercase
    [InlineData("NOLOWERCASE123!")] // No lowercase
    [InlineData("NoNumbers!")] // No numbers
    [InlineData("NoSpecialChar123")] // No special characters
    public void RegisterValidator_WithWeakPassword_ShouldFail(string password)
    {
        // Arrange
        var model = new RegisterDto
        {
            Email = "test@example.com",
            Password = password,
            ConfirmPassword = password
        };

        // Act
        var result = _registerValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_WithPasswordMismatch_ShouldFail()
    {
        // Arrange
        var model = new RegisterDto
        {
            Email = "test@example.com",
            Password = "Password123!",
            ConfirmPassword = "DifferentPassword123!"
        };

        // Act
        var result = _registerValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    #endregion

    #region LoginDtoValidator Tests

    [Fact]
    public void LoginValidator_WithValidData_ShouldPass()
    {
        // Arrange
        var model = new LoginDto
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        // Act
        var result = _loginValidator.TestValidate(model);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void LoginValidator_WithEmptyEmail_ShouldFail()
    {
        // Arrange
        var model = new LoginDto
        {
            Email = "",
            Password = "Password123!"
        };

        // Act
        var result = _loginValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void LoginValidator_WithInvalidEmail_ShouldFail()
    {
        // Arrange
        var model = new LoginDto
        {
            Email = "not-an-email",
            Password = "Password123!"
        };

        // Act
        var result = _loginValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void LoginValidator_WithEmptyPassword_ShouldFail()
    {
        // Arrange
        var model = new LoginDto
        {
            Email = "test@example.com",
            Password = ""
        };

        // Act
        var result = _loginValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    #endregion

    #region ChangePasswordDtoValidator Tests

    [Fact]
    public void ChangePasswordValidator_WithValidData_ShouldPass()
    {
        // Arrange
        var model = new ChangePasswordDto
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmNewPassword = "NewPassword123!"
        };

        // Act
        var result = _changePasswordValidator.TestValidate(model);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ChangePasswordValidator_WithEmptyCurrentPassword_ShouldFail()
    {
        // Arrange
        var model = new ChangePasswordDto
        {
            CurrentPassword = "",
            NewPassword = "NewPassword123!",
            ConfirmNewPassword = "NewPassword123!"
        };

        // Act
        var result = _changePasswordValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.CurrentPassword);
    }

    [Fact]
    public void ChangePasswordValidator_WithWeakNewPassword_ShouldFail()
    {
        // Arrange
        var model = new ChangePasswordDto
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "weak",
            ConfirmNewPassword = "weak"
        };

        // Act
        var result = _changePasswordValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
    }

    [Fact]
    public void ChangePasswordValidator_WithNewPasswordMismatch_ShouldFail()
    {
        // Arrange
        var model = new ChangePasswordDto
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmNewPassword = "DifferentPassword123!"
        };

        // Act
        var result = _changePasswordValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ConfirmNewPassword);
    }

    [Fact]
    public void ChangePasswordValidator_WithSameOldAndNewPassword_ShouldFail()
    {
        // Arrange
        var model = new ChangePasswordDto
        {
            CurrentPassword = "SamePassword123!",
            NewPassword = "SamePassword123!",
            ConfirmNewPassword = "SamePassword123!"
        };

        // Act
        var result = _changePasswordValidator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
    }

    #endregion
}
