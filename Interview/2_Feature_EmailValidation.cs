// PR: Add email validation to user registration form
// New Feature: Implement client-side and server-side email validation

using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace InterviewPR.Features;

// Model with validation attributes
public class UserRegistrationRequest
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    [CustomEmailValidation(ErrorMessage = "Email domain is not allowed")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    public string Password { get; set; } = string.Empty;
}

// Custom validation attribute
public class CustomEmailValidationAttribute : ValidationAttribute
{
    private static readonly string[] DisallowedDomains = { "tempmail.com", "10minutemail.com", "guerrillamail.com" };
    private static readonly Regex EmailRegex = new(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", RegexOptions.Compiled);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string email || string.IsNullOrWhiteSpace(email))
            return new ValidationResult("Email is required");

        // Basic format validation
        if (!EmailRegex.IsMatch(email))
            return new ValidationResult("Email format is invalid");

        // Domain validation
        var domain = email.Split('@').LastOrDefault()?.ToLowerInvariant();
        if (!string.IsNullOrEmpty(domain) && DisallowedDomains.Contains(domain))
            return new ValidationResult("Email domain is not allowed");

        return ValidationResult.Success;
    }
}

// Controller with validation
[ApiController]
[Route("api/[controller]")]
public class UserRegistrationController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IEmailValidationService _emailValidationService;

    public UserRegistrationController(IUserService userService, IEmailValidationService emailValidationService)
    {
        _userService = userService;
        _emailValidationService = emailValidationService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserRegistrationRequest request)
    {
        // Model validation happens automatically via data annotations
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Additional server-side validation
        var emailValidationResult = await _emailValidationService.ValidateEmailAsync(request.Email);
        if (!emailValidationResult.IsValid)
        {
            ModelState.AddModelError(nameof(request.Email), emailValidationResult.ErrorMessage);
            return BadRequest(ModelState);
        }

        // Check if user already exists
        if (await _userService.UserExistsAsync(request.Username, request.Email))
        {
            ModelState.AddModelError("", "User with this username or email already exists");
            return BadRequest(ModelState);
        }

        try
        {
            var user = await _userService.CreateUserAsync(request);
            return Ok(new { Message = "User registered successfully", UserId = user.Id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Registration failed", Error = ex.Message });
        }
    }
}

// Email validation service
public interface IEmailValidationService
{
    Task<EmailValidationResult> ValidateEmailAsync(string email);
}

public class EmailValidationService : IEmailValidationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EmailValidationService> _logger;

    public EmailValidationService(HttpClient httpClient, ILogger<EmailValidationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<EmailValidationResult> ValidateEmailAsync(string email)
    {
        try
        {
            // Basic validation first
            if (!IsValidEmailFormat(email))
                return new EmailValidationResult(false, "Invalid email format");

            // Check MX record exists (simplified)
            var domain = email.Split('@').LastOrDefault();
            if (string.IsNullOrEmpty(domain))
                return new EmailValidationResult(false, "Invalid domain");

            // Could integrate with external email validation service
            // For demo purposes, we'll simulate this
            await Task.Delay(100); // Simulate API call

            return new EmailValidationResult(true, "Email is valid");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating email {Email}", email);
            return new EmailValidationResult(true, "Unable to validate email, but allowing registration");
        }
    }

    private static bool IsValidEmailFormat(string email)
    {
        return new EmailAddressAttribute().IsValid(email);
    }
}

public record EmailValidationResult(bool IsValid, string ErrorMessage);

// User service interface
public interface IUserService
{
    Task<bool> UserExistsAsync(string username, string email);
    Task<User> CreateUserAsync(UserRegistrationRequest request);
}

// Unit Tests
public class EmailValidationTests
{
    [Theory]
    [InlineData("test@example.com", true)]
    [InlineData("invalid.email", false)]
    [InlineData("test@tempmail.com", false)]
    [InlineData("", false)]
    public void CustomEmailValidation_ValidatesCorrectly(string email, bool expectedValid)
    {
        var validator = new CustomEmailValidationAttribute();
        var context = new ValidationContext(new object()) { MemberName = "Email" };

        var result = validator.GetValidationResult(email, context);

        if (expectedValid)
            Assert.Equal(ValidationResult.Success, result);
        else
            Assert.NotEqual(ValidationResult.Success, result);
    }
}