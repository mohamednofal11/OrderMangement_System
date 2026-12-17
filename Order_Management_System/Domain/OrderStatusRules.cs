using Order_Management_System.Entity;

namespace Order_Management_System.Domain
{
    /// <summary>
    /// Order lifecycle: pending -> Delivered or pending -> Cancelled.
    /// Delivered and Cancelled are final.
    /// </summary>
    public static class OrderStatusRules
    {
        public static bool CanTransition(Status current, Status next)
        {
            return current == Status.pending
                   && (next == Status.Delivered || next == Status.Cancelled);
        }
    }
}
