using ConnectorDB.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ConnectorDB.Pages;

public class ContactsModel : PageModel
{
    private readonly ConnectorService _svc;
    public ContactsModel(ConnectorService svc) => _svc = svc;

    // The data is read-only for the life of a deploy, so the list (with its connector counts) is built once.
    private static List<dynamic>? _cache;
    public List<dynamic> Contacts { get; private set; } = new();

    public Microsoft.AspNetCore.Mvc.IActionResult OnGet()
    {
        // Old links (/contacts?pn=...) go to the contact's own page
        var pn = Request.Query["pn"].ToString();
        if (pn != "") return RedirectPermanent(ContactPageModel.Url(pn));
        Contacts = _cache ??= _svc.GetAllContacts().ToList();
        return Page();
    }

    public static readonly Dictionary<string, string> SizeColors = new()
    {
        ["8"] = "#f55f5f", ["12"] = "#f5883a", ["16"] = "#f5a623", ["20"] = "#2dd67a", ["22D"] = "#4eb4f5", ["22E"] = "#4eb4f5",
        ["22M"] = "#b87af5", ["23"] = "#56d6c8", ["20 (D-Sub)"] = "#e0a0f5"
    };
}
