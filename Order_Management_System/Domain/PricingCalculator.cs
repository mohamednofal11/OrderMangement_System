
namespace Order_Management_System.Domain
{
    /// <summary>
    /// Pure pricing rules (no I/O) so they can be unit tested.
    /// Subtotal over 200 gets 10 %, over 100 gets 5 %, otherwise no discount.
    /// All amounts are decimals rounded to 2 places, away from zero.
    /// </summary>
    public static class PricingCalculator
    {
        public const decimal HighThreshold = 200m;
        public const decimal LowThreshold = 100m;

        public static decimal GetDiscountRate(decimal subtotal)
        {
            if (subtotal > HighThreshold) return 0.10m;
            if (subtotal > LowThreshold) return 0.05m;
            return 0m;
        }

        public static decimal CalculateDiscount(decimal subtotal)
        {
            return decimal.Round(subtotal * GetDiscountRate(subtotal), 2, MidpointRounding.AwayFromZero);
        }

        public static decimal CalculateTotal(decimal subtotal)
        {
            return subtotal - CalculateDiscount(subtotal);
        }

        /// <summary>
        /// Splits <paramref name="totalDiscount"/> over the order lines in proportion to their
        /// value, working in whole cents (largest-remainder method). The result always sums
        /// to exactly <paramref name="totalDiscount"/> and no line gets more than its own value.
        /// </summary>
        public static IReadOnlyList<decimal> AllocateDiscount(IReadOnlyList<decimal> lineSubtotals, decimal totalDiscount)
        {
            var result = new decimal[lineSubtotals.Count];
            if (lineSubtotals.Count == 0 || totalDiscount <= 0m)
                return result;

            var totalCents = decimal.Round(totalDiscount * 100m, 0, MidpointRounding.AwayFromZero);
            var weights = new decimal[lineSubtotals.Count];
            decimal weightSum = 0m;
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = decimal.Round(lineSubtotals[i] * 100m, 0, MidpointRounding.AwayFromZero);
                weightSum += weights[i];
            }

            if (weightSum <= 0m)
                return result;

            var floors = new decimal[weights.Length];
            var remainders = new decimal[weights.Length];
            decimal allocated = 0m;
            for (var i = 0; i < weights.Length; i++)
            {
                var exact = totalCents * weights[i] / weightSum;
                floors[i] = decimal.Floor(exact);
                remainders[i] = exact - floors[i];
                allocated += floors[i];
            }

            var leftover = (int)(totalCents - allocated);
            var order = Enumerable.Range(0, weights.Length)
                .OrderByDescending(i => remainders[i])
                .ThenBy(i => i)
                .ToList();

            for (var k = 0; k < leftover; k++)
                floors[order[k % order.Count]] += 1m;

            for (var i = 0; i < floors.Length; i++)
                result[i] = floors[i] / 100m;

            return result;
        }
    }
}
