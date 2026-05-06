namespace OrderSystem.Domain.Entities
{
    /// <summary>
    /// Represents a single line item within an Order.
    /// Owned by the Order aggregate — never created standalone.
    /// </summary>
    public class OrderItem
    {
        public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal LineTotal => Quantity * UnitPrice;

        public override string ToString() =>
            $"  → {ProductName} x{Quantity} @ ₹{UnitPrice:F2} = ₹{LineTotal:F2}";
    }
}
