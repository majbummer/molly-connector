using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class MolexModel : PageModel
{
    private readonly ConnectorService _svc;
    public MolexModel(ConnectorService svc) => _svc = svc;

    public List<dynamic> MiniFit { get; private set; } = new();

    public void OnGet()
    {
        try { MiniFit = _svc.GetSpecRows("Molex Mini-Fit Jr."); }
        catch { MiniFit = new(); }
    }
}
