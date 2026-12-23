using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

/// <summary>One server-rendered page per contact (/contact/M39029/57-354) so search engines can index strip lengths and tooling.</summary>
public class ContactPageModel : PageModel
{
    private readonly ConnectorService _svc;
    public List<(ConnectorService.NsnRow Nsn, List<ConnectorService.NsnRef> Refs)> Nsns { get; private set; } = new();
    public ContactPageModel(ConnectorService svc) => _svc = svc;

    public dynamic? Contact { get; private set; }
    public List<dynamic> Connectors { get; private set; } = new();
    public List<dynamic> Equivalents { get; private set; } = new();
    public List<dynamic> ToolingRefs { get; private set; } = new();
    public int ConnectorTotal { get; private set; }
    public List<ConnectorService.ContactQplSource> QplSources { get; private set; } = new();
    public bool QplNoSource { get; private set; }
    public string RequestedPN { get; private set; } = "";
    public string FromPN { get; private set; } = "";
    public string? FromMaker { get; private set; }
    public string? FromSource { get; private set; }

    public static string Url(string pn) => "/contact/" + Uri.EscapeDataString(pn).Replace("%2F", "/");

    public IActionResult OnGet(string partNumber)
    {
        RequestedPN = Uri.UnescapeDataString(partNumber ?? "").Trim();
        var r = _svc.GetContact(RequestedPN);
        if (r is null) { Response.StatusCode = 404; return Page(); }

        Contact = r.contact;
        string mil = Contact!.part_number;
        // Maker numbers (Glenair, Amphenol, TE...) and AS39029 spellings go to the one canonical MIL page
        if (!string.Equals(mil, RequestedPN, StringComparison.Ordinal))
            return RedirectPermanent(Url(mil) + (r.fromMaker != null ? "?from=" + Uri.EscapeDataString(RequestedPN) : ""));

        Connectors  = ((IEnumerable<dynamic>)r.connectors).ToList();
        Equivalents = r.equivalents;
        ToolingRefs = r.toolingRefs;
        QplSources = _svc.GetContactQplSources(mil);
        Nsns = _svc.GetNsns(mil).Select(n => (n, _svc.GetNsnRefs(n.Nsn))).ToList();
        QplNoSource = QplSources.Count == 0 && _svc.IsQpl39029NoSource(mil);
        ConnectorTotal = _svc.CountConnectorsForContact((string)Contact.contact_size, (string)Contact.contact_type);
        FromPN = Request.Query["from"].ToString();
        if (FromPN != "")
        {
            var mk = _svc.FindContactByMakerPn(FromPN.ToUpperInvariant());
            if (mk != null && mk.Value.Mil == mil) { FromMaker = mk.Value.Maker; FromSource = mk.Value.Source; }
            else FromPN = "";
        }
        return Page();
    }

    private Dictionary<string, dynamic>? _byDmc;
    private static string Enc(string s) => System.Net.WebUtility.HtmlEncode(s);
    private static string ToolUrl(string mil) => "/crimp-tools#" + mil.Replace("/", "-");
    /// <summary>DMC positioner text ("TH1A", "K13-1 / K40") with the M22520 number added under each known DMC part.</summary>
    public string ToolCell(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "";
        _byDmc ??= _svc.M22520ByDmc();
        var by = _byDmc;
        var mils = System.Text.RegularExpressions.Regex.Matches(v, @"[A-Z0-9][A-Z0-9-]*").Select(m => m.Value)
                   .Where(t => by.ContainsKey(t)).Select(t => (string)by[t].mil_pn).Distinct().ToList();
        return Enc(v) + (mils.Count == 0 ? "" : "<br><small>" + string.Join(", ", mils.Select(m => $"<a href=\"{ToolUrl(m)}\">{Enc(m)}</a>")) + "</small>");
    }
    /// <summary>M22520 number with its DMC part number added.</summary>
    public string MilToolCell(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "-";
        var s = System.Text.RegularExpressions.Regex.Replace(Enc(v), @"M22520/\d+-\d+", m =>
        {
            var t = _svc.GetM22520Tool(m.Value);
            return t == null ? m.Value : $"<a href=\"{ToolUrl(m.Value)}\">{m.Value}</a> (DMC {Enc((string)t.dmc_pn)})";
        });
        return System.Text.RegularExpressions.Regex.Replace(s, @"M81969/\d+-\d+M?", m =>
        {
            var t = _svc.GetM81969Tools(m.Value);
            return t.Count == 0 ? m.Value : $"<a href=\"/crimp-tools#{m.Value.Replace("/", "-")}\">{m.Value}</a> ({string.Join(", ", t.Select(x => Enc((string)x.maker_pn)))})";
        });
    }
}
