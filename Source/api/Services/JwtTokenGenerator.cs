using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;
using Tanuki.AcademicPerformance.WebAPI.Providers;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly SigningCredentials signingCredentials;
    private readonly string issuer, audience;

    public JwtTokenGenerator(AppSettings appSettingsProvider)
    {
        JwtAuthentication jwtAuthenticationSettings = appSettingsProvider.JwtAuthentication;

        issuer = jwtAuthenticationSettings.Issuer;
        audience = jwtAuthenticationSettings.Audience;
        signingCredentials = new(jwtAuthenticationSettings.SymmetricSecurityKey, SecurityAlgorithms.HmacSha256);
    }

    public string Generate(uint userId, string role, DateTime expiresAt)
    {
        Claim[] claims = [
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ];

        JwtSecurityToken jwtSecurityToken = new(issuer, audience, claims, null, expiresAt, signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
    }
}
