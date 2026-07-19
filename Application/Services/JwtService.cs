using Microsoft.Extensions.Configuration;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services
{
    public class JwtService
    {
        private readonly IConfiguration _config;

        public JwtService(IConfiguration config) => _config = config;

        public string GenerateToken(int userId, string username, string role, int companyId, string email = "")
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiry = DateTime.UtcNow.AddMinutes(double.Parse(_config["Jwt:ExpiryMinutes"] ?? "480"));

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim("username", username),
                new Claim("role", role),
                new Claim("Company_Id", companyId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: expiry,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public static int GetUserId(ClaimsPrincipal u) =>
            int.TryParse(u.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? u.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var i) ? i : 0;

        public static int GetCompanyId(ClaimsPrincipal u) =>
            int.TryParse(u.FindFirst("Company_Id")?.Value, out var i) ? i : 0;

        public static string GetUsername(ClaimsPrincipal u) => u.FindFirst("username")?.Value ?? "unknown";
        public static string GetRole(ClaimsPrincipal u) => u.FindFirst("role")?.Value ?? "user";
    }
}
