using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

/// <summary>One server-rendered page per contact (/contact/M39029/57-354) so search engines can index strip lengths and tooling.</summary>
public class ContactPageModel : PageModel
{
    private readonly ConnectorService _svc;
    public ContactPageModel(ConnectorService svc) => _svc = svc;

    public dynamic? Contact { get; private set; }
    public List<dynamic> Connectors { get; private set; } = new();
    public List<dynamic> Equivalents { get; private set; } = new();
    public List<dynamic> ToolingRefs { get; private set; } = new();
    public int ConnectorTotal { get; private set; }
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
}
