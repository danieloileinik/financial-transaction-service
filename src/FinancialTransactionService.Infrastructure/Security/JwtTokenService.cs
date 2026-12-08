using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FinancialTransactionService.Application;
using FinancialTransactionService.Application.Abstractions.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FinancialTransactionService.Infrastructure.Security;

public class JwtTokenService(IOptions<JwtSettings> jwtSettings) : ITokenService
{
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;
    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Value.SecretKey)),
        SecurityAlgorithms.HmacSha256
    );

    public string GenerateUserToken(Guid accountId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, accountId.ToString()),
            new(ClaimTypes.Role, SecurityRoles.User),
        };
        return GenerateToken(claims);
    }

    public string GenerateAdminToken() =>
        GenerateToken([new Claim(ClaimTypes.Role, SecurityRoles.Admin)]);

    public string GenerateAtmToken() =>
        GenerateToken([new Claim(ClaimTypes.Role, SecurityRoles.Atm)]);

    private string GenerateToken(IEnumerable<Claim> claims)
    {
        var token = new JwtSecurityToken(
            _jwtSettings.Issuer,
            _jwtSettings.Audience,
            claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
            signingCredentials: _credentials
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
