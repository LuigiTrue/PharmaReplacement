using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RepyPharma.Api;
using RepyPharma.Data;
using RepyPharma.Domain.Entities;
using RepyPharma.Infrastructure.Identity;
using Xunit;

namespace RepyPharma.Consumption.Tests;

public sealed class ApiSessionTests
{
    private sealed class MockStore : IDbContextFactory<AppDbContext>
    {
        private readonly DbContextOptions<AppDbContext> _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        public AppDbContext CreateDbContext() => new(_options);
    }

    private sealed class TestApp : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseContentRoot(Path.GetFullPath("../../../../../backend", AppContext.BaseDirectory));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextFactory<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddSingleton<IDbContextFactory<AppDbContext>, MockStore>();
                services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
            });
        }
    }

    private static async Task CsrfAsync(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        var csrf = await client.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf!.Token);
    }

    [Fact]
    public async Task ExistingHashRoleChecksCsrfAndLogoutUseIdentityCookies()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        using var scope = app.Services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Empty(await users.Users.ToArrayAsync());
        var user = new ApplicationUser { UserName = "fixture", Name = "Conta de teste", Email = "fixture@example.invalid" };
        const string password = "Synthetic123!";
        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        var hash = user.PasswordHash;
        Assert.True((await users.CreateAsync(user)).Succeeded);
        Assert.True((await roles.CreateAsync(new(AuthRoles.Consulta))).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, AuthRoles.Consulta)).Succeeded);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var login = new LoginRequest(user.Email, password, true);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", login)).StatusCode);
        await CsrfAsync(client);
        var response = await client.PostAsJsonAsync("/api/auth/login", login);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), v => v.Contains(".AspNetCore.Identity.Application="));
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("secure", cookie.ToLowerInvariant());
        Assert.Contains("expires=", cookie.ToLowerInvariant());
        var me = await client.GetFromJsonAsync<SessionResponse>("/api/auth/me");
        Assert.Equal(user.Name, me!.Name);
        Assert.Contains(AuthRoles.Consulta, me.Roles);
        Assert.True(me.CanReadModules);
        await CsrfAsync(client);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/importacoes/Financeiro/confirmacao", new PreviewTicket("invalid"))).StatusCode);
        Assert.True((await users.RemoveFromRoleAsync(user, AuthRoles.Consulta)).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/estoque/consumo")).StatusCode);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        await CsrfAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(hash, (await users.FindByNameAsync("fixture"))!.PasswordHash);
        user.IsActive = false;
        Assert.True((await users.UpdateAsync(user)).Succeeded);
        await CsrfAsync(client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", login)).StatusCode);
    }

    [Fact]
    public async Task FinancialPreviewSurvivesRequestsAndOnlyItsOwnerCanDiscardOrConfirm()
    {
        using var app = new TestApp();
        using var scope = app.Services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await roles.CreateAsync(new(AuthRoles.Farmacia))).Succeeded);

        async Task<HttpClient> SignedIn(string name)
        {
            var user = new ApplicationUser { UserName = name, Email = name + "@example.invalid" };
            Assert.True((await users.CreateAsync(user, "Synthetic123!")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, AuthRoles.Farmacia)).Succeeded);
            var client = app.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
            await CsrfAsync(client);
            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(name, "Synthetic123!", false))).StatusCode);
            await CsrfAsync(client);
            return client;
        }

        using var owner = await SignedIn("owner");
        using var other = await SignedIn("other");
        using var form = new MultipartFormDataContent();
        var today = RepyPharma.Services.Import.ReportCalendar.Today(TimeProvider.System);
        form.Add(new StringContent(today.ToString("yyyy-MM-01")), "competencia");
        form.Add(new StreamContent(ConsumptionImportTests.Csv(MonthlyPriceImportTests.Sector(price: "2,125"))), "arquivo", "anonimo.csv");
        var response = await owner.PostAsync("/api/importacoes/Financeiro/previa", form);
        response.EnsureSuccessStatusCode();
        var preview = await response.Content.ReadFromJsonAsync<ReportPreview>();
        Assert.True(preview!.Report.CanConfirm);
        Assert.Equal(2.125m, Assert.Single(preview.Report.Products).UnitPurchasePrice);
        var ticket = new PreviewTicket(Assert.IsType<string>(preview.Ticket));
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync("/api/importacoes/Financeiro/confirmacao", ticket)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/importacoes/Entradas/confirmacao", ticket)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync("/api/importacoes/Financeiro/descarte", ticket)).StatusCode);
        var discarded = await owner.PostAsJsonAsync("/api/importacoes/Financeiro/confirmacao", ticket);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, discarded.StatusCode);
        var result = await discarded.Content.ReadFromJsonAsync<RepyPharma.Models.Analytics.ConsumptionImportResultDto>();
        Assert.Equal("InvalidPreview", Assert.Single(result!.Issues).Code);
    }

    [Fact]
    public async Task FiveWrongPasswordsLockAccountAndApiMissesReturn404()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        using (var scope = app.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await users.CreateAsync(new() { UserName = "lock", Email = "lock@example.invalid" }, "Synthetic123!")).Succeeded);
        }
        await CsrfAsync(client);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("lock", "incorrect", false))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("lock", "Synthetic123!", false))).StatusCode);
        using var check = app.Services.CreateScope();
        var manager = check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True(await manager.IsLockedOutAsync((await manager.FindByNameAsync("lock"))!));
        var missing = await client.GetAsync("/api/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.NotEqual("text/html", missing.Content.Headers.ContentType?.MediaType);
    }
}
