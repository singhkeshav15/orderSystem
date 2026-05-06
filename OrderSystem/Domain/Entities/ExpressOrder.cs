namespace OrderSystem.Domain.Entities
{
    /// <summary>
    /// Express order — a flat surcharge is added for priority processing.
    /// Total = sum of line totals + ExpressSurcharge.
    /// </summary>
    public class ExpressOrder : Order
    {
        /// <summary>Flat surcharge applied on top of the item total.</summary>
        public const decimal ExpressSurcharge = 50.00m;

        public override string OrderType => "Express Order";

        public override decimal CalculateTotal()
        {
            decimal itemTotal = Items.Sum(i => i.LineTotal);
            return itemTotal + ExpressSurcharge;
        }

        public override string ToString()
        {
            string baseStr = base.ToString();
            // Insert surcharge line before the TOTAL line
            return baseStr.Replace(
                $"└─ TOTAL: ₹{CalculateTotal():F2}",
                $"│  Express Surcharge: +₹{ExpressSurcharge:F2}\n└─ TOTAL: ₹{CalculateTotal():F2}");
        }
    }
}
