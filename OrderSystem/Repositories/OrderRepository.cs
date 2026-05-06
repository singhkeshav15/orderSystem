using Microsoft.Data.SqlClient;
using OrderSystem.DataAccess;
using OrderSystem.Domain.Entities;
using OrderSystem.Domain.Enums;

namespace OrderSystem.Repositories
{
    /// <summary>
    /// ADO.NET-backed order repository.
    /// Handles all SQL for Orders and OrderItems tables.
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly IDbExecutor _db;

        public OrderRepository(IDbExecutor db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        // ── Create Order header ────────────────────────────────────────────────────

        public int CreateOrder(Order order)
        {
            // OUTPUT INSERTED.OrderId returns the auto-generated PK
            const string sql = @"
                INSERT INTO Orders (CustomerId, OrderType, Status, CreatedAt)
                OUTPUT INSERTED.OrderId
                VALUES (@CustomerId, @OrderType, @Status, @CreatedAt)";

            return _db.ExecuteScalar(sql,
                new SqlParameter("@CustomerId", order.CustomerId),
                new SqlParameter("@OrderType",  order.OrderType),
                new SqlParameter("@Status",     order.Status.ToString()),
                new SqlParameter("@CreatedAt",  order.CreatedAt));
        }

        // ── Add OrderItem ──────────────────────────────────────────────────────────

        public int AddItem(OrderItem item)
        {
            const string sql = @"
                INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                OUTPUT INSERTED.OrderItemId
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)";

            return _db.ExecuteScalar(sql,
                new SqlParameter("@OrderId",   item.OrderId),
                new SqlParameter("@ProductId", item.ProductId),
                new SqlParameter("@Quantity",  item.Quantity),
                new SqlParameter("@UnitPrice", item.UnitPrice));
        }

        // ── Remove OrderItem ───────────────────────────────────────────────────────

        public void RemoveItem(int orderId, int productId)
        {
            const string sql = @"
                DELETE FROM OrderItems
                WHERE  OrderId   = @OrderId
                AND    ProductId = @ProductId";

            _db.Execute(sql,
                new SqlParameter("@OrderId",   orderId),
                new SqlParameter("@ProductId", productId));
        }

        // ── Update Order status ────────────────────────────────────────────────────

        public void UpdateStatus(int orderId, OrderStatus status)
        {
            const string sql = @"
                UPDATE Orders
                SET    Status = @Status
                WHERE  OrderId = @OrderId";

            _db.Execute(sql,
                new SqlParameter("@Status",  status.ToString()),
                new SqlParameter("@OrderId", orderId));
        }

        // ── Fetch Order Summary (JOIN across 3 tables) ─────────────────────────────

        public OrderSummary? GetOrderSummary(int orderId)
        {
            // Step 1: Fetch the order header
            const string orderSql = @"
                SELECT OrderId, CustomerId, OrderType, Status, CreatedAt
                FROM   Orders
                WHERE  OrderId = @OrderId";

            var orders = _db.Query(
                orderSql,
                reader => new OrderSummary
                {
                    OrderId    = reader.GetInt32(0),
                    CustomerId = reader.GetInt32(1),
                    OrderType  = reader.GetString(2),
                    Status     = reader.GetString(3),
                    CreatedAt  = reader.GetDateTime(4)
                },
                new SqlParameter("@OrderId", orderId));

            var summary = orders.FirstOrDefault();
            if (summary == null) return null;

            // Step 2: Fetch all items for this order (JOIN with Products for Name)
            const string itemsSql = @"
                SELECT oi.OrderItemId, oi.OrderId, oi.ProductId,
                       p.Name, oi.Quantity, oi.UnitPrice
                FROM   OrderItems oi
                INNER JOIN Products p ON p.ProductId = oi.ProductId
                WHERE  oi.OrderId = @OrderId";

            summary.Items = _db.Query(
                itemsSql,
                reader => new OrderItem
                {
                    OrderItemId = reader.GetInt32(0),
                    OrderId     = reader.GetInt32(1),
                    ProductId   = reader.GetInt32(2),
                    ProductName = reader.GetString(3),
                    Quantity    = reader.GetInt32(4),
                    UnitPrice   = reader.GetDecimal(5)
                },
                new SqlParameter("@OrderId", orderId)).ToList();

            // Step 3: Calculate total from items (pricing logic lives in domain, 
            //         summary just sums line totals for display)
            summary.Total = summary.Items.Sum(i => i.LineTotal);

            return summary;
        }
    }
}
