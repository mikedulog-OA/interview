// PR: Add email format validation for newsletter signup
// Problem: No validation allows malformed emails

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace InterviewPR.Validation;

[ApiController]
[Route("api/[controller]")]
public class NewsletterController : ControllerBase
{
    private readonly INewsletterService _service;

    public NewsletterController(INewsletterService service)
    {
        _service = service;
    }

    // PROBLEM: No email validation
    [HttpPost("subscribe/vulnerable")]
    public async Task<IActionResult> Subscribe_Vulnerable([FromBody] SubscribeRequest request)
    {
        await _service.AddSubscriberAsync(request.Email);
        return Ok(new { Message = "Subscribed successfully" });
    }

    // FIXED: With email validation
    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe([FromBody] SubscribeRequest request)
    {
        // Check if email is null or empty
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { Error = "Email is required" });
        }

        // Validate email format
        var emailValidator = new EmailAddressAttribute();
        if (!emailValidator.IsValid(request.Email))
        {
            return BadRequest(new { Error = "Invalid email format" });
        }

        await _service.AddSubscriberAsync(request.Email);
        return Ok(new { Message = "Subscribed successfully" });
    }
}

public class SubscribeRequest
{
    public string Email { get; set; } = string.Empty;
}

public interface INewsletterService
{
    Task AddSubscriberAsync(string email);
}
