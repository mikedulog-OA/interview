// PR: Add input sanitization to prevent SQL injection
// Security: Implement parameterized queries and input validation

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System.Web;

namespace Interview.Security;

// BEFORE: Vulnerable to SQL injection and XSS attacks

public class ProductController_Vulnerable
{
    private readonly ApplicationDbContext _context;

    public ProductController_Vulnerable(ApplicationDbContext context)
    {
        _context = context;
    }

    // VULNERABLE: Direct string concatenation leads to SQL injection
    [HttpGet("search")]
    public async Task<IActionResult> SearchProducts_Vulnerable(string query, string category)
    {
        // DANGER: SQL Injection vulnerability
        var sql = $"SELECT * FROM Products WHERE Name LIKE '%{query}%' AND Category = '{category}'";
        var products = await _context.Products.FromSqlRaw(sql).ToListAsync();
        
        return new OkObjectResult(products);
    }

    // VULNERABLE: No input validation or sanitization
    [HttpPost]
    public async Task<IActionResult> CreateProduct_Vulnerable([FromBody] dynamic productData)
    {
        // DANGER: No validation, could contain malicious scripts
        var product = new Product
        {
            Name = productData.name,           // Could contain <script> tags
            Description = productData.description,  // XSS vulnerability
            Price = productData.price
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        
        return new OkObjectResult(product);
    }
}

// AFTER: Secure implementation with proper input sanitization

[ApiController]
[Route("api/[controller]")]
public class ProductController_Secure : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IInputSanitizer _sanitizer;
    private readonly ILogger<ProductController_Secure> _logger;

    public ProductController_Secure(
        ApplicationDbContext context, 
        IInputSanitizer sanitizer,
        ILogger<ProductController_Secure> logger)
    {
        _context = context;
        _sanitizer = sanitizer;
        _logger = logger;
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchProducts_Secure([FromQuery] ProductSearchRequest request)
    {
        // Validate input using model validation
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Invalid search request: {Errors}", 
                string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return BadRequest(ModelState);
        }

        try
        {
            // Use parameterized queries - EF Core automatically parameterizes
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Query))
            {
                // Sanitize search input
                var sanitizedQuery = _sanitizer.SanitizeSearchInput(request.Query);
                
                // Use parameterized query - safe from SQL injection
                query = query.Where(p => p.Name.Contains(sanitizedQuery) ||
                                       p.Description.Contains(sanitizedQuery));
            }

            if (!string.IsNullOrWhiteSpace(request.Category))
            {
                // Validate category against allowed values
                var sanitizedCategory = _sanitizer.SanitizeInput(request.Category);
                query = query.Where(p => p.Category.Name == sanitizedCategory);
            }

            var products = await query
                .Select(p => new ProductResponseDto  // Use DTOs to control output
                {
                    Id = p.Id,
                    Name = _sanitizer.SanitizeOutput(p.Name),  // Sanitize output for XSS prevention
                    Description = _sanitizer.SanitizeHtml(p.Description),
                    Price = p.Price,
                    CategoryName = p.Category.Name
                })
                .Take(100)  // Limit results to prevent DoS
                .ToListAsync();

            return Ok(new { Products = products, Count = products.Count });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching products with query: {Query}", request.Query);
            return StatusCode(500, new { Message = "Search failed" });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct_Secure([FromBody] CreateProductRequest request)
    {
        // Model validation happens automatically
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            // Additional security validation
            var securityValidation = _sanitizer.ValidateInput(request);
            if (!securityValidation.IsValid)
            {
                _logger.LogWarning("Security validation failed for product creation: {Errors}", 
                    string.Join(", ", securityValidation.Errors));
                return BadRequest(new { Errors = securityValidation.Errors });
            }

            var product = new Product
            {
                Name = _sanitizer.SanitizeInput(request.Name),
                Description = _sanitizer.SanitizeHtml(request.Description),
                Price = request.Price,
                CategoryId = request.CategoryId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity?.Name ?? "system"  // Track who created the record
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Product created successfully: {ProductId} by {User}", 
                product.Id, User.Identity?.Name);

            // Return sanitized response
            var response = new ProductResponseDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price
            };

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return StatusCode(500, new { Message = "Product creation failed" });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProduct(int id)
    {
        // Validate ID parameter
        if (id <= 0)
        {
            return BadRequest(new { Message = "Invalid product ID" });
        }

        // Use parameterized query
        var product = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.Id == id)  // EF Core automatically parameterizes this
            .Select(p => new ProductResponseDto
            {
                Id = p.Id,
                Name = _sanitizer.SanitizeOutput(p.Name),
                Description = _sanitizer.SanitizeHtml(p.Description),
                Price = p.Price,
                CategoryName = p.Category.Name
            })
            .FirstOrDefaultAsync();

        if (product == null)
        {
            return NotFound();
        }

        return Ok(product);
    }
}

// Input sanitization service
public interface IInputSanitizer
{
    string SanitizeInput(string input);
    string SanitizeSearchInput(string input);
    string SanitizeHtml(string html);
    string SanitizeOutput(string output);
    SecurityValidationResult ValidateInput(CreateProductRequest request);
}

