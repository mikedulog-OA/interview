// PR: Fix SQL injection vulnerability in user search
// Problem: Raw SQL concatenation allows SQL injection attacks

using Microsoft.EntityFrameworkCore;

namespace InterviewPR.Security;

public class UserSearchService
{
    private readonly DbContext _context;

    public UserSearchService(DbContext context)
    {
        _context = context;
    }

    // VULNERABLE: SQL Injection
    public async Task<List<UserDto>> SearchUsers_Vulnerable(string searchTerm)
    {
        var sql = $"SELECT * FROM Users WHERE Username LIKE '%{searchTerm}%' OR Email LIKE '%{searchTerm}%'";
        return await _context.Database.SqlQueryRaw<UserDto>(sql).ToListAsync();
    }

    // FIXED: Using parameterized query
    public async Task<List<UserDto>> SearchUsers(string searchTerm)
    {
        var sql = "SELECT * FROM Users WHERE Username LIKE '%' + {0} + '%' OR Email LIKE '%' + {0} + '%'";
        return await _context.Database.SqlQueryRaw<UserDto>(sql, searchTerm).ToListAsync();
    }
}

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
