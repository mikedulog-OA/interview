// PR: Fix SQL injection in login endpoint
// Problem: User credentials are concatenated directly into SQL query

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InterviewPR.Security;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DbContext _context;

    public AuthController(DbContext context)
    {
        _context = context;
    }

    // VULNERABLE: SQL Injection in authentication
    [HttpPost("login/vulnerable")]
    public async Task<IActionResult> Login_Vulnerable([FromBody] LoginRequest request)
    {
        var sql = $"SELECT * FROM Users WHERE Username = '{request.Username}' AND Password = '{request.Password}'";
        var user = await _context.Database.SqlQueryRaw<UserAccount>(sql).FirstOrDefaultAsync();

        if (user != null)
            return Ok(new { Token = "jwt-token-here" });

        return Unauthorized();
    }

    // FIXED: Using parameterized query
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var sql = "SELECT * FROM Users WHERE Username = {0} AND Password = {1}";
        var user = await _context.Database.SqlQueryRaw<UserAccount>(sql, request.Username, request.Password)
            .FirstOrDefaultAsync();

        if (user != null)
            return Ok(new { Token = "jwt-token-here" });

        return Unauthorized();
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class UserAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
