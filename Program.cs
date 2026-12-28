using ConnectorDB.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database paths ───────────────────────────────────────────────────────────
// connectors.db is read-only reference data. It always comes from the app
// bundle (the Dockerfile downloads it from GitHub Releases), so every deploy
// serves the newest release — never a stale copy left on the volume.
// User-submitted corrections go to a small separate writable database: on the
// Railway volume (/data) when present so they survive redeploys, otherwise in Data/.
var volumePath      = "/data";
var dbPath          = Path.Combine(AppContext.BaseDirectory, "Data", "connectors.db");
var correctionsPath = Directory.Exists(volumePath)
    ? Path.Combine(volumePath, "corrections.db")
    : Path.Combine(AppContext.BaseDirectory, "Data", "corrections.db");

Console.WriteLine($"Using database: {dbPath}");
Console.WriteLine($"Corrections database: {correctionsPath}");
builder.Configuration["DatabasePath"] = dbPath;
builder.Configuration["CorrectionsPath"] = correctionsPath;

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddRazorPages();
builder.Services.ConfigureHttpJsonOptions(opts =>
    opts.SerializerOptions.PropertyNameCaseInsensitive = true);
builder.Services.AddSingleton<ConnectorService>();
builder.Services.AddSingleton<CorrectionMailer>();
// gzip/brotli for HTML, JSON and the multi-MB sitemap files (application/xml is in the defaults)
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// The decoder looks dash-numbered PINs (M24308) up in the database
var lookupSvc = app.Services.GetRequiredService<ConnectorService>();
PartNumberDecoder.ConnectorLookup = pn => lookupSvc.GetConnectorBasic(pn);
PartNumberDecoder.ContactLookup = pn => lookupSvc.FindContactByMakerPn(pn);
PartNumberDecoder.BackshellLookup = n => lookupSvc.GetM85049Sheet(n);
PartNumberDecoder.BackshellFormatLookup = n => lookupSvc.GetM85049Format(n);
PartNumberDecoder.BackshellMakerLookup = n => lookupSvc.GetM85049Makers(n);
PartNumberDecoder.BackshellQplLookup = n => lookupSvc.GetQpl85049(n);
PartNumberDecoder.ToolLookup = pn => lookupSvc.GetM22520Tool(pn);
PartNumberDecoder.InsertionToolLookup = pn => lookupSvc.GetM81969Tools(pn);
PartNumberDecoder.Qpl24308Lookup = pn => lookupSvc.GetQualifiedSources(pn).Select(q => (q.Supplier, q.MfrDesignation)).ToList();

app.UseResponseCompression();
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

// ── Minimal API endpoints (called by JS fetch) ───────────────────────────────
app.MapGet("/api/equivalents/{**pn}", (string pn, ConnectorService svc) =>
{
    pn = Uri.UnescapeDataString(pn ?? "").Trim().ToUpperInvariant();
    var c = svc.GetConnectorBasic(pn);
    var eq = CrossReference.Equivalents(pn).Select(e => new { pn = e.Pn, maker = e.Maker, source = e.Source });
    var qs = System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(MS27\d{3}|D38999/|M38999/(9|10)-)") ? svc.GetQualifiedSources(pn) : null;
    return Results.Ok(new { partNumber = pn, inDatabase = c != null, summary = c == null ? null : $"{c.ShellStyle}, {c.ContactCount} x size {c.ContactSize}", equivalents = eq,
                            qualified = qs?.Select(q => new { supplier = q.Supplier, designation = q.MfrDesignation, note = q.Note }) });
});
app.MapGet("/api/summary", (ConnectorService svc) => svc.GetSummary());

app.MapGet("/api/specs", (ConnectorService svc) => svc.GetSpecs());

app.MapGet("/api/search", (
    string? q, string? spec, string? series, string? type, string? qpl,
    int limit, ConnectorService svc) =>
    svc.Search(q, spec, series, type, Math.Min(limit == 0 ? 50 : limit, 200), qpl));

// ── Reference API endpoints ──────────────────────────────────────────────────
app.MapGet("/api/reference/milspecs", (ConnectorService svc) => svc.GetMilSpecs());
app.MapGet("/api/reference/crimping-tools", (ConnectorService svc) => svc.GetCrimpingTools());
app.MapGet("/api/reference/positioners", (ConnectorService svc) => svc.GetPositioners());
app.MapGet("/api/reference/insertion-tools", (ConnectorService svc) => svc.GetInsertionTools());
app.MapGet("/api/reference/wire", (ConnectorService svc) => svc.GetWireReference());
app.MapGet("/api/reference/torque", (ConnectorService svc) => svc.GetTorqueSpecs());

app.MapGet("/api/contacts", (ConnectorService svc) => svc.GetAllContacts());
app.MapGet("/api/contact-search", (string? q, ConnectorService svc) => svc.SearchContacts(q ?? ""));

app.MapGet("/api/contacts/{partNumber}", (string partNumber, ConnectorService svc) =>
{
    var result = svc.GetContact(Uri.UnescapeDataString(partNumber));
    return result is null ? Results.NotFound() : Results.Ok(result);
});

