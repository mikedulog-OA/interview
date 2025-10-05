// PR: Fix SQL injection in dynamic sorting
// Problem: Column name from user input used directly in SQL

using Microsoft.EntityFrameworkCore;

namespace InterviewPR.Security;

public class ProductListService
{
    private readonly DbContext _context;

    public ProductListService(DbContext context)
    {
        _context = context;
    }

    // VULNERABLE: SQL Injection via ORDER BY
    public async Task<List<ProductInfo>> GetProducts_Vulnerable(string sortBy)
    {
        var sql = $"SELECT Id, Name, Price FROM Products ORDER BY {sortBy}";
        return await _context.Database.SqlQueryRaw<ProductInfo>(sql).ToListAsync();
    }

    // FIXED: Using whitelist validation
    public async Task<List<ProductInfo>> GetProducts(string sortBy)
    {
        // Whitelist of allowed column names
        var allowedColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Id", "Name", "Price"
        };

        // Validate the sort column
        if (!allowedColumns.Contains(sortBy))
        {
            sortBy = "Id"; // Default to safe column
        }

        var sql = $"SELECT Id, Name, Price FROM Products ORDER BY {sortBy}";
        return await _context.Database.SqlQueryRaw<ProductInfo>(sql).ToListAsync();
    }
}

public class ProductInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