public class InputSanitizer : IInputSanitizer
{
    private static readonly Regex SqlInjectionPattern = new(
        @"(\b(ALTER|CREATE|DELETE|DROP|EXEC(UTE){0,1}|INSERT|SELECT|UNION|UPDATE)\b)|('|('')|(\-\-)|(/\*)|(\*/)|(\bOR\b|\bAND\b))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex XssPattern = new(
        @"<script[^>]*>.*?</script>|<iframe[^>]*>.*?</iframe>|javascript:|vbscript:|onload=|onerror=",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AllowedCharsPattern = new(
        @"^[a-zA-Z0-9\s\-_.,!?()]+$",
        RegexOptions.Compiled);

    public string SanitizeInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Remove potential SQL injection patterns
        var sanitized = SqlInjectionPattern.Replace(input, "");
        
        // Remove XSS patterns
        sanitized = XssPattern.Replace(sanitized, "");
        
        // Encode HTML entities
        sanitized = HttpUtility.HtmlEncode(sanitized);
        
        // Limit length
        if (sanitized.Length > 500)
            sanitized = sanitized[..500];

        return sanitized.Trim();
    }

    public string SanitizeSearchInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // More restrictive for search terms
        var sanitized = input.Replace("'", "").Replace("\"", "").Replace(";", "");
        
        // Only allow alphanumeric, spaces, and basic punctuation
        if (!AllowedCharsPattern.IsMatch(sanitized))
        {
            // Remove any non-allowed characters
            sanitized = Regex.Replace(sanitized, @"[^\w\s\-_.,!?()]", "");
        }

        return sanitized.Trim();
    }

    public string SanitizeHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        // Use a proper HTML sanitizer library like HtmlSanitizer in production
        // For this example, we'll do basic sanitization
        
        // Remove script tags and event handlers
        var sanitized = XssPattern.Replace(html, "");
        
        // Allow only safe HTML tags
        var allowedTags = new[] { "p", "br", "strong", "em", "ul", "ol", "li" };
        
        // In production, use a library like HtmlSanitizer
        // This is a simplified implementation
        sanitized = Regex.Replace(sanitized, @"<(?!/?(" + string.Join("|", allowedTags) + @")\b)[^>]*>", "");

        return sanitized;
    }

    public string SanitizeOutput(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return string.Empty;

        // Encode for safe output to prevent XSS
        return HttpUtility.HtmlEncode(output);
    }

    public SecurityValidationResult ValidateInput(CreateProductRequest request)
    {
        var errors = new List<string>();

        // Check for malicious patterns
        if (SqlInjectionPattern.IsMatch(request.Name) || SqlInjectionPattern.IsMatch(request.Description))
        {
            errors.Add("Input contains potentially malicious content");
        }

        if (XssPattern.IsMatch(request.Name) || XssPattern.IsMatch(request.Description))
        {
            errors.Add("Input contains potentially malicious scripts");
        }

        // Business logic validation
        if (request.Price < 0 || request.Price > 1000000)
        {
            errors.Add("Price is outside acceptable range");
        }

        return new SecurityValidationResult(errors.Count == 0, errors);
    }
}

// Request/Response DTOs with validation
public class ProductSearchRequest
{
    [StringLength(100, ErrorMessage = "Search query too long")]
    [RegularExpression(@"^[a-zA-Z0-9\s\-_.,!?()]*$", ErrorMessage = "Search query contains invalid characters")]
    public string? Query { get; set; }

    [StringLength(50, ErrorMessage = "Category name too long")]
    public string? Category { get; set; }

    [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
    public int PageSize { get; set; } = 20;

    [Range(0, int.MaxValue, ErrorMessage = "Page must be non-negative")]
    public int Page { get; set; } = 0;
}

public class CreateProductRequest
{
    [Required(ErrorMessage = "Product name is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Product name must be between 1 and 200 characters")]
    [RegularExpression(@"^[a-zA-Z0-9\s\-_.,!?()]+$", ErrorMessage = "Product name contains invalid characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description too long")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999.99, ErrorMessage = "Price must be between $0.01 and $999,999.99")]
    public decimal Price { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Category ID must be positive")]
    public int CategoryId { get; set; }
}

public class ProductResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

// Enhanced Product model with audit fields
public class Product
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
    
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    
    // Audit fields for security tracking
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public Category Category { get; set; } = null!;
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Security validation result
public class SecurityValidationResult
{
    public bool IsValid { get; init; }
    public List<string> Errors { get; init; } = new();

    public SecurityValidationResult(bool isValid, List<string> errors)
    {
        IsValid = isValid;
        Errors = errors;
    }
}

// Security middleware for additional protection
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Add security headers
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        await _next(context);
    }
}

// Database context with proper indexing configuration
public class ApplicationDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Review> Reviews { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure indexes for better query performance
        modelBuilder.Entity<Product>(entity =>
        {
            // Composite index for common search scenarios
            entity.HasIndex(p => new { p.Name })
                  .HasDatabaseName("IX_Products_Name");
            
            // Index for price range queries
            entity.HasIndex(p => p.Price)
                  .HasDatabaseName("IX_Products_Price");

            // Foreign key index
            entity.HasIndex(p => p.CategoryId)
                  .HasDatabaseName("IX_Products_CategoryId");
        });

        base.OnModelCreating(modelBuilder);
    }
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Product Product { get; set; } = null!;
}