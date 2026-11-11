using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;
using Tanuki.AcademicPerformance.WebAPI.Providers;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/authentication")]
public sealed class Authentication(
    DatabaseContext databaseContext,
    AppSettings appSettingsProvider,
    IJwtTokenGenerator jwtTokenGenerator,
    ITokenGenerator tokenGenerator
) : ControllerBase
{
    private readonly ushort jwtAccessTokenLifetime = appSettingsProvider.JwtAuthentication.Lifetime;
    private readonly string googleClientId = appSettingsProvider.GoogleAuthentication.ClientId;

    private DateTime CalculateJwtTokenExpiration(DateTime startsAt) => startsAt.AddMinutes(jwtAccessTokenLifetime);

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        User? user =
            await this.GetAutorizedUser(
                databaseContext.Users.AsNoTracking()
            );

        if (user is null)
            return Unauthorized();

        AuthenticationMeResponse response = new()
        {
            Id = user.Id,
            Login = user.Login,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        };

        return Ok(response);
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] AuthenticationGoogleLoginRequest request)
    {
        GoogleJsonWebSignature.Payload payload;

        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [googleClientId]
            });
        }
        catch (InvalidJwtException)
        {
            return Problem("Недействительный Google ID Token.", statusCode: 401);
        }

        string email = payload.Email.ToLowerInvariant();

        User? user = await databaseContext.Users.FirstOrDefaultAsync(x => x.Login == email);

        DateTime utcNow = DateTime.UtcNow;

        if (user is null)
        {

            bool isFirstUser = !await databaseContext.Users.AnyAsync();

            user = new User
            {
                Login = email,
                FirstName = payload.GivenName,
                LastName = payload.FamilyName,
                Role = isFirstUser ? UserRole.Administrator : UserRole.Student,
                CreatedAt = utcNow
            };

            databaseContext.Users.Add(user);
            await databaseContext.SaveChangesAsync();
        }

        return Ok(await CreateTokenPair(user, utcNow));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] AuthenticationRefreshRequest refreshRequest)
    {
        Entities.Authentication? authentication = await GetAuthenticationByRefreshToken(refreshRequest.RefreshToken);

        if (authentication is null)
            return Unauthorized();

        DateTime utcNow = DateTime.UtcNow;

        if (authentication.ExpiresAt is not null && authentication.ExpiresAt < utcNow)
        {
            databaseContext.Authentications.Remove(authentication);
            await databaseContext.SaveChangesAsync();

            return Unauthorized();
        }

        User user = await databaseContext.Users.FirstAsync(x => x.Id == authentication.UserId);

        DateTime accessTokenExpiresAt = CalculateJwtTokenExpiration(utcNow);

        authentication.UsedAt = utcNow;
        databaseContext.Update(authentication);
        await databaseContext.SaveChangesAsync();

        return Ok(
            new AuthenticationRefreshResponse()
            {
                AccessToken = jwtTokenGenerator.Generate(authentication.UserId, user.Role.ToString(), accessTokenExpiresAt),
                AccessTokenExpiresAt = accessTokenExpiresAt
            }
        );
    }

    [HttpPost("revoke")]
    public async Task<IActionResult> Revoke([FromBody] AuthenticationRevokeRequest revokeRequest)
    {
        Entities.Authentication? authentication = await GetAuthenticationByRefreshToken(revokeRequest.RefreshToken);

        if (authentication is null)
            return Unauthorized();

        databaseContext.Authentications.Remove(authentication);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }

    private async Task<AuthenticationLoginResponse> CreateTokenPair(User user, DateTime utcNow)
    {
        ReadOnlySpan<byte> refreshTokenBytes = tokenGenerator.Generate(128);
        string refreshToken = Encoding.UTF8.GetString(refreshTokenBytes);
        byte[] refreshTokenHash = SHA256.HashData(refreshTokenBytes);

        DateTime
            accessTokenExpiresAt = CalculateJwtTokenExpiration(utcNow),
            refreshTokenExpiresAt = utcNow.AddMonths(6);

        List<Entities.Authentication> existingAuthentications =
            await databaseContext.Authentications
                .Where(x => x.UserId == user.Id)
                .OrderByDescending(x => x.UsedAt)
                .ToListAsync();

        if (existingAuthentications.Count > 10)
            databaseContext.Authentications.RemoveRange(existingAuthentications.Skip(9));

        Entities.Authentication authentication = new()
        {
            UserId = user.Id,
            CreatedAt = utcNow,
            UsedAt = utcNow,
            ExpiresAt = refreshTokenExpiresAt,
            RefreshTokenHash = refreshTokenHash
        };

        databaseContext.Add(authentication);
        await databaseContext.SaveChangesAsync();

        string accessToken = jwtTokenGenerator.Generate(user.Id, user.Role.ToString(), accessTokenExpiresAt);

        AuthenticationMeResponse userResponse = new()
        {
            Id = user.Id,
            Login = user.Login,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        };

        return new AuthenticationLoginResponse
        {
            RefreshToken = refreshToken,
            AccessToken = accessToken,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            AccessTokenExpiresAt = accessTokenExpiresAt,
            User = userResponse
        };
    }

    private static byte[] GetRefreshTokenHash(string refreshToken) => SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));

    private async Task<Entities.Authentication?> GetAuthenticationByRefreshToken(string refreshToken)
    {
        byte[] refreshTokenHash = GetRefreshTokenHash(refreshToken);
        Entities.Authentication? authentication = await databaseContext.Authentications.FirstOrDefaultAsync(x => x.RefreshTokenHash == refreshTokenHash);

        if (authentication is null)
            await Task.Delay(Random.Shared.Next(15, 100));

        return authentication;
    }
}
