using ADO_NET_Data_Service.Models;

namespace ADO_NET_Data_Service.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllConnectedAsync();
    Task<IReadOnlyList<Product>> GetAllDisconnectedAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<int> CreateAsync(Product product);
    Task<bool> UpdateAsync(Product product);
    Task<bool> DeleteAsync(int id);
    Task<int> CreateOrderAsync(CreateOrderRequest request);
}
