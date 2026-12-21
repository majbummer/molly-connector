using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class BuilderModel : PageModel
{
    private readonly ConnectorService _svc;
    public BuilderModel(ConnectorService svc) => _svc = svc;
    private static List<ConnectorService.MolexRow>? _molex;
    public List<ConnectorService.MolexRow> MolexRows { get; private set; } = new();
    public void OnGet() { try { MolexRows = _molex ??= _svc.GetMolexRows(); } catch { MolexRows = new(); } }
}
