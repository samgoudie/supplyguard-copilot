using System.Net;
using System.Text;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class MedicineResearchTests
{
    [Fact]
    public async Task ReconciledResearchUsesOnlyTheFixedOfficialPublisherAndPublicMedicineName()
    {
        var client = new MedicineResearch(new HttpClient(new Handler(false)));
        var answer = await client.SearchAsync("Synthetic medicine", CancellationToken.None);
        Assert.Equal("MHRA / GOV.UK", answer.Publisher);
        Assert.Equal("https://www.gov.uk/drug-device-alerts/synthetic-example", Assert.Single(answer.Articles).Url);
    }

    [Fact]
    public async Task ExternalPublisherLinksCannotBePresentedAsVerifiedRegulatorEvidence()
    {
        var client = new MedicineResearch(new HttpClient(new Handler(true)));
        await Assert.ThrowsAsync<InvalidDataException>(() => client.SearchAsync("Synthetic medicine", CancellationToken.None));
    }

    private sealed class Handler(bool unsafeLink) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("www.gov.uk", request.RequestUri!.Host);
            Assert.Equal("/api/search.json", request.RequestUri.AbsolutePath);
            Assert.Contains("filter_format=medical_safety_alert", request.RequestUri.Query);
            Assert.Contains("Synthetic%20medicine", request.RequestUri.Query);
            Assert.Null(request.Headers.Authorization);
            var link = unsafeLink ? "https://untrusted.invalid/example" : "/drug-device-alerts/synthetic-example";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(System.Text.Json.JsonSerializer.Serialize(new
                {
                    total = 1, results = new[] { new
                    {
                        title = "Synthetic regulator fixture", description = "Fictional evidence for tests only.",
                        link, format = "medical_safety_alert", public_timestamp = "2026-11-16T00:00:00Z",
                        organisations = new[] { new { slug = "medicines-and-healthcare-products-regulatory-agency" } }
                    } }
                }), Encoding.UTF8, "application/json")
            });
        }
    }
}
