using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CustomerController(AppDbContext context)
        {
            _context = context;
        }

       
        [HttpGet("search")]
        public async Task<IActionResult> SearchCustomers([FromQuery] string? name)
        {
            
            var query = _context.Customers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(c => c.CustomerName.Contains(name));

            var customers = await query
                .Take(20)
                .Select(c => new CustomerDto
                {
                    Id = c.Id,
                    CustomerName = c.CustomerName,
                    CustomerEmail = c.CustomerEmail
                })
                .ToListAsync();

            return Ok(customers);
        }

        
        [HttpPost]
        public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerDto dto)
        {
            var customer = new Customer
            {
                CustomerName = dto.CustomerName,
                CustomerEmail = dto.CustomerEmail,
                CustomerPhone = dto.CustomerPhone,
                CustomerIsCompany = dto.CustomerIsCompany
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return Ok(new CustomerDto
            {
                Id = customer.Id,
                CustomerName = customer.CustomerName,
                CustomerEmail = customer.CustomerEmail
            });
        }
    }
}