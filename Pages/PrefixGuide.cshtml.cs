using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class PrefixGuideModel : PageModel
{
    private readonly ConnectorService _svc;
    public PrefixGuideModel(ConnectorService svc) => _svc = svc;
    public List<ConnectorService.PrefixGuideRow> Rows { get; private set; } = new();
    public void OnGet() => Rows = _svc.GetPrefixGuide();
}
