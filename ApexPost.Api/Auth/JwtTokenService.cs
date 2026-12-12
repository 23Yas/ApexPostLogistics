using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Auth;

/// <summary>Creates JWTs using the API's configured signing key, issuer and audience.</summary>
public sealed class JwtTokenService
{
    private readonly SymmetricSecurityKey _signingKey;
    private readonly string _issuer;
    private readonly string _audience;

    /// <summary>Initializes the token service with the resolved JWT configuration.</summary>
    public JwtTokenService(string key, string issuer, string audience)
    {
        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        _issuer = issuer;
        _audience = audience;
    }

    /// <summary>Creates a signed JWT containing the supplied claims.</summary>
    public string CreateToken(IEnumerable<Claim> claims, TimeSpan lifetime)
    {
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
