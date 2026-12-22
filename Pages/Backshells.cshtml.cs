using Microsoft.AspNetCore.Mvc.RazorPages;
using ConnectorDB.Services;

namespace ConnectorDB.Pages;

public class BackshellsModel : PageModel
{
    private readonly ConnectorService _svc;
    public BackshellsModel(ConnectorService svc) => _svc = svc;
    public List<dynamic> Sheets { get; private set; } = new();
    private static readonly string[] Ord = { "MIL-DTL-38999 Series III", "MIL-DTL-38999 Series I", "MIL-DTL-5015 (AS50151) /", "MIL-DTL-26482 Series 1", "MIL-DTL-5015 (MS", "MIL-DTL-22992", "MIL-DTL-24308", "MIL-DTL-83733", "MIL-DTL-27599", "MIL-DTL-38999" };
    public int Order(string fits) { for (int i = 0; i < Ord.Length; i++) if (fits.StartsWith(Ord[i])) return i; return 99; }
    private ILookup<long, dynamic> _makers = Enumerable.Empty<dynamic>().ToLookup(x => 0L);
    public IEnumerable<dynamic> Makers(int slash) => _makers[slash];
    private ILookup<long, string> _qpl = Enumerable.Empty<string>().ToLookup(x => 0L);
    public IEnumerable<string> Qpl(int slash) => _qpl[slash].Distinct();
    public void OnGet()
    {
        Sheets = _svc.GetM85049Sheets();
        _makers = _svc.GetM85049Makers().ToLookup(m => (long)m.slash);
        _qpl = _svc.GetQpl85049().ToLookup(q => (long)q.sheet, q => (string)q.supplier);
    }
}
