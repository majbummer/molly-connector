using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

// /sheet            -> list of MIL/AS sheets with 20+ parts
// /sheet/{prefix}   -> one sheet: summary, QPL sources, mating sheets, every shell/insert arrangement linked to a part
public class SheetPageModel : PageModel
{
    private readonly ConnectorService _svc;
    public SheetPageModel(ConnectorService svc) => _svc = svc;
    public ConnectorService.SheetDetail? Detail { get; private set; }
    public List<ConnectorService.SheetInfo> Sheets { get; private set; } = new();
    public HashSet<string> SheetSet { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsIndex { get; private set; }
    public string Requested { get; private set; } = "";

    public IActionResult OnGet(string? prefix)
    {
        Requested = Uri.UnescapeDataString(prefix ?? "").Trim().TrimEnd('/');
        Sheets = _svc.GetSheets();
        SheetSet = new(Sheets.Select(s => s.Prefix), StringComparer.OrdinalIgnoreCase);
        if (Requested == "") { IsIndex = true; return Page(); }
        Detail = _svc.GetSheet(Requested);
        if (Detail == null) { Response.StatusCode = 404; return Page(); }
        if (Detail.Info.Prefix != Requested) return RedirectPermanent(Url(Detail.Info.Prefix));
        return Page();
    }
    public static string Url(string prefix) => "/sheet/" + Uri.EscapeDataString(prefix).Replace("%2F", "/");
    public static string PartUrl(string pn) => "/connector/" + Uri.EscapeDataString(pn).Replace("%2F", "/");
}
