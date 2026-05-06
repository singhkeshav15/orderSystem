using Microsoft.Data.SqlClient;
using OrderSystem.DataAccess;
using OrderSystem.Domain.Entities;

namespace OrderSystem.Repositories
{
    /// <summary>
    /// ADO.NET-backed product repository.
    /// Uses IDbExecutor — no raw SqlConnection here.
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly IDbExecutor _db;

        public ProductRepository(IDbExecutor db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        // ── Get product by ID ──────────────────────────────────────────────────────

        public Product? GetById(int productId)
        {
            const string sql = @"
                SELECT ProductId, Name, Price
                FROM   Products
                WHERE  ProductId = @ProductId";

            var result = _db.Query(
                sql,
                reader => new Product
                {
                    ProductId = reader.GetInt32(0),
                    Name      = reader.GetString(1),
                    Price     = reader.GetDecimal(2)
                },
                new SqlParameter("@ProductId", productId));

            return result.FirstOrDefault();
        }

        // ── Get inventory for a product ────────────────────────────────────────────

        public Inventory? GetInventory(int productId)
        {
            const string sql = @"
                SELECT InventoryId, ProductId, QuantityAvailable
                FROM   Inventory
                WHERE  ProductId = @ProductId";

            var result = _db.Query(
                sql,
                reader => new Inventory
                {
                    InventoryId       = reader.GetInt32(0),
                    ProductId         = reader.GetInt32(1),
                    QuantityAvailable = reader.GetInt32(2)
                },
                new SqlParameter("@ProductId", productId));

            return result.FirstOrDefault();
        }

        // ── Update inventory ───────────────────────────────────────────────────────

        public void UpdateInventory(int productId, int newQuantity)
        {
            const string sql = @"
                UPDATE Inventory
                SET    QuantityAvailable = @Qty
                WHERE  ProductId = @ProductId";

            _db.Execute(sql,
                new SqlParameter("@Qty",       newQuantity),
                new SqlParameter("@ProductId", productId));
        }
    }
}
