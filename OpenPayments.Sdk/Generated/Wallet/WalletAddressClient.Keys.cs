using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OpenPayments.Sdk.Generated.Wallet;

public partial class WalletAddressClient
{
    /// <summary>
    /// Fetches a wallet JWKS, skips key types this client cannot use, and deserializes the rest.
    /// </summary>
    public virtual async Task<JsonWebKeySet> GetWalletAddressKeysSkippingUnsupportedAsync(
        string walletAddress,
        CancellationToken cancellationToken
    )
    {
        var client_ = _httpClient;
        using var request_ = new HttpRequestMessage();
        request_.Method = HttpMethod.Get;
        request_.Headers.Accept.Add(
            System.Net.Http.Headers.MediaTypeWithQualityHeaderValue.Parse("application/json")
        );

        var urlBuilder_ = new StringBuilder(walletAddress);
        if (!walletAddress.EndsWith("jwks.json", StringComparison.Ordinal))
        {
            if (!walletAddress.EndsWith('/'))
            {
                urlBuilder_.Append('/');
            }
            urlBuilder_.Append("jwks.json");
        }

        PrepareRequest(client_, request_, urlBuilder_);
        var url_ = urlBuilder_.ToString();
        request_.RequestUri = new Uri(url_, UriKind.RelativeOrAbsolute);
        PrepareRequest(client_, request_, url_);

        using var response_ = await client_
            .SendAsync(request_, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var headers_ = new Dictionary<string, IEnumerable<string>>();
        foreach (var item_ in response_.Headers)
        {
            headers_[item_.Key] = item_.Value;
        }
        if (response_.Content?.Headers != null)
        {
            foreach (var item_ in response_.Content.Headers)
            {
                headers_[item_.Key] = item_.Value;
            }
        }

        ProcessResponse(client_, response_);

        var status_ = (int)response_.StatusCode;
        var responseText_ =
            response_.Content == null
                ? string.Empty
                : await response_.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (status_ == 404)
        {
            throw new ApiException("JWKS Document Not Found", status_, responseText_, headers_, null);
        }
        if (status_ != 200)
        {
            throw new ApiException(
                "The HTTP status code of the response was not expected (" + status_ + ").",
                status_,
                responseText_,
                headers_,
                null
            );
        }

        try
        {
            var document = JObject.Parse(responseText_);
            if (document["keys"] is JArray keys)
            {
                document["keys"] = new JArray(keys.Where(IsSupportedKey));
            }

            return JsonConvert.DeserializeObject<JsonWebKeySet>(
                    document.ToString(),
                    JsonSerializerSettings
                ) ?? throw new ApiException(
                    "Response was null which was not expected.",
                    status_,
                    responseText_,
                    headers_,
                    null
                );
        }
        catch (Exception exception) when (exception is not ApiException)
        {
            throw new ApiException(
                "Could not deserialize the response body string as "
                    + typeof(JsonWebKeySet).FullName
                    + ".",
                status_,
                responseText_,
                headers_,
                exception
            );
        }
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
}
