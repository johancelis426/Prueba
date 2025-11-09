using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SalesController : ControllerBase
    {
        private readonly ISaleService _saleService;

        public SalesController(ISaleService saleService)
        {
            _saleService = saleService;
        }

        /// <summary>
        /// Gets all sales
        /// </summary>
        /// <returns>List of sales</returns>
        /// <response code="200">Returns the list of sales</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Sale>>> GetSales()
        {
            var sales = await _saleService.GetAllSalesAsync();
            return Ok(sales);
        }

        /// <summary>
        /// Gets a sale by its ID
        /// </summary>
        /// <param name="id">Sale ID</param>
        /// <returns>Sale information</returns>
        /// <response code="200">Returns the sale</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        /// <response code="404">Sale not found</response>
        [HttpGet("{id}")]
        public async Task<ActionResult<Sale>> GetSale(string id)
        {
            var sale = await _saleService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }
            return Ok(sale);
        }

        /// <summary>
        /// Gets all sales for a specific user
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <returns>List of sales for the user</returns>
        /// <response code="200">Returns the list of sales for the user</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        [HttpGet("User/{userId}")]
        public async Task<ActionResult<IEnumerable<Sale>>> GetSalesByUser(string userId)
        {
            var sales = await _saleService.GetSalesByUserIdAsync(userId);
            return Ok(sales);
        }

        /// <summary>
        /// Creates a new sale
        /// </summary>
        /// <param name="sale">Sale data</param>
        /// <returns>Created sale</returns>
        /// <response code="201">Sale created successfully</response>
        /// <response code="400">Bad request - Invalid input data</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        [HttpPost]
        public async Task<ActionResult<Sale>> CreateSale(Sale sale)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var createdSale = await _saleService.CreateSaleAsync(sale);
            return CreatedAtAction(nameof(GetSale), new { id = createdSale.Id }, createdSale);
        }

        /// <summary>
        /// Updates an existing sale
        /// </summary>
        /// <param name="id">Sale ID</param>
        /// <param name="sale">Updated sale data</param>
        /// <returns>Updated sale</returns>
        /// <response code="200">Sale updated successfully</response>
        /// <response code="400">Bad request - Invalid input data or ID mismatch</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        /// <response code="404">Sale not found</response>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSale(string id, Sale sale)
        {
            if (id != sale.Id)
            {
                return BadRequest(new { message = "Route ID does not match sale ID" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var updatedSale = await _saleService.UpdateSaleAsync(id, sale);
            if (updatedSale == null)
            {
                return NotFound();
            }

            return Ok(updatedSale);
        }

        /// <summary>
        /// Deletes a sale
        /// </summary>
        /// <param name="id">Sale ID</param>
        /// <returns>No content</returns>
        /// <response code="204">Sale deleted successfully</response>
        /// <response code="401">Unauthorized - Invalid or missing token</response>
        /// <response code="404">Sale not found</response>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSale(string id)
        {
            var result = await _saleService.DeleteSaleAsync(id);
            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}

