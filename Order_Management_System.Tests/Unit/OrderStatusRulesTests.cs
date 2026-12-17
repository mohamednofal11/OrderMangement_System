using Order_Management_System.Domain;
using Order_Management_System.Entity;

namespace Order_Management_System.Tests.Unit
{
    public class OrderStatusRulesTests
    {
        [Theory]
        [InlineData(Status.pending, Status.Delivered)]
        [InlineData(Status.pending, Status.Cancelled)]
        public void Pending_orders_can_be_delivered_or_cancelled(Status from, Status to)
        {
            Assert.True(OrderStatusRules.CanTransition(from, to));
        }

        [Theory]
        [InlineData(Status.pending, Status.pending)]
        [InlineData(Status.Delivered, Status.pending)]
        [InlineData(Status.Delivered, Status.Cancelled)]
        [InlineData(Status.Delivered, Status.Delivered)]
        [InlineData(Status.Cancelled, Status.pending)]
        [InlineData(Status.Cancelled, Status.Delivered)]
        [InlineData(Status.Cancelled, Status.Cancelled)]
        public void Everything_else_is_not_allowed(Status from, Status to)
        {
            Assert.False(OrderStatusRules.CanTransition(from, to));
        }
    }
}
