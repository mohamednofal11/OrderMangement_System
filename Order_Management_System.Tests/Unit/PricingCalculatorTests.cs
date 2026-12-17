using Order_Management_System.Domain;

namespace Order_Management_System.Tests.Unit
{
    public class PricingCalculatorTests
    {
        public static TheoryData<decimal, decimal, decimal> Cases => new()
        {
            // subtotal, expected discount, expected final total
            { 0m, 0m, 0m },
            { 99.99m, 0m, 99.99m },
            { 100.00m, 0m, 100.00m },       // exactly 100 is NOT over 100
            { 100.01m, 5.00m, 95.01m },     // 5.0005 rounds to 5.00
            { 200.00m, 10.00m, 190.00m },   // exactly 200 is still the 5 % tier
            { 200.01m, 20.00m, 180.01m },   // 20.001 rounds to 20.00
            { 250.00m, 25.00m, 225.00m },
            { 333.33m, 33.33m, 300.00m },   // 33.333 rounds to 33.33
            { 100.10m, 5.01m, 95.09m },     // 5.005 rounds AWAY from zero to 5.01
        };

        [Theory]
        [MemberData(nameof(Cases))]
        public void Discount_and_total_follow_the_tiers(decimal subtotal, decimal expectedDiscount, decimal expectedTotal)
        {
            Assert.Equal(expectedDiscount, PricingCalculator.CalculateDiscount(subtotal));
            Assert.Equal(expectedTotal, PricingCalculator.CalculateTotal(subtotal));
        }

        [Theory]
        [InlineData(50, 0)]
        [InlineData(100, 0)]
        [InlineData(101, 0.05)]
        [InlineData(200, 0.05)]
        [InlineData(201, 0.10)]
        public void Rate_boundaries(double subtotal, double expectedRate)
        {
            Assert.Equal((decimal)expectedRate, PricingCalculator.GetDiscountRate((decimal)subtotal));
        }

        public static TheoryData<decimal[]> Allocations => new()
        {
            new[] { 250m },
            new[] { 100m, 150m },
            new[] { 10.01m, 20.02m, 170.03m },
            new[] { 0.01m, 0.01m, 300m },
            new[] { 33.33m, 33.33m, 33.35m, 100.01m },
            new[] { 1m, 1m, 1m, 1m, 1m, 1m, 1m, 300m },
        };

        [Theory]
        [MemberData(nameof(Allocations))]
        public void Line_discounts_add_up_exactly_to_the_order_discount(decimal[] lines)
        {
            var subtotal = lines.Sum();
            var discount = PricingCalculator.CalculateDiscount(subtotal);

            var allocated = PricingCalculator.AllocateDiscount(lines, discount);

            Assert.Equal(lines.Length, allocated.Count);
            Assert.Equal(discount, allocated.Sum());
            for (var i = 0; i < lines.Length; i++)
            {
                Assert.True(allocated[i] >= 0m);
                Assert.True(allocated[i] <= lines[i], $"line {i} got more discount than its value");
            }

            // line totals reconcile with the order total
            var lineTotals = lines.Select((l, i) => l - allocated[i]).Sum();
            Assert.Equal(PricingCalculator.CalculateTotal(subtotal), lineTotals);
        }

        [Fact]
        public void No_discount_means_nothing_is_allocated()
        {
            var allocated = PricingCalculator.AllocateDiscount(new[] { 40m, 50m }, 0m);
            Assert.All(allocated, a => Assert.Equal(0m, a));
        }

        [Fact]
        public void Empty_order_allocates_nothing()
        {
            Assert.Empty(PricingCalculator.AllocateDiscount(Array.Empty<decimal>(), 10m));
        }
    }
}
