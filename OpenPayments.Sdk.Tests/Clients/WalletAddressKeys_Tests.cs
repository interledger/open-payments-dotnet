using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using Moq.Protected;
using OpenPayments.Sdk.Clients;
using OpenPayments.Sdk.Generated.Wallet;

namespace OpenPayments.Sdk.Tests.Clients;

public class WalletAddressKeys_Tests
{
    [Fact]
    public async Task GetWalletAddressKeysAsync_SkipsUnsupportedKeyTypes()
    {
        HttpRequestMessage? sent = null;
        var body = """
            {
              "keys": [
                {
                  "kid": "test-kid",
                  "alg": "EdDSA",
                  "kty": "OKP",
                  "crv": "Ed25519",
                  "x": "public-key"
                },
                {
                  "kid": "rsa-key",
                  "alg": "RS256",
                  "kty": "RSA",
                  "n": "abc",
                  "e": "AQAB"
                }
              ]
            }
            """;
        var client = new UnauthenticatedClient(CreateClient(HttpStatusCode.OK, body, request => sent = request));

        var result = await client.GetWalletAddressKeysAsync("https://example.com/alice");

        result.Keys.Should().ContainSingle(key => key.Kid == "test-kid");
        sent.Should().NotBeNull();
        sent!.RequestUri!.ToString().Should().Be("https://example.com/alicejwks.json");
        sent.Headers.Accept.ToString().Should().Contain("application/json");
    }

    [Fact]
    public async Task GetWalletAddressKeysAsync_MalformedEd25519Key_ThrowsApiException()
    {
        var body = """
            {
              "keys": [
                {
                  "kid": "test-kid",
                  "alg": "EdDSA",
                  "kty": "OKP",
                  "crv": "Ed25519",
                  "x": "public-key"
                },
                {
                  "alg": "EdDSA",
                  "kty": "OKP",
                  "crv": "Ed25519",
                  "x": "abc"
                }
              ]
            }
            """;
        var client = new UnauthenticatedClient(CreateClient(HttpStatusCode.OK, body, _ => { }));

        var act = () => client.GetWalletAddressKeysAsync("https://example.com/alice");

        await act.Should().ThrowAsync<ApiException>();
    }

    [Fact]
    public async Task GetWalletAddressKeysAsync_NotFound_ThrowsApiException()
    {
        var client = new UnauthenticatedClient(
            CreateClient(HttpStatusCode.NotFound, "missing", _ => { })
        );

        var act = () => client.GetWalletAddressKeysAsync("https://example.com/alice");

        var exception = await act.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(404);
    }

    private static HttpClient CreateClient(
        HttpStatusCode status,
        string body,
        Action<HttpRequestMessage> onRequest
    )
    {
        var handler = new Mock<HttpMessageHandler>();
        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .Returns<HttpRequestMessage, CancellationToken>(
                (request, _) =>
                {
                    onRequest(request);
                    return Task.FromResult(
                        new HttpResponseMessage
                        {
                            StatusCode = status,
                            Content = new StringContent(body, Encoding.UTF8, "application/json"),
                        }
                    );
                }
            );

        return new HttpClient(handler.Object);
    }
}
