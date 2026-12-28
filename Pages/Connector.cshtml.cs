using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class ConnectorPageModel : PageModel
{
    private readonly ConnectorService _svc;

    public ConnectorPageModel(ConnectorService svc) => _svc = svc;

    public dynamic? Connector { get; private set; }
    public IEnumerable<dynamic>? Mates { get; private set; }
    public dynamic? Tooling { get; private set; }
    public List<ConnectorDB.Models.ContactTooling> ToolingOptions { get; private set; } = new();
    public string? ToolingFamily { get; private set; }
    public string RequestedPN { get; private set; } = "";
    public List<(string Pn, string Maker, string Source)> Equivalents { get; private set; } = new();
    public List<ConnectorDB.Models.SeriesEquivalent> SeriesEquivalents { get; private set; } = new();
    public string FromPN { get; private set; } = "";
    public List<ConnectorService.QualifiedSource> QualifiedSources { get; private set; } = new();
    public List<ConnectorService.NsnRow> Nsns { get; private set; } = new();
    public bool QplCovered { get; private set; }
    public (string Name, string Source)? Qpl { get; private set; }
    public List<dynamic> Backshells { get; private set; } = new();
    public ConnectorService.HiddenPart? Hidden { get; private set; }
    public string? SheetPrefix { get; private set; }
    public string? CanonicalTwin { get; private set; }

    public IActionResult OnGet(string partNumber)
    {
        // Decode URL-encoded slashes
        RequestedPN = Uri.UnescapeDataString(partNumber ?? "");

        var result = _svc.GetConnectorDetail(RequestedPN);
        if (result is null)
        {
            // Old one-digit shell 8 spelling of M83723 Series III (M83723/71A8026) -> two-digit form (M83723/71A0802N per QPL-83723)
            var m83 = System.Text.RegularExpressions.Regex.Match(RequestedPN, @"^(M83723/\d\d[A-Z])8(\d\d[A-Z0-9])$");
            if (m83.Success && _svc.GetConnectorBasic(m83.Groups[1].Value + "08" + m83.Groups[2].Value) != null)
                return RedirectPermanent("/connector/" + (m83.Groups[1].Value + "08" + m83.Groups[2].Value));
            // A Souriau 8D number goes to its MIL-DTL-38999 equivalent (per the 8D catalog)
            var (mil, _) = CrossReference.ToMil(RequestedPN);
            if (mil != null && _svc.GetConnectorBasic(mil) != null)
                return Redirect("/connector/" + Uri.EscapeDataString(mil).Replace("%2F", "/") + "?from=" + Uri.EscapeDataString(RequestedPN));
            // A part number that was built once and then hidden with a reason: say why (410 Gone), instead of a bare 404
            Hidden = _svc.GetHidden(RequestedPN.ToUpperInvariant()) ?? _svc.GetHidden(RequestedPN);
            if (Hidden?.Prefix != null && _svc.GetSheets().Any(s => s.Prefix == Hidden.Prefix)) SheetPrefix = Hidden.Prefix;
            Response.StatusCode = Hidden != null ? 410 : 404;
            return Page();
        }

        Connector   = result.connector;
        Mates       = result.mates as IEnumerable<dynamic>;
        Tooling     = result.tooling;
        ToolingOptions = result.toolingOptions;
        ToolingFamily = result.toolingFamily;
        Equivalents = result.equivalents;
        SeriesEquivalents = result.seriesEquivalents;
        FromPN      = Request.Query["from"].ToString();
        Qpl = ConnectorDB.Services.ConnectorService.QplFor((string)Connector!.partNumber);
        Nsns = _svc.GetNsns((string)Connector!.partNumber);
        QplCovered  = Qpl != null;
        Backshells = _svc.GetBackshellsFor((string)Connector!.partNumber, (string?)Connector.spec, (string?)Connector.series);
        if (QplCovered) QualifiedSources = _svc.GetQualifiedSources((string)Connector!.partNumber);
        var twin = ConnectorService.UnpaddedTwin((string)Connector!.partNumber);
        if (twin != null && _svc.GetConnectorBasic(twin) != null) CanonicalTwin = twin;
        var pre = (string?)Connector!.prefix;
        if (pre != null && _svc.GetSheets().Any(s => s.Prefix == pre)) SheetPrefix = pre;
        return Page();
    }
}
