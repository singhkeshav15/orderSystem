namespace OrderSystem.Domain.Entities
{
    /// <summary>
    /// Bulk order — a percentage discount is applied when total quantity exceeds the threshold.
    /// Total = sum of line totals × (1 - DiscountRate) if total qty >= BulkThreshold.
    /// </summary>
    public class BulkOrder : Order
    {
        /// <summary>Minimum total quantity to qualify for the bulk discount.</summary>
        public const int BulkThreshold = 10;

        /// <summary>Discount rate applied when the bulk threshold is met (10%).</summary>
        public const decimal DiscountRate = 0.10m;

        public override string OrderType => "Bulk Order";

        public int TotalQuantity => Items.Sum(i => i.Quantity);

        public bool IsDiscountApplicable => TotalQuantity >= BulkThreshold;

        public override decimal CalculateTotal()
        {
            decimal itemTotal = Items.Sum(i => i.LineTotal);

            if (IsDiscountApplicable)
                return itemTotal * (1 - DiscountRate);

            return itemTotal;
        }

        public override string ToString()
        {
            string baseStr = base.ToString();

            if (IsDiscountApplicable)
            {
                decimal rawTotal  = Items.Sum(i => i.LineTotal);
                decimal discount  = rawTotal * DiscountRate;

                return baseStr.Replace(
                    $"└─ TOTAL: ₹{CalculateTotal():F2}",
                    $"│  Bulk Discount ({DiscountRate:P0}): -₹{discount:F2}\n└─ TOTAL: ₹{CalculateTotal():F2}");
            }

            return baseStr;
        }
    }
}
