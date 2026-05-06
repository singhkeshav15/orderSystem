using OrderSystem.Domain.Enums;

namespace OrderSystem.Domain.Entities
{
    /// <summary>
    /// AGGREGATE ROOT — Order controls all operations on its items.
    /// No external code should add/remove OrderItems directly.
    /// </summary>
    public abstract class Order
    {
        // ── Identity ──────────────────────────────────────────────
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public OrderStatus Status { get; private set; } = OrderStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ── Items (owned collection) ───────────────────────────────
        private readonly List<OrderItem> _items = new();
        public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

        // ── Aggregate behaviour ────────────────────────────────────

        /// <summary>
        /// Adds an item to the order after validating quantity rules.
        /// Inventory check is the caller's responsibility (OrderService).
        /// </summary>
        public void AddItem(Product product, int quantity)
        {
            if (quantity <= 0)
                throw new ArgumentException($"Quantity must be greater than zero. Got: {quantity}", nameof(quantity));

            // If the product already exists, increase qty
            var existing = _items.FirstOrDefault(i => i.ProductId == product.ProductId);
            if (existing != null)
            {
                existing.Quantity += quantity;
                return;
            }

            _items.Add(new OrderItem
            {
                ProductId   = product.ProductId,
                ProductName = product.Name,
                Quantity    = quantity,
                UnitPrice   = product.Price
            });
        }

        /// <summary>
        /// Removes an item from the order by product ID.
        /// Throws if the product is not found in the order.
        /// </summary>
        public void RemoveItem(int productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId)
                ?? throw new InvalidOperationException($"Product #{productId} is not in this order.");

            _items.Remove(item);
        }

        /// <summary>
        /// Confirms the order. Cannot checkout an already confirmed or cancelled order.
        /// </summary>
        public void Checkout()
        {
            if (Status != OrderStatus.Pending)
                throw new InvalidOperationException($"Cannot checkout an order in '{Status}' status.");

            if (_items.Count == 0)
                throw new InvalidOperationException("Cannot checkout an empty order.");

            Status = OrderStatus.Confirmed;
        }

        /// <summary>
        /// Cancels the order.
        /// </summary>
        public void Cancel()
        {
            if (Status == OrderStatus.Confirmed)
                throw new InvalidOperationException("A confirmed order cannot be cancelled directly.");

            Status = OrderStatus.Cancelled;
        }

        // ── Polymorphic pricing ────────────────────────────────────

        /// <summary>
        /// Each order type defines its own pricing strategy.
        /// </summary>
        public abstract decimal CalculateTotal();

        /// <summary>
        /// Human-readable label for the order type (used in summaries).
        /// </summary>
        public abstract string OrderType { get; }

        // ── Summary helper ─────────────────────────────────────────
        public override string ToString()
        {
            var lines = new System.Text.StringBuilder();
            lines.AppendLine($"┌─ {OrderType} #{OrderId} | Customer #{CustomerId} | Status: {Status}");
            lines.AppendLine($"│  Created: {CreatedAt:yyyy-MM-dd HH:mm} UTC");
            lines.AppendLine("│  Items:");
            foreach (var item in _items)
                lines.AppendLine($"│  {item}");
            lines.AppendLine($"└─ TOTAL: ₹{CalculateTotal():F2}");
            return lines.ToString();
        }
    }
}
