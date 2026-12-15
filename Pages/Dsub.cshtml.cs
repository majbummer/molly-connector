using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class DsubModel : PageModel
{
    private readonly ConnectorService _svc;
    public DsubModel(ConnectorService svc) => _svc = svc;

    public List<dynamic> Dash { get; private set; } = new();

    public void OnGet()
    {
        try { Dash = _svc.GetM24308DashTable().ToList(); }
        catch { Dash = new(); } // page still renders if the DB is unavailable
    }
}
