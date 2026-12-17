namespace Order_Management_System.Notifications
{
    /// <summary>Bound from the "Email" configuration section. An empty Host means "log only".</summary>
    public class EmailOptions
    {
        public const string SectionName = "Email";

        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string From { get; set; } = "no-reply@ordermanagement.local";
    }
}
