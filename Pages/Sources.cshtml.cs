using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class SourcesModel : PageModel
{
    private readonly ConnectorService _svc;
    public SourcesModel(ConnectorService svc) => _svc = svc;
    public ConnectorService.SourceStats Stats { get; private set; } = new();
    public void OnGet() => Stats = _svc.GetSourceStats();
}