app.MapGet("/api/prefix-guide/{**pn}", (string pn, ConnectorService svc) =>
    Results.Ok(new { source = ConnectorService.PrefixGuideSource, matches = svc.MatchPrefixGuide(pn) }));

app.MapGet("/api/nsn/{**pn}", (string pn, ConnectorService svc) => Results.Ok(new { source = ConnectorService.FlisSource, nsns = svc.GetNsns(Uri.UnescapeDataString(pn).Trim().ToUpperInvariant()) }));

app.MapGet("/api/decode/{partNumber}", (string partNumber, ConnectorService svc) =>
{
    var result = PartNumberDecoder.Decode(Uri.UnescapeDataString(partNumber));
    if (result is not null && result.Fields.Count > 0)
        foreach (var n in svc.GetNsns(result.PartNumber))
            result.Fields.Add(new PartNumberDecoder.DecodedField(n.Nsn, "NSN", n.Item.ToLowerInvariant(), ConnectorService.FlisSource));
    return result is null ? Results.NotFound() : Results.Ok(result);
});

app.MapGet("/api/connector/{partNumber}", (string partNumber, ConnectorService svc) =>
{
    var result = svc.GetConnector(Uri.UnescapeDataString(partNumber));
    return result is null ? Results.NotFound() : Results.Ok(result);
});

