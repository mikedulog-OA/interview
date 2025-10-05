// PR: Add server-side validation for product creation
// Problem: Missing input validation allows invalid data

using Microsoft.AspNetCore.Mvc;

namespace InterviewPR.Security;

[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private readonly IProductRepository _repository;

    public ProductController(IProductRepository repository)
    {
        _repository = repository;
    }

    // PROBLEM: No validation on input
    [HttpPost("vulnerable")]
    public async Task<IActionResult> CreateProduct_Vulnerable([FromBody] CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Price = dto.Price,
            Stock = dto.Stock
        };

        await _repository.AddAsync(product);
        return Ok(product);
    }

    // FIXED: With proper validation
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductDto dto)
    {
        // Validate Name
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest(new { Error = "Name is required" });
        }
        if (dto.Name.Length < 3 || dto.Name.Length > 100)
        {
            return BadRequest(new { Error = "Name must be between 3 and 100 characters" });
        }

        // Validate Price
        if (dto.Price <= 0)
        {
            return BadRequest(new { Error = "Price must be greater than 0" });
        }

        // Validate Stock
        if (dto.Stock < 0)
        {
            return BadRequest(new { Error = "Stock cannot be negative" });
        }

        var product = new Product
        {
            Name = dto.Name,
            Price = dto.Price,
            Stock = dto.Stock
        };

        await _repository.AddAsync(product);
        return Ok(product);
    }
}

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public interface IProductRepository
{
    Task AddAsync(Product product);
}
