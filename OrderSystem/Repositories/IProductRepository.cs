using OrderSystem.Domain.Entities;

namespace OrderSystem.Repositories
{
    public interface IProductRepository
    {
        Product? GetById(int productId);
        Inventory? GetInventory(int productId);
        void UpdateInventory(int productId, int newQuantity);
    }
}