// Correction reports are emailed to the corrections mailbox through Microsoft Graph (Services/CorrectionMailer.cs).
// Nothing is kept on the server, and nothing is published: the submitter's email only goes into Reply-To.
var corrHits = new System.Collections.Concurrent.ConcurrentDictionary<string, List<DateTime>>();
app.MapPost("/api/correction", async (HttpContext ctx, System.Text.Json.JsonElement body, CorrectionMailer mailer) =>
{
    string P(string name, int max)
    {
        var s = body.TryGetProperty(name, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";
        return s.Length > max ? s[..max] : s;
    }
    var pn = P("partNumber", 80); var field = P("fieldName", 40); var oldV = P("oldValue", 500); var newV = P("correctedValue", 2000);
    var src = P("source", 500); var notes = P("notes", 2000); var email = P("email", 200);
    // spam: a filled hidden field or a form sent within 3 seconds of loading gets a quiet "ok" and is dropped
    if (P("website", 200) != "" || (long.TryParse(P("stamp", 20), out var st) && DateTimeOffset.UtcNow.ToUnixTimeSeconds() - st < 3))
        return Results.Ok(new { message = "sent" });
    if (newV == "" || src == "") return Results.BadRequest(new { message = "Please fill in what it should be and the source." });
    if (email != "" && !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        return Results.BadRequest(new { message = "That email address doesn't look right." });
    var ip = ctx.Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim();
    if (ip == "") ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "?";
    var hits = corrHits.GetOrAdd(ip, _ => new List<DateTime>());
    lock (hits)
    {
        hits.RemoveAll(t => t < DateTime.UtcNow.AddHours(-1));
        if (hits.Count >= 5) return Results.Json(new { message = "Too many reports from this connection - please try again in an hour." }, statusCode: 429);
        hits.Add(DateTime.UtcNow);
    }
    var link = pn != "" ? $"https://mollyconnector.com/connector/{Uri.EscapeDataString(pn).Replace("%2F", "/")}" : "(general report)";
    var text = $"Molly Connector correction report\n\nPart number:  {(pn == "" ? "(none)" : pn)}\nPage:         {link}\nWhat's wrong: {field}\n\n" +
               $"The site says:\n{(oldV == "" ? "(not given)" : oldV)}\n\nIt should be:\n{newV}\n\nSource:\n{src}\n\nNotes:\n{(notes == "" ? "(none)" : notes)}\n\n" +
               $"Reply to: {(email == "" ? "(no email given)" : email)}\nSubmitted: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC";
    try
    {
        await mailer.SendAsync($"[Molly Connector] Correction: {(pn == "" ? "general" : pn)} - {field}", text, email == "" ? null : email);
        return Results.Ok(new { message = "sent" });
    }
    catch (Exception ex)
    {
        // last resort: the report is in the Railway log
        Console.WriteLine($"CORRECTION NOT SENT ({ex.Message})\n{text}");
        return Results.Json(new { message = "The report could not be sent right now. Please try again later." }, statusCode: 503);
    }
});

// ── Extended reference API endpoints ──────────────────────────────────────────
app.MapGet("/api/reference/glossary",         (ConnectorService svc) => svc.GetGlossary());
app.MapGet("/api/reference/wire-contact",     (ConnectorService svc) => svc.GetWireContactChart());
app.MapGet("/api/reference/finish-codes",     (ConnectorService svc) => svc.GetFinishCodes());
app.MapGet("/api/reference/backshells",       (ConnectorService svc) => svc.GetBackshells());
app.MapGet("/api/reference/wire-colors",      (ConnectorService svc) => svc.GetWireColors());
app.MapGet("/api/reference/heat-shrink",      (ConnectorService svc) => svc.GetHeatShrink());
app.MapGet("/api/reference/crimp-inspection", (ConnectorService svc) => svc.GetCrimpInspection());
app.MapGet("/api/reference/solder", (ConnectorService svc) => svc.GetSolderStandards());
app.MapGet("/api/reference/esd", (ConnectorService svc) => svc.GetEsdReference());
app.MapGet("/api/reference/harness", (ConnectorService svc) => svc.GetHarnessStandards());

// ── Sitemaps ──────────────────────────────────────────────────────────────────
// Built once per deploy and cached in memory (the data is read-only), answer GET and HEAD,
// gzip via UseResponseCompression. lastmod = database file date, so it only moves when data changes.
const string SiteUrl = "https://mollyconnector.com";
const int SitemapChunk = 45000;                        // under Google's 50,000-URL / 50 MB limits
var sitemapDate  = File.GetLastWriteTimeUtc(dbPath).ToString("yyyy-MM-dd");
var sitemapCache = new System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<string>>();
string[] getHead = { "GET", "HEAD" };
IResult Xml(string key, Func<string> build) =>
    Results.Content(sitemapCache.GetOrAdd(key, _ => new Lazy<string>(build)).Value, "application/xml; charset=utf-8");
const string Head = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>";
const string Ns   = "xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"";

app.MapMethods("/sitemap.xml", getHead, (ConnectorService svc) => Xml("index", () =>
{
    var chunks = (int)Math.Ceiling(svc.GetConnectorCount() / (double)SitemapChunk);
    var sb = new System.Text.StringBuilder(Head).Append($"<sitemapindex {Ns}>");
    sb.Append($"<sitemap><loc>{SiteUrl}/sitemap-pages.xml</loc><lastmod>{sitemapDate}</lastmod></sitemap>");
    sb.Append($"<sitemap><loc>{SiteUrl}/sitemap-sheets.xml</loc><lastmod>{sitemapDate}</lastmod></sitemap>");
    sb.Append($"<sitemap><loc>{SiteUrl}/sitemap-contacts.xml</loc><lastmod>{sitemapDate}</lastmod></sitemap>");
    for (int i = 0; i < chunks; i++)
        sb.Append($"<sitemap><loc>{SiteUrl}/sitemap-connectors-{i}.xml</loc><lastmod>{sitemapDate}</lastmod></sitemap>");
    return sb.Append("</sitemapindex>").ToString();
}));

app.MapMethods("/sitemap-pages.xml", getHead, () => Xml("pages", () =>
{
    // (the old version had 15 paths and 14 priorities and threw - this file returned 500. Google ignores priority anyway.)
    string[] paths = { "/", "/decode", "/guides", "/d38999", "/dsub", "/samtec-minimate", "/molex", "/builder", "/fai", "/contacts", "/reference", "/backshells", "/crimp-tools", "/prefix-guide", "/sources", "/sheet", "/donate" };
    var sb = new System.Text.StringBuilder(Head).Append($"<urlset {Ns}>");
    foreach (var path in paths)
        sb.Append($"<url><loc>{SiteUrl}{path}</loc><lastmod>{sitemapDate}</lastmod></url>");
    return sb.Append("</urlset>").ToString();
}));

app.MapMethods("/sitemap-sheets.xml", getHead, (ConnectorService svc) => Xml("sheets", () =>
{
    var sb = new System.Text.StringBuilder(Head).Append($"<urlset {Ns}>");
    foreach (var s in svc.GetSheets())
        sb.Append($"<url><loc>{SiteUrl}/sheet/{Uri.EscapeDataString(s.Prefix).Replace("%2F", "/")}</loc><lastmod>{sitemapDate}</lastmod></url>");
    return sb.Append("</urlset>").ToString();
}));

app.MapMethods("/sitemap-contacts.xml", getHead, (ConnectorService svc) => Xml("contacts", () =>
{
    var sb = new System.Text.StringBuilder(Head).Append($"<urlset {Ns}>");
    foreach (var pn in svc.GetContactPartNumbers())
        sb.Append($"<url><loc>{SiteUrl}/contact/{Uri.EscapeDataString(pn).Replace("%2F", "/")}</loc></url>");
    return sb.Append("</urlset>").ToString();
}));

app.MapMethods("/sitemap-connectors-{chunk:int}.xml", getHead, (int chunk, ConnectorService svc) =>
{
    if (chunk < 0 || chunk * SitemapChunk >= svc.GetConnectorCount()) return Results.NotFound();
    return Xml($"c{chunk}", () =>
    {
        var sb = new System.Text.StringBuilder(Head).Append($"<urlset {Ns}>");
        foreach (var pn in svc.GetPartNumbersForSitemap(chunk * SitemapChunk, SitemapChunk))
            if (ConnectorService.UnpaddedTwin(pn) == null)   // zero-padded D38999 spellings point their canonical at the twin
            sb.Append($"<url><loc>{SiteUrl}/connector/{Uri.EscapeDataString(pn).Replace("%2F", "/")}</loc></url>");  // no lastmod: there is no per-row date, and the file date changed every row on every deploy
        return sb.Append("</urlset>").ToString();
    });
});

app.Run();
