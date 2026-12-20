using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Exceptions;
using PayFlow.Api.Security;
using PayFlow.Api.Services;

namespace PayFlow.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_is_not_the_password_and_verifies()
    {
        var hash = PasswordHasher.Hash("Secret#123");

        Assert.DoesNotContain("Secret#123", hash);
        Assert.True(PasswordHasher.Verify("Secret#123", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
    }

    [Fact]
    public void Same_password_produces_different_hashes_because_of_salt()
    {
        Assert.NotEqual(PasswordHasher.Hash("Secret#123"), PasswordHasher.Hash("Secret#123"));
    }
}

public class AuthServiceTests
{
    private static AuthService CreateService()
    {
        var db = new PayFlowDbContext(new DbContextOptionsBuilder<PayFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "unit-test-signing-key-that-is-long-enough-1234567890",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:ExpiryMinutes"] = "30"
        }).Build();

        return new AuthService(db, config, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task Register_then_login_returns_a_token()
    {
        var auth = CreateService();
        await auth.RegisterAsync(new RegisterRequest { FullName = "Asha Rao", Email = "Asha@Example.com", Password = "Password1!" });

        var login = await auth.LoginAsync(new LoginRequest { Email = "asha@example.com", Password = "Password1!" });

        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.Equal("asha@example.com", login.User.Email);
    }

    [Fact]
    public async Task Registering_the_same_email_twice_is_rejected()
    {
        var auth = CreateService();
        var request = new RegisterRequest { FullName = "Asha Rao", Email = "asha@example.com", Password = "Password1!" };
        await auth.RegisterAsync(request);

        await Assert.ThrowsAsync<ConflictException>(() => auth.RegisterAsync(request));
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var auth = CreateService();
        await auth.RegisterAsync(new RegisterRequest { FullName = "Asha Rao", Email = "asha@example.com", Password = "Password1!" });

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "asha@example.com", Password = "nope" }));
    }
}
