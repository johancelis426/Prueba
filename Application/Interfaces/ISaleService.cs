using Domain.Entities;

namespace Application.Interfaces
{
    public interface ISaleService
    {
        Task<IEnumerable<Sale>> GetAllSalesAsync();
        Task<Sale?> GetSaleByIdAsync(string id);
        Task<IEnumerable<Sale>> GetSalesByUserIdAsync(string userId);
        Task<Sale> CreateSaleAsync(Sale sale);
        Task<Sale?> UpdateSaleAsync(string id, Sale sale);
        Task<bool> DeleteSaleAsync(string id);
    }
}

