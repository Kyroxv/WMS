using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using WMS.Licensing.Contracts.Dtos;

namespace WMS.Licensing.Api.Tests;

public sealed class LicensingApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public LicensingApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task FullLifecycle_CreateActivateValidateAndRevoke_WorksEndToEnd()
    {
        // 1. Criar licença como administrador
        using var createMsg = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/licenses")
        {
            Content = JsonContent.Create(new CreateLicenseRequest(DurationDays: 30, MaxInstallations: 1, CustomerReference: "Teste"))
        };
        createMsg.Headers.Add("X-Admin-Api-Key", "dev-admin-key");

        var createResp = await _client.SendAsync(createMsg);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<CreateLicenseResponse>();
        Assert.NotNull(created);
        Assert.StartsWith("WMS-", created.LicenseKey);

        // 2. Ativar na instalação A
        var installationId = Guid.NewGuid().ToString("D");
        var activateResp = await _client.PostAsJsonAsync(
            "/api/v1/licenses/activate",
            new ActivateLicenseRequest(created.LicenseKey, installationId, "1.0.0", "Windows"));
        Assert.Equal(HttpStatusCode.OK, activateResp.StatusCode);
        var activated = await activateResp.Content.ReadFromJsonAsync<LicenseTokenResponse>();
        Assert.NotNull(activated);
        Assert.True(activated.Success);
        Assert.False(string.IsNullOrWhiteSpace(activated.SignedToken));

        // 3. Tentar ativar numa 2ª instalação (deve falhar porque MaxInstallations = 1)
        var secondActivateResp = await _client.PostAsJsonAsync(
            "/api/v1/licenses/activate",
            new ActivateLicenseRequest(created.LicenseKey, Guid.NewGuid().ToString("D"), "1.0.0", "Windows"));
        Assert.Equal(HttpStatusCode.Forbidden, secondActivateResp.StatusCode);

        // 4. Validar instalação A
        var validateResp = await _client.PostAsJsonAsync(
            "/api/v1/licenses/validate",
            new ValidateLicenseRequest(installationId, activated.SignedToken!, "1.0.0"));
        Assert.Equal(HttpStatusCode.OK, validateResp.StatusCode);
        var validated = await validateResp.Content.ReadFromJsonAsync<LicenseTokenResponse>();
        Assert.NotNull(validated);
        Assert.True(validated.Success);

        // 5. Revogar licença
        using var revokeMsg = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/licenses/revoke")
        {
            Content = JsonContent.Create(new RevokeLicenseRequest(created.LicenseKey, "Teste de revogação"))
        };
        revokeMsg.Headers.Add("X-Admin-Api-Key", "dev-admin-key");
        var revokeResp = await _client.SendAsync(revokeMsg);
        Assert.Equal(HttpStatusCode.OK, revokeResp.StatusCode);

        // 6. Validar após revogação deve retornar Forbidden com LICENSE_REVOKED
        var afterRevokeResp = await _client.PostAsJsonAsync(
            "/api/v1/licenses/validate",
            new ValidateLicenseRequest(installationId, validated.SignedToken!, "1.0.0"));
        Assert.Equal(HttpStatusCode.Forbidden, afterRevokeResp.StatusCode);
        var afterRevoke = await afterRevokeResp.Content.ReadFromJsonAsync<LicenseTokenResponse>();
        Assert.NotNull(afterRevoke);
        Assert.Equal("LICENSE_REVOKED", afterRevoke.ErrorCode);
    }
}
