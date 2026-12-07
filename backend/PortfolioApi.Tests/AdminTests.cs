using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace PortfolioApi.Tests;

public class AdminTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose()
    {
        _factory.Dispose();
    }

    // Hulpmethoden

    // Registreert een gebruiker (krijgt Gast) geeft hem daarna rechtstreeks via Identity een andere rol
    private async Task ZetRolAsync(string email, string rol)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        await userManager.RemoveFromRolesAsync(user!, await userManager.GetRolesAsync(user!));
        await userManager.AddToRoleAsync(user!, rol);
    }

    private async Task<string> GetIdAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return user!.Id;
    }

    // Maakt een ingelogde client met de gevraagde rol
    private async Task<HttpClient> MaakIngelogdeClientAsync(string email, string rol)
    {
        var client = _factory.MaakClient();
        await TestHelpers.RegisterAsync(client, email, TestHelpers.Wachtwoord);
        if (rol != "Gast")
        {
            await ZetRolAsync(email, rol);
        }
        await TestHelpers.LoginAsync(client, email, TestHelpers.Wachtwoord);
        return client;
    }

    private static Task<HttpResponseMessage> SetRoleAsync(HttpClient client, string id, string rol)
    {
        return client.PutAsJsonAsync($"/api/admin/users/{id}/role", new { role = rol });
    }

    // Autorisatie

    [Fact]
    public async Task SetRole_ZonderLogin_Geeft401()
    {
        // Arrange
        var client = _factory.MaakClient();
        await TestHelpers.RegisterAsync(client, "gast@test.nl", TestHelpers.Wachtwoord);
        var id = await GetIdAsync("gast@test.nl");
        var anoniem = _factory.MaakClient();

        // Act
        var response = await SetRoleAsync(anoniem, id, "Editor");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SetRole_AlsGast_Geeft403()
    {
        // Arrange
        var gast = await MaakIngelogdeClientAsync("gast@test.nl", "Gast");
        var id = await GetIdAsync("gast@test.nl");

        // Act
        var response = await SetRoleAsync(gast, id, "Editor");

        // Assert: zichzelf Editor maken lukt niet
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Gast", await _factory.GetRolesAsync("gast@test.nl"));
    }

    [Fact]
    public async Task SetRole_AlsEditor_Geeft403()
    {
        // Arrange
        var editor = await MaakIngelogdeClientAsync("editor@test.nl", "Editor");
        var anderClient = _factory.MaakClient();
        await TestHelpers.RegisterAsync(anderClient, "gast@test.nl", TestHelpers.Wachtwoord);
        var id = await GetIdAsync("gast@test.nl");

        // Act
        var response = await SetRoleAsync(editor, id, "Editor");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Gast", await _factory.GetRolesAsync("gast@test.nl"));
    }

    // Toekennen

    [Fact]
    public async Task SetRole_AdminMaaktGastEditor_Geeft200EnRolIsGewijzigd()
    {
        // Arrange
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var gastClient = _factory.MaakClient();
        await TestHelpers.RegisterAsync(gastClient, "gast@test.nl", TestHelpers.Wachtwoord);
        var id = await GetIdAsync("gast@test.nl");

        // Act
        var response = await SetRoleAsync(admin, id, "Editor");

        // Assert: statuscode en het effect in de database (precies één rol: Editor)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rollen = await _factory.GetRolesAsync("gast@test.nl");
        Assert.Single(rollen);
        Assert.Contains("Editor", rollen);
    }

    [Fact]
    public async Task SetRole_AdminMaaktEditorWeerGast_Geeft200EnRolIsGewijzigd()
    {
        // Arrange
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var editorClient = _factory.MaakClient();
        await TestHelpers.RegisterAsync(editorClient, "editor@test.nl", TestHelpers.Wachtwoord);
        await ZetRolAsync("editor@test.nl", "Editor");
        var id = await GetIdAsync("editor@test.nl");

        // Act
        var response = await SetRoleAsync(admin, id, "Gast");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rollen = await _factory.GetRolesAsync("editor@test.nl");
        Assert.Single(rollen);
        Assert.Contains("Gast", rollen);
    }

    // Ongeldige invoer

    [Theory]
    [InlineData("Admin")]
    [InlineData("Onzin")]
    [InlineData("")]
    public async Task SetRole_OngeldigeRol_Geeft400EnRolBlijftGelijk(string rol)
    {
        // Arrange
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var gastClient = _factory.MaakClient();
        await TestHelpers.RegisterAsync(gastClient, "gast@test.nl", TestHelpers.Wachtwoord);
        var id = await GetIdAsync("gast@test.nl");

        // Act
        var response = await SetRoleAsync(admin, id, rol);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var rollen = await _factory.GetRolesAsync("gast@test.nl");
        Assert.Single(rollen);
        Assert.Contains("Gast", rollen);
    }

    [Fact]
    public async Task SetRole_OnbekendId_Geeft404()
    {
        // Arrange
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");

        // Act
        var response = await SetRoleAsync(admin, "bestaat-niet", "Editor");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetRole_DoelgebruikerIsAdmin_Geeft400()
    {
        // Arrange: een Admin probeert zichzelf te degraderen
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var id = await GetIdAsync("admin@test.nl");

        // Act
        var response = await SetRoleAsync(admin, id, "Gast");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Admin", await _factory.GetRolesAsync("admin@test.nl"));
    }

    // Opnieuw inloggen na rolwijziging

    [Fact]
    public async Task SetRole_OudeCookieIsOngeldigEnNieuweLoginToontNieuweRol()
    {
        // Arrange: gebruiker is ingelogd als Gast
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var gast = await MaakIngelogdeClientAsync("gast@test.nl", "Gast");
        var id = await GetIdAsync("gast@test.nl");

        // Act
        await SetRoleAsync(admin, id, "Editor");
        var meMetOudeCookie = await gast.GetAsync("/api/auth/me");
        await TestHelpers.LoginAsync(gast, "gast@test.nl", TestHelpers.Wachtwoord);
        var meNaLogin = await gast.GetAsync("/api/auth/me");

        // Assert: oude cookie werkt niet meer, nieuwe login geeft de nieuwe rol
        Assert.Equal(HttpStatusCode.Unauthorized, meMetOudeCookie.StatusCode);
        Assert.Equal(HttpStatusCode.OK, meNaLogin.StatusCode);
        Assert.Contains("Editor", await meNaLogin.Content.ReadAsStringAsync());
    }

    // Gebruikerslijst

    [Fact]
    public async Task GetUsers_AlsAdmin_Geeft200EnToontGebruikersMetRol()
    {
        // Arrange
        var admin = await MaakIngelogdeClientAsync("admin@test.nl", "Admin");
        var gastClient = _factory.MaakClient();
        await TestHelpers.RegisterAsync(gastClient, "gast@test.nl", TestHelpers.Wachtwoord);

        // Act
        var response = await admin.GetAsync("/api/admin/users");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tekst = await response.Content.ReadAsStringAsync();
        Assert.Contains("admin@test.nl", tekst);
        Assert.Contains("gast@test.nl", tekst);
    }

    [Fact]
    public async Task GetUsers_AlsGast_Geeft403()
    {
        // Arrange
        var gast = await MaakIngelogdeClientAsync("gast@test.nl", "Gast");

        // Act
        var response = await gast.GetAsync("/api/admin/users");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_ZonderLogin_Geeft401()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/admin/users");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}