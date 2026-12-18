using Microsoft.AspNetCore.Mvc;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Dtos;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SupplierController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SupplierController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Supplier>>> GetSuppliers()
        {
            // Include products with suppliers
            return await _context.Suppliers
                                 .Include(s => s.Products)
                                 .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Supplier>> GetSupplier(int id)
        {
            // Include products when fetching a specific supplier
            var supplier = await _context.Suppliers
                                         .Include(s => s.Products)
                                         .FirstOrDefaultAsync(s => s.Id == id);
            if (supplier == null)
            {
                return NotFound();
            }
            return supplier;
        }

        [HttpPost]
        public async Task<ActionResult<Supplier>> PostSupplier(SupplierDto dto)
        {
            var supplier = new Supplier(dto.Name, dto.Address, dto.Phone);
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetSupplier), new { id = supplier.Id }, supplier);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplier(int id, SupplierDto dto)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null)
            {
                return NotFound(new { message = $"Supplier with ID {id} not found." });
            }

            supplier.Name = dto.Name;
            supplier.Address = dto.Address;
            supplier.Phone = dto.Phone;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Deleted by someone else between the load and the save.
                if (!await _context.Suppliers.AnyAsync(s => s.Id == id))
                {
                    return NotFound(new { message = $"Supplier with ID {id} not found." });
                }
                throw;
            }
            return NoContent();
        }

        // New endpoint to post suppliers in bulk
        [HttpPost("bulk")]
        public async Task<ActionResult> PostSuppliersBulk(List<SupplierDto> dtos)
        {
            if (dtos == null || dtos.Count == 0)
            {
                return BadRequest("The supplier list cannot be empty.");
            }

            var suppliers = dtos.Select(d => new Supplier(d.Name, d.Address, d.Phone)).ToList();
            _context.Suppliers.AddRange(suppliers);
            await _context.SaveChangesAsync();

            return Ok($"Successfully added {suppliers.Count} suppliers.");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null)
            {
                return NotFound(new { message = $"Supplier with ID {id} not found." });
            }

            // Deleting a supplier must never silently delete its products.
            var productCount = await _context.Products.CountAsync(p => p.SupplierId == id);
            if (productCount > 0)
            {
                return Conflict(new
                {
                    message = $"Supplier {id} cannot be deleted because it still has {productCount} product(s). Reassign or delete those products first."
                });
            }

            _context.Suppliers.Remove(supplier);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
            {
                // A product was added between the check above and the delete (FK is Restrict).
                // Any other database failure propagates to the global exception handler.
                return Conflict(new { message = $"Supplier {id} cannot be deleted because products reference it." });
            }
            return NoContent();
        }
    }
}
