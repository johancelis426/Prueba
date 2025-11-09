using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services
{
    public class SaleService : ISaleService
    {
        private readonly AppDbContext _context;

        public SaleService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Sale>> GetAllSalesAsync()
        {
            return await _context.Sales
                .Include(s => s.Items)
                .ToListAsync();
        }

        public async Task<Sale?> GetSaleByIdAsync(string id)
        {
            return await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<IEnumerable<Sale>> GetSalesByUserIdAsync(string userId)
        {
            return await _context.Sales
                .Include(s => s.Items)
                .Where(s => s.UserId == userId)
                .ToListAsync();
        }

        public async Task<Sale> CreateSaleAsync(Sale sale)
        {
            sale.Id = Guid.NewGuid().ToString();
            sale.CreatedAt = DateTime.UtcNow;

            // Calculate total based on items
            sale.Total = sale.Items.Sum(item => item.Quantity * item.UnitPrice);

            // Assign IDs to items
            foreach (var item in sale.Items)
            {
                item.Id = Guid.NewGuid().ToString();
                item.SaleId = sale.Id;
            }

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();
            return sale;
        }

        public async Task<Sale?> UpdateSaleAsync(string id, Sale sale)
        {
            var existingSale = await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (existingSale == null)
                return null;

            existingSale.UserId = sale.UserId;
            existingSale.Total = sale.Items.Sum(item => item.Quantity * item.UnitPrice);

            // Update items
            _context.SaleItems.RemoveRange(existingSale.Items);
            existingSale.Items.Clear();

            foreach (var item in sale.Items)
            {
                item.Id = Guid.NewGuid().ToString();
                item.SaleId = id;
                existingSale.Items.Add(item);
            }

            await _context.SaveChangesAsync();
            return existingSale;
        }

        public async Task<bool> DeleteSaleAsync(string id)
        {
            var sale = await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
                return false;

            _context.SaleItems.RemoveRange(sale.Items);
            _context.Sales.Remove(sale);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}

