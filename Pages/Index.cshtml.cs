using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class IndexModel : PageModel
{
    private readonly ConnectorService _svc;
    public IndexModel(ConnectorService svc) => _svc = svc;
    public string? Canonical { get; private set; }
    public string? Robots { get; private set; }

    // /?pn=X is the interactive search showing part X. Its canonical is /connector/X when X is in the database
    // (that page has the same content as plain HTML); for a part that is not there, the page is noindex.
    public void OnGet()
    {
        var pn = Request.Query["pn"].ToString().Trim();
        if (pn == "") return;
        var c = _svc.GetConnectorBasic(pn) ?? _svc.GetConnectorBasic(pn.ToUpperInvariant());
        if (c != null) Canonical = "/connector/" + System.Uri.EscapeDataString(ConnectorService.UnpaddedTwin(c.PartNumber) ?? c.PartNumber).Replace("%2F", "/");
        else Robots = "noindex, follow";
    }
}
