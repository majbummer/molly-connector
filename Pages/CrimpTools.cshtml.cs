using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class CrimpToolsModel : PageModel
{
    private readonly ConnectorService _svc;
    public CrimpToolsModel(ConnectorService svc) => _svc = svc;
    public List<dynamic> Tools { get; private set; } = new();
    public List<dynamic> Insertion { get; private set; } = new();
    public record InsRow(string mil_pn, string maker_pn, string supplier, string? tool_type, string? note);
    public List<InsRow> InsertionQpd { get; private set; } = new();
    public ILookup<string, dynamic> Q22520 { get; private set; } = Enumerable.Empty<dynamic>().ToLookup(x => "", x => x);
    public List<string> Qpd22520NotListed { get; private set; } = new();
    public ILookup<string, dynamic> Astro { get; private set; } = Enumerable.Empty<dynamic>().ToLookup(x => "", x => x);
    public ILookup<string, dynamic> Flis { get; private set; } = Enumerable.Empty<dynamic>().ToLookup(x => "", x => x);
    public ILookup<string, dynamic> DocNsn { get; private set; } = Enumerable.Empty<dynamic>().ToLookup(x => "", x => x);
    public string SheetName(string sheet)
    {
        var kinds = Tools.Where(t => ((string)t.mil_pn).StartsWith(sheet + "-")).Select(t => (string)t.kind).Distinct().ToList();
        return kinds.Count <= 3 ? string.Join(", ", kinds) : string.Join(", ", kinds.Take(3)) + ", ...";
    }
    private static (int, int) Ord(string pn) { var m = System.Text.RegularExpressions.Regex.Match(pn, @"/(\d+)-(\d+)"); return m.Success ? (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)) : (999, 0); }
    public void OnGet()
    {
        Insertion = _svc.GetM81969Tools();
        Tools = _svc.GetM22520Tools().OrderBy(t => Ord((string)t.mil_pn)).ToList();
        Astro = _svc.GetAstroTools().ToLookup(a => (string)a.mil_pn, a => a);
        Flis = _svc.GetFlisNsn().ToLookup(a => (string)a.mil_pn, a => a);
        DocNsn = _svc.GetFlisDocNsn().ToLookup(a => (string)a.mil_pn, a => a);
        var q22 = _svc.GetQpdListings("QPL-AS22520");
        Q22520 = q22.ToLookup(r => (string)r.gov_pn, r => r);
        var ours = Tools.Select(t => (string)t.mil_pn).ToHashSet();
        Qpd22520NotListed = q22.Select(r => (string)r.gov_pn).Distinct().Where(p => !ours.Contains(p)).OrderBy(Ord).ToList();
        var q81 = _svc.GetQpdListings("QPL-AS81969");
        if (q81.Count == 0) return;
        var type = Insertion.GroupBy(t => (string)t.mil_pn).ToDictionary(g => g.Key, g => (string?)g.First().tool_type);
        var pdfKeys = Insertion.Select(t => ((string)t.mil_pn, ConnectorService.PnKey((string)t.maker_pn))).ToHashSet();
        InsertionQpd = q81.Select(r => new InsRow((string)r.gov_pn, (string)r.mfr_pn, ConnectorService.QpdMaker(r), type.GetValueOrDefault((string)r.gov_pn),
                              pdfKeys.Contains(((string)r.gov_pn, ConnectorService.PnKey((string)r.mfr_pn))) ? null : "not on QPL-81969-16 (Jun 2026)"))
                          .OrderBy(r => Ord(r.mil_pn)).ThenBy(r => r.supplier).ToList();
    }
}
