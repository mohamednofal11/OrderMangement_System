using System.Globalization;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Order_Management_System.Security
{
    /// <summary>
    /// Reads and validates the "Jwt" configuration section. The signing key is never stored in
    /// appsettings.json - supply it with user-secrets or the Jwt__Key environment variable.
    /// </summary>
    public sealed class JwtSettings
    {
        public const int MinimumKeyBytes = 32;

        public string Key { get; private init; } = string.Empty;
        public string Issuer { get; private init; } = string.Empty;
        public string Audience { get; private init; } = string.Empty;
        public double DurationInMinutes { get; private init; }

        public static JwtSettings From(IConfiguration configuration)
        {
            var key = configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < MinimumKeyBytes)
                throw new InvalidOperationException(
                    "Jwt:Key is missing or shorter than 32 bytes. Set it with 'dotnet user-secrets set \"Jwt:Key\" \"<random value>\"' or the Jwt__Key environment variable.");

            var issuer = configuration["Jwt:Issuer"];
            var audience = configuration["Jwt:Audience"];
            if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
                throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");

            var duration = 60d;
            if (double.TryParse(configuration["Jwt:DurationInMinutes"], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
                duration = parsed;

            return new JwtSettings
            {
                Key = key,
                Issuer = issuer,
                Audience = audience,
                DurationInMinutes = duration
            };
        }

        public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));
    }
}
