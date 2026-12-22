using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class CrimpToolsModel : PageModel
{
    private readonly ConnectorService _svc;
    public CrimpToolsModel(ConnectorService svc) => _svc = svc;
    public List<dynamic> Tools { get; private set; } = new();
    public List<dynamic> Insertion { get; private set; } = new();
    public string SheetName(string sheet)
    {
        var kinds = Tools.Where(t => ((string)t.mil_pn).StartsWith(sheet + "-")).Select(t => (string)t.kind).Distinct().ToList();
        return kinds.Count <= 3 ? string.Join(", ", kinds) : string.Join(", ", kinds.Take(3)) + ", ...";
    }
    public void OnGet() { Insertion = _svc.GetM81969Tools(); Tools = _svc.GetM22520Tools()
        .OrderBy(t => int.Parse(((string)t.mil_pn).Split('/')[1].Split('-')[0]))
        .ThenBy(t => int.Parse(((string)t.mil_pn).Split('-')[1])).ToList(); }
}
