namespace OrderSystem.Domain.Entities
{
    /// <summary>
    /// Standard order — no surcharge, no discount.
    /// Total = sum of (UnitPrice × Quantity) for all items.
    /// </summary>
    public class RegularOrder : Order
    {
        public override string OrderType => "Regular Order";

        public override decimal CalculateTotal()
        {
            return Items.Sum(i => i.LineTotal);
        }
    }
}
