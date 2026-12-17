using Order_Management_System.Notifications;

namespace Order_Management_System.Tests.Support
{
    /// <summary>Test double for IEmailService: records every mail instead of sending it.</summary>
    public class FakeEmailService : IEmailService
    {
        private readonly object _lock = new();
        private readonly List<(string To, string Subject, string Body)> _sent = new();

        public bool ThrowOnSend { get; set; }

        public IReadOnlyList<(string To, string Subject, string Body)> Sent
        {
            get
            {
                lock (_lock)
                    return _sent.ToList();
            }
        }

        public int CountTo(string email) =>
            Sent.Count(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase));

        public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (ThrowOnSend)
                throw new InvalidOperationException("SMTP is down");

            lock (_lock)
                _sent.Add((to, subject, body));
            return Task.CompletedTask;
        }
    }
}
