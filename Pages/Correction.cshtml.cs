using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

// /correction?pn=MS27467T11B35P - report a data error or a document discrepancy
public class CorrectionPageModel : PageModel
{
    private readonly ConnectorService _svc;
    public CorrectionPageModel(ConnectorService svc) => _svc = svc;
    public string Pn { get; private set; } = "";
    public string Field { get; private set; } = "";
    public string? Summary { get; private set; }
    public string? HiddenReason { get; private set; }
    public long Stamp { get; private set; }

    public void OnGet()
    {
        Pn = Request.Query["pn"].ToString().Trim();
        Field = Request.Query["field"].ToString().Trim();
        Stamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Pn == "") return;
        var c = _svc.GetConnectorBasic(Pn) ?? _svc.GetConnectorBasic(Pn.ToUpperInvariant());
        if (c != null) { Pn = c.PartNumber; Summary = $"{c.Spec} {c.Series} · {c.ShellStyle} · {c.ContactCount} × size {c.ContactSize} · insert {c.InsertArrangement}"; return; }
        var h = _svc.GetHidden(Pn.ToUpperInvariant());
        if (h != null) { Pn = h.PartNumber; HiddenReason = h.Reason; if (Field == "") Field = "hidden"; }
    }
}
