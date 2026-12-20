using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenPayments.Sdk.Generated.Wallet;

namespace OpenPayments.Sdk.Clients;

internal abstract class WalletAddressClientBase
{
    protected readonly WalletAddressClient _client;
    protected readonly HttpClient _httpClient;

    protected WalletAddressClientBase(HttpClient http)
    {
        _httpClient = http;
        _client = new WalletAddressClient(http);
    }

    private string GetWalletAddressUrl(string walletAddressOrPaymentPointer, string suffix = "")
    {
        if (string.IsNullOrWhiteSpace(walletAddressOrPaymentPointer))
            throw new ArgumentException(
                "Value cannot be null or whitespace.",
                nameof(walletAddressOrPaymentPointer)
            );

        var url = NormalizeWalletAddress(walletAddressOrPaymentPointer);
        StringBuilder builder = new(NormalizeWalletAddress(walletAddressOrPaymentPointer));

        if (!string.IsNullOrWhiteSpace(suffix))
        {
            builder.Append(suffix);
        }

        return builder.ToString();
    }

    protected async Task<WalletAddress> GetWalletAddressInternalAsync(
        string walletAddressOrPaymentPointer,
        CancellationToken cancellationToken = default
    )
    {
        string walletAddress = GetWalletAddressUrl(walletAddressOrPaymentPointer);
        return await _client
            .GetWalletAddressAsync(walletAddress, cancellationToken)
            .ConfigureAwait(false);
    }

    protected async Task<JsonWebKeySet> GetWalletAddressKeysInternalAsync(
        string walletAddressOrPaymentPointer,
        CancellationToken cancellationToken = default
    )
    {
        string walletAddress = GetWalletAddressUrl(walletAddressOrPaymentPointer);
        if (!walletAddress.EndsWith("jwks.json", StringComparison.Ordinal))
        {
            walletAddress = walletAddress.TrimEnd('/') + "/jwks.json";
        }

        using var response = await _httpClient
            .GetAsync(walletAddress, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        var document = JObject.Parse(json);
        if (document["keys"] is JArray keys)
        {
            document["keys"] = new JArray(keys.Where(IsSupportedKey));
        }

        return JsonConvert.DeserializeObject<JsonWebKeySet>(document.ToString())
            ?? new JsonWebKeySet();
    }

    private static bool IsSupportedKey(JToken key)
    {
        return Matches(key, "alg", "EdDSA")
            && Matches(key, "kty", "OKP")
            && Matches(key, "crv", "Ed25519");
    }

    private static bool Matches(JToken key, string field, string expected)
    {
        var value = key[field];
        return value == null
            || value.Type != JTokenType.String
            || string.Equals(value.Value<string>(), expected, StringComparison.Ordinal);
    }

    private static string NormalizeWalletAddress(string input)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var uri))
            return uri.ToString();

        if (input.StartsWith('$'))
        {
            var withoutDollar = input.Substring(1);
            return $"https://{withoutDollar}";
        }

        throw new ArgumentException(
            "Input must be an absolute URL or a payment pointer string starting with '$'.",
            nameof(input)
        );
    }
}
