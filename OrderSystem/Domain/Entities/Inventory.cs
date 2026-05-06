namespace OrderSystem.Domain.Entities
{
    public class Inventory
    {
        public int InventoryId { get; set; }
        public int ProductId { get; set; }
        public int QuantityAvailable { get; set; }

        public bool HasStock(int requested) => QuantityAvailable >= requested;
    }
}
