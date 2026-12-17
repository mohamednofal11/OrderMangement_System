using Order_Management_System.Entity;

namespace Order_Management_System.Payments
{
    public record PaymentResult(bool Success, string? Message = null);

    /// <summary>One implementation per supported payment method (strategy pattern).</summary>
    public interface IPaymentStrategy
    {
        PaymentMethodType Method { get; }

        PaymentResult Pay(decimal amount);
    }
}
