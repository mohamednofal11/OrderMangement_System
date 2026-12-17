using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Order_Management_System.Tests.Support
{
    /// <summary>Builds hand-made JWTs to prove the API rejects bad ones.</summary>
    public static class TestTokens
    {
        public static string Create(
            string key, string issuer, string audience, DateTime expiresUtc, params string[] roles)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new(ClaimTypes.Email, "forged@test.local")
            };
            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: expiresUtc.AddHours(-2),
                expires: expiresUtc,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
