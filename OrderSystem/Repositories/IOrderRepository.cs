using OrderSystem.Domain.Entities;

namespace OrderSystem.Repositories
{
    public interface IOrderRepository
    {
        /// <summary>Persists a new Order header and returns the generated OrderId.</summary>
        int CreateOrder(Order order);

        /// <summary>Persists a new OrderItem and returns the generated OrderItemId.</summary>
        int AddItem(OrderItem item);

        /// <summary>Deletes an OrderItem by orderId + productId.</summary>
        void RemoveItem(int orderId, int productId);

        /// <summary>Updates the Order status column in the database.</summary>
        void UpdateStatus(int orderId, Domain.Enums.OrderStatus status);

        /// <summary>Fetches an Order with all its items (JOIN query).</summary>
        OrderSummary? GetOrderSummary(int orderId);
    }

    // ── Lightweight read model returned by GetOrderSummary ────────────────────────
    public class OrderSummary
    {
        public int    OrderId    { get; set; }
        public int    CustomerId { get; set; }
        public string OrderType  { get; set; } = string.Empty;
        public string Status     { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<OrderItem> Items { get; set; } = new();
        public decimal Total   { get; set; }
    }
}
