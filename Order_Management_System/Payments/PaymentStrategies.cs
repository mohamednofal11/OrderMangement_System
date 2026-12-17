using Order_Management_System.Entity;

namespace Order_Management_System.Payments
{
    // The project has no real payment gateway. These strategies simulate the
    // payment step and return an explicit result; they never log card details.

    public class CashOnDeliveryPayment : IPaymentStrategy
    {
        public PaymentMethodType Method => PaymentMethodType.CashOnDelivery;

        public PaymentResult Pay(decimal amount)
            => new(true, "Cash will be collected on delivery.");
    }

    public class CreditCardPayment : IPaymentStrategy
    {
        public PaymentMethodType Method => PaymentMethodType.CreditCard;

        public PaymentResult Pay(decimal amount)
            => amount > 0m
                ? new PaymentResult(true, "Credit card payment accepted (simulated).")
                : new PaymentResult(false, "Invalid amount.");
    }

    public class WalletPayment : IPaymentStrategy
    {
        public PaymentMethodType Method => PaymentMethodType.Wallet;

        public PaymentResult Pay(decimal amount)
            => amount > 0m
                ? new PaymentResult(true, "Wallet payment accepted (simulated).")
                : new PaymentResult(false, "Invalid amount.");
    }
}
