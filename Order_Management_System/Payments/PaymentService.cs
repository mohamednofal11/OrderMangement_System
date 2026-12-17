using Order_Management_System.Entity;
using Order_Management_System.Exceptions;

namespace Order_Management_System.Payments
{
    public interface IPaymentService
    {
        /// <summary>Validates the method and charges the amount; throws when it is unsupported or fails.</summary>
        void Process(PaymentMethodType method, decimal amount);
    }

    public class PaymentService : IPaymentService
    {
        private readonly Dictionary<PaymentMethodType, IPaymentStrategy> _strategies;

        public PaymentService(IEnumerable<IPaymentStrategy> strategies)
        {
            _strategies = strategies.ToDictionary(s => s.Method);
        }

        public void Process(PaymentMethodType method, decimal amount)
        {
            if (!_strategies.TryGetValue(method, out var strategy))
                throw new BadRequestException($"Unsupported payment method '{method}'.");

            var result = strategy.Pay(amount);
            if (!result.Success)
                throw new BadRequestException($"Payment failed: {result.Message}");
        }
    }
}
