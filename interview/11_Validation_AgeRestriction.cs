// PR: Add age validation for user registration
// Problem: No validation on date of birth and age requirements

using Microsoft.AspNetCore.Mvc;

namespace InterviewPR.Validation;

[ApiController]
[Route("api/[controller]")]
public class RegistrationController : ControllerBase
{
    private readonly IUserService _userService;

    public RegistrationController(IUserService userService)
    {
        _userService = userService;
    }

    // PROBLEM: No age validation
    [HttpPost("register/vulnerable")]
    public async Task<IActionResult> Register_Vulnerable([FromBody] RegisterRequest request)
    {
        await _userService.CreateUserAsync(request);
        return Ok(new { Message = "Registration successful" });
    }

    // FIXED: With age validation
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        // Check if date of birth is in the future
        if (request.DateOfBirth > DateTime.Now)
        {
            return BadRequest(new { Error = "Date of birth cannot be in the future" });
        }

        // Calculate age
        var age = DateTime.Now.Year - request.DateOfBirth.Year;
        if (request.DateOfBirth.Date > DateTime.Now.AddYears(-age))
        {
            age--;
        }

        // Check if user is at least 18 years old
        if (age < 18)
        {
            return BadRequest(new { Error = "You must be at least 18 years old to register" });
        }

        await _userService.CreateUserAsync(request);
        return Ok(new { Message = "Registration successful" });
    }
}

public class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
}

public interface IUserService
{
    Task CreateUserAsync(RegisterRequest request);
}
