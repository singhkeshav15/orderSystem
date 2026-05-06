namespace OrderSystem.Domain.Entities
{
    public class Product
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }

        public override string ToString() =>
            $"[Product #{ProductId}] {Name} @ ₹{Price:F2}";
    }
}
