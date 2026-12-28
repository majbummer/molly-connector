using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ConnectorDB.Services;

// Sends correction reports by email through Microsoft Graph (client-credentials flow, Mail.Send application permission).
// Railway variables: GRAPH_TENANT_ID, GRAPH_CLIENT_ID, GRAPH_CLIENT_SECRET, CORRECTIONS_MAILBOX (the mailbox that sends and receives).
// Nothing is stored on the server: Railway has no volume, so the email is the record.
public class CorrectionMailer
{
    private readonly string? _tenant, _client, _secret, _mailbox;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private string? _token; private DateTime _tokenExpires = DateTime.MinValue;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public CorrectionMailer(IConfiguration config)
    {
        _tenant = config["GRAPH_TENANT_ID"]; _client = config["GRAPH_CLIENT_ID"];
        _secret = config["GRAPH_CLIENT_SECRET"]; _mailbox = config["CORRECTIONS_MAILBOX"];
    }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_tenant) && !string.IsNullOrWhiteSpace(_client)
                             && !string.IsNullOrWhiteSpace(_secret) && !string.IsNullOrWhiteSpace(_mailbox);

    private async Task<string> TokenAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_token != null && DateTime.UtcNow < _tokenExpires) return _token;
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _client!, ["client_secret"] = _secret!, ["grant_type"] = "client_credentials",
                ["scope"] = "https://graph.microsoft.com/.default",
            });
            using var r = await Http.PostAsync($"https://login.microsoftonline.com/{_tenant}/oauth2/v2.0/token", form);
            var body = await r.Content.ReadAsStringAsync();
            if (!r.IsSuccessStatusCode) throw new InvalidOperationException($"token request failed ({(int)r.StatusCode}): {body}");
            using var j = JsonDocument.Parse(body);
            _token = j.RootElement.GetProperty("access_token").GetString();
            _tokenExpires = DateTime.UtcNow.AddSeconds(j.RootElement.GetProperty("expires_in").GetInt32() - 300);
            return _token!;
        }
        finally { _lock.Release(); }
    }

    public async Task SendAsync(string subject, string text, string? replyTo)
    {
        if (!IsConfigured) throw new InvalidOperationException("mail is not configured");
        var message = new Dictionary<string, object>
        {
            ["subject"] = subject,
            ["body"] = new { contentType = "Text", content = text },
            ["toRecipients"] = new[] { new { emailAddress = new { address = _mailbox } } },
        };
        if (!string.IsNullOrWhiteSpace(replyTo)) message["replyTo"] = new[] { new { emailAddress = new { address = replyTo } } };
        var payload = JsonSerializer.Serialize(new { message, saveToSentItems = false });
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(_mailbox!)}/sendMail")
        { Content = new StringContent(payload, Encoding.UTF8, "application/json") };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync());
        using var r = await Http.SendAsync(req);
        if (!r.IsSuccessStatusCode) throw new InvalidOperationException($"sendMail failed ({(int)r.StatusCode}): {await r.Content.ReadAsStringAsync()}");
    }
}
