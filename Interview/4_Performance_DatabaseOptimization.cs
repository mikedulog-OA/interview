// PR: Optimize database queries in product search
// Performance: Fix N+1 queries, add indexing, implement caching

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InterviewPR.Performance;

// BEFORE: Inefficient queries with N+1 problem

public class ProductSearchService_Before
{
    private readonly ApplicationDbContext _context;

    public ProductSearchService_Before(ApplicationDbContext context)
    {
        _context = context;
    }

    // Problem: N+1 query - loads categories and reviews separately for each product
    public async Task<List<ProductDto>> SearchProducts_Slow(string searchTerm, int page, int pageSize)
    {
        var products = await _context.Products
            .Where(p => p.Name.Contains(searchTerm) && p.IsActive)  // No index on Name + IsActive
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var result = new List<ProductDto>();
        
        foreach (var product in products)  // N+1 problem starts here
        {
            // Each iteration triggers separate queries
            var category = await _context.Categories.FindAsync(product.CategoryId);  // Query 1, 2, 3...
            var reviews = await _context.Reviews
                .Where(r => r.ProductId == product.Id)
                .ToListAsync();  // Query N+1, N+2, N+3...

            result.Add(new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                CategoryName = category?.Name ?? "Unknown",
                AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0,
                ReviewCount = reviews.Count
            });
        }

        return result;
    }
}

// AFTER: Optimized queries with proper includes, indexing, and caching

public class ProductSearchService_After
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ProductSearchService_After> _logger;

    public ProductSearchService_After(
        ApplicationDbContext context, 
        IMemoryCache cache, 
        ILogger<ProductSearchService_After> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ProductSearchResult> SearchProducts_Optimized(string searchTerm, int page, int pageSize)
    {
        var cacheKey = $"product_search_{searchTerm}_{page}_{pageSize}";
        
        // Check cache first
        if (_cache.TryGetValue(cacheKey, out ProductSearchResult? cachedResult))
        {
            _logger.LogInformation("Cache hit for product search: {SearchTerm}", searchTerm);
            return cachedResult!;
        }

        using var activity = System.Diagnostics.Activity.StartActivity("ProductSearch");
        activity?.SetTag("searchTerm", searchTerm);
        activity?.SetTag("page", page);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Single optimized query with proper includes
        var query = _context.Products
            .Include(p => p.Category)  // Eager loading to prevent N+1
            .Include(p => p.Reviews)   // Load reviews in the same query
            .Where(p => p.IsActive);

        // Use full-text search if available, otherwise use indexed LIKE
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // This would use full-text index in production
            query = query.Where(p => EF.Functions.Contains(p.SearchVector, searchTerm) || 
                                   p.Name.Contains(searchTerm));
        }

        // Get total count for pagination (separate optimized query)
        var totalCount = await query.CountAsync();

        // Get products with all related data in one query
        var products = await query
            .OrderBy(p => p.Name)  // Use indexed column for ordering
            .Skip(page * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto  // Project to DTO to reduce memory usage
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.Category.Name,
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => r.Rating) : 0,
                ReviewCount = p.Reviews.Count(),
                ImageUrl = p.ImageUrl,
                IsInStock = p.StockQuantity > 0
            })
            .ToListAsync();

        stopwatch.Stop();

        var result = new ProductSearchResult
        {
            Products = products,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
            QueryTimeMs = stopwatch.ElapsedMilliseconds
        };

        // Cache for 5 minutes
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));

        _logger.LogInformation("Product search completed in {ElapsedMs}ms for term '{SearchTerm}', found {Count} products",
            stopwatch.ElapsedMilliseconds, searchTerm, totalCount);

        return result;
    }

    // Optimized method for getting popular products with better caching strategy
    public async Task<List<ProductDto>> GetPopularProducts_Optimized(int count = 10)
    {
        const string cacheKey = "popular_products";
        
        if (_cache.TryGetValue(cacheKey, out List<ProductDto>? cached))
            return cached!;

        // Use compiled query for better performance
        var products = await _context.Products
            .FromSqlRaw(@"
                SELECT p.*, c.Name as CategoryName,
                       COALESCE(AVG(r.Rating), 0) as AvgRating,
                       COUNT(r.Id) as ReviewCount
                FROM Products p
                INNER JOIN Categories c ON p.CategoryId = c.Id
                LEFT JOIN Reviews r ON p.Id = r.ProductId
                WHERE p.IsActive = 1
                GROUP BY p.Id, p.Name, p.Price, p.CategoryId, c.Name, p.ImageUrl, p.StockQuantity
                ORDER BY AVG(r.Rating) DESC, COUNT(r.Id) DESC
                LIMIT {0}", count)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.Category.Name,
                ImageUrl = p.ImageUrl,
                IsInStock = p.StockQuantity > 0
            })
            .ToListAsync();

        // Cache for 1 hour - popular products don't change frequently
        _cache.Set(cacheKey, products, TimeSpan.FromHours(1));

        return products;
    }

    // Method to invalidate cache when products are updated
    public void InvalidateProductCache(int? productId = null)
    {
        if (productId.HasValue)
        {
            _cache.Remove($"product_{productId}");
        }
        
        // Remove all search cache entries (in production, use more sophisticated cache tagging)
        _cache.Remove("popular_products");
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
            entity.HasIndex(p => new { p.IsActive, p.Name })
                  .HasDatabaseName("IX_Products_IsActive_Name");
            
            // Index for price range queries
            entity.HasIndex(p => p.Price)
                  .HasDatabaseName("IX_Products_Price");
                  
            // Full-text index for search (SQL Server specific)
            entity.HasIndex(p => p.SearchVector)
                  .HasDatabaseName("IX_Products_FullText");

            // Foreign key index
            entity.HasIndex(p => p.CategoryId)
                  .HasDatabaseName("IX_Products_CategoryId");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            // Index for product reviews lookup
            entity.HasIndex(r => new { r.ProductId, r.Rating })
                  .HasDatabaseName("IX_Reviews_ProductId_Rating");
        });

        base.OnModelCreating(modelBuilder);
    }
}

// Models
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
    public int CategoryId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public string SearchVector { get; set; } = string.Empty;  // For full-text search

    // Navigation properties
    public Category Category { get; set; } = null!;
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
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

// DTOs
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsInStock { get; set; }
}

public class ProductSearchResult
{
    public List<ProductDto> Products { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public long QueryTimeMs { get; set; }
}

// Performance monitoring middleware
public class QueryPerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<QueryPerformanceMiddleware> _logger;

    public QueryPerformanceMiddleware(RequestDelegate next, ILogger<QueryPerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartActivity("HttpRequest");
        stopwatch?.SetTag("path", context.Request.Path);

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch?.Stop();
            if (stopwatch?.Duration.TotalMilliseconds > 1000) // Log slow requests
            {
                _logger.LogWarning("Slow request detected: {Path} took {Duration}ms", 
                    context.Request.Path, stopwatch.Duration.TotalMilliseconds);
            }
        }
    }
}