using Microsoft.AspNetCore.Mvc;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Data;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data.Dtos;

namespace InventoryManagementSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/products - Retrieve all products with category and supplier names
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .Select(p => new Product
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    CategoryId = p.CategoryId,
                    SupplierId = p.SupplierId,
                    CategoryName = p.Category.Name,
                    SupplierName = p.Supplier.Name
                })
                .ToListAsync();

            return Ok(products);
        }

        // GET: api/products/{id} - Retrieve a single product by ID
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .Select(p => new Product
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    CategoryId = p.CategoryId,
                    SupplierId = p.SupplierId,
                    CategoryName = p.Category.Name,
                    SupplierName = p.Supplier.Name
                })
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
            {
                return NotFound(new { message = $"Product with ID {id} not found." });
            }

            return Ok(product);
        }

        // POST: api/products - Create a new product
        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct(ProductDto productDto)
        {
            var category = await _context.Categories.FindAsync(productDto.CategoryId);
            var supplier = await _context.Suppliers.FindAsync(productDto.SupplierId);

            if (category == null)
            {
                return BadRequest(new { message = $"Invalid Category ID: {productDto.CategoryId}. Category does not exist." });
            }

            if (supplier == null)
            {
                return BadRequest(new { message = $"Invalid Supplier ID: {productDto.SupplierId}. Supplier does not exist." });
            }

            var product = new Product
            {
                Name = productDto.Name,
                Description = productDto.Description ?? string.Empty,
                Price = productDto.Price,
                Quantity = productDto.Quantity,
                CategoryId = productDto.CategoryId,
                SupplierId = productDto.SupplierId
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.ProductId }, product);
        }

        // POST: api/products/bulk - Create products in bulk
        [HttpPost("bulk")]
        public async Task<ActionResult<IEnumerable<Product>>> PostProductsInBulk(IEnumerable<ProductDto> productDtos)
        {
            var items = productDtos.ToList();

            // Load every referenced category/supplier ID with ONE query each (instead of 2 FindAsync per item).
            var categoryIds = items.Select(d => d.CategoryId).Distinct().ToList();
            var supplierIds = items.Select(d => d.SupplierId).Distinct().ToList();

            var validCategoryIds = (await _context.Categories
                .Where(c => categoryIds.Contains(c.CategoryId))
                .Select(c => c.CategoryId)
                .ToListAsync()).ToHashSet();

            var validSupplierIds = (await _context.Suppliers
                .Where(s => supplierIds.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync()).ToHashSet();

            // Validate everything and collect ALL errors so the caller can fix them in one pass.
            var errors = new List<string>();
            for (var i = 0; i < items.Count; i++)
            {
                var dto = items[i];
                var label = $"Item {i} ('{dto.Name}')";

                // Description is optional; a missing description must not crash the request.
                if (dto.Description != null && dto.Description.Length > 10000)
                {
                    errors.Add($"{label}: Description cannot exceed 10,000 characters.");
                }

                if (!validCategoryIds.Contains(dto.CategoryId))
                {
                    errors.Add($"{label}: Invalid Category ID: {dto.CategoryId}. Category does not exist.");
                }

                if (!validSupplierIds.Contains(dto.SupplierId))
                {
                    errors.Add($"{label}: Invalid Supplier ID: {dto.SupplierId}. Supplier does not exist.");
                }
            }

            if (errors.Count > 0)
            {
                return BadRequest(new
                {
                    message = $"{errors.Count} validation error(s) found. No products were created.",
                    errors
                });
            }

            var products = items.Select(dto => new Product
            {
                Name = dto.Name,
                Description = dto.Description ?? string.Empty,
                Price = dto.Price,
                Quantity = dto.Quantity,
                CategoryId = dto.CategoryId,
                SupplierId = dto.SupplierId
            }).ToList();

            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProducts), products);
        }

        // PUT: api/products/{id} - Update a single product
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, ProductDto productDto)
        {
            if (id != productDto.ProductId)
            {
                return BadRequest(new { message = "Product ID mismatch." });
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = $"Product with ID {id} not found." });
            }

            var category = await _context.Categories.FindAsync(productDto.CategoryId);
            var supplier = await _context.Suppliers.FindAsync(productDto.SupplierId);

            if (category == null)
            {
                return BadRequest(new { message = $"Invalid Category ID: {productDto.CategoryId}. Category does not exist." });
            }

            if (supplier == null)
            {
                return BadRequest(new { message = $"Invalid Supplier ID: {productDto.SupplierId}. Supplier does not exist." });
            }

            product.Name = productDto.Name;
            product.Description = productDto.Description ?? string.Empty;
            product.Price = productDto.Price;
            product.Quantity = productDto.Quantity;
            product.CategoryId = productDto.CategoryId;
            product.SupplierId = productDto.SupplierId;

            _context.Entry(product).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/products/{id} - Delete a product
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = $"Product with ID {id} not found." });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
