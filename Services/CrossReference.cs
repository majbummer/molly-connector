using System.Text.RegularExpressions;

namespace ConnectorDB.Services;

/// <summary>
/// Manufacturer part number <-> MIL part number translation, built only from catalogs that print both systems.
/// Souriau 8D <-> MIL-DTL-38999 Series III: Eaton Souriau 8D series catalog, "Part numbers" pages
/// (aluminum p.18, composite p.31-32, stainless p.37-38) and the contact layout matrix (p.15-17).
/// </summary>
public static class CrossReference
{
    public const string SouriauSource = "Eaton Souriau 8D catalog: 8D and MIL-DTL-38999 part number pages and layout matrix";

    // Layouts the 8D catalog marks "Q" (qualified) in its MIL-DTL-38999 column
    private static readonly HashSet<string> MilLayouts = new()
    {
        "09-35","09-98","11-02","11-04","11-05","11-35","11-98","11-99","13-04","13-08","13-35","13-98","15-05","15-15",
        "15-18","15-19","15-35","15-97","17-02","17-06","17-08","17-26","17-35","17-99","19-11","19-18","19-28","19-32",
        "19-35","21-11","21-16","21-35","21-39","21-41","21-75","23-21","23-32","23-35","23-53","23-55","25-04","25-07",
        "25-08","25-11","25-19","25-20","25-24","25-29","25-35","25-37","25-43","25-46","25-61","25-90"
    };
    private const string Letters = "ABCDEFGHJ";
    private static readonly int[] Shells = { 9, 11, 13, 15, 17, 19, 21, 23, 25 };

    // 8D shell style <-> D38999 slash sheet
    private static readonly Dictionary<string, string> StyleToSheet = new() { ["0"] = "20", ["7"] = "24", ["5"] = "26" };
    private static readonly Dictionary<string, string> SheetToStyle = new() { ["20"] = "0", ["24"] = "7", ["26"] = "5" };

    public record Plating(string Material, string Desc, bool HasMil);
    public static readonly Dictionary<string, Plating> Platings = new()
    {
        ["W"] = new("Aluminum", "Olive drab cadmium", true),
        ["F"] = new("Aluminum", "Nickel", true),
        ["Z"] = new("Aluminum", "Black zinc nickel", true),
        ["SZ"] = new("Aluminum", "Gray tin-zinc (black coupling nut on plug)", false),
        ["J"] = new("Composite", "Olive drab cadmium", true),
        ["M"] = new("Composite", "Nickel", true),
        ["X"] = new("Composite", "Without plating", false),
        ["K"] = new("Stainless steel", "Passivated", true),
        ["S"] = new("Stainless steel", "Nickel", true),
    };

    public static readonly Regex Souriau8D = new(
        @"^8D([0157])([-LCSWTP])(\d{2})(SZ|[WFZJMXKS])(\d{2}|[0-9]{2}N\d{2}|H\d)([PSABHJ])([NABCDETV])(.*)$");

    public record Translation(string? MilPn, string? WhyNot);

    /// <summary>8D part number -> MIL-DTL-38999 Series III part number, or the reason there is none.</summary>
    public static Translation FromSouriau(string pn)
    {
        var m = Souriau8D.Match(pn.Replace(" ", ""));
        if (!m.Success) return new(null, "not a Souriau 8D part number");
        string style = m.Groups[1].Value, type = m.Groups[2].Value, shell = m.Groups[3].Value, pl = m.Groups[4].Value,
               lay = m.Groups[5].Value, ct = m.Groups[6].Value, ori = m.Groups[7].Value, tail = m.Groups[8].Value;
        if (!StyleToSheet.TryGetValue(style, out var sheet)) return new(null, "shell style 1 (in-line receptacle) has no MIL-DTL-38999 equivalent");
        if (type != "-") return new(null, $"type {type} (PC tail, wire wrap or solder cup receptacle) has no MIL-DTL-38999 equivalent in the catalog");
        if (!Platings.TryGetValue(pl, out var plat) || !plat.HasMil) return new(null, $"plating {pl} has no MIL-DTL-38999 class");
        if (plat.Material == "Composite" && sheet == "24") return new(null, "the catalog lists no composite jam nut receptacle for MIL-DTL-38999");
        if (ori is "T" or "V") return new(null, $"orientation {ori} (230 V qualified) has no MIL-DTL-38999 equivalent");
        int idx = Array.IndexOf(Shells, int.Parse(shell));
        if (idx < 0) return new(null, $"shell {shell} is not a Series III shell size");
        if (!MilLayouts.Contains($"{shell}-{lay}")) return new(null, $"layout {shell}-{lay} is a Souriau layout, not MIL-DTL-38999 qualified");
        if (tail != "" && tail != "L") return new(null, $"suffix {tail} (special custom / specification option) has no MIL-DTL-38999 equivalent");
        return new($"D38999/{sheet}{pl}{Letters[idx]}{lay}{ct}{ori}", null);
    }

    private static readonly Regex D38999III = new(@"^D38999/(20|24|26)([WFZJMKSTL])([A-J])(\d{2})([PSABHJ])([NA-E])$");

    /// <summary>Commercial equivalents of a MIL part number, each with its source.</summary>
    public static List<(string Pn, string Maker, string Source)> Equivalents(string milPn)
    {
        var list = new List<(string, string, string)>();
        var m = D38999III.Match(milPn);
        if (m.Success)
        {
            string sheet = m.Groups[1].Value, cls = m.Groups[2].Value, shellL = m.Groups[3].Value, lay = m.Groups[4].Value,
                   ct = m.Groups[5].Value, key = m.Groups[6].Value;
            var shell = Shells[Letters.IndexOf(shellL[0])].ToString("00");
            var mat = Platings.TryGetValue(cls, out var pc) && pc.HasMil ? pc.Material : null;
            bool ok = mat != null && MilLayouts.Contains($"{shell}-{lay}")
                      && !(mat == "Composite" && sheet == "24")
                      && !(ct is "H" or "J" && mat != "Composite");      // 1500-cycle contacts are listed for composite only
            if (ok) list.Add(($"8D{SheetToStyle[sheet]}-{shell}{cls}{lay}{ct}{key}", "Souriau (Eaton)", SouriauSource));
            var amph = AmphenolFromMil(sheet, cls, shell, lay, ct, key);
            if (amph != null) list.Add((amph, "Amphenol Aerospace", AmphenolSource));
        }
        return list;
    }


    // ---------------- Amphenol Aerospace TV (Series III) <-> D38999 ----------------
    // Amphenol Aerospace "MIL-DTL-38999 Connectors" catalog (8-26): How to Order (Military) p.43, How to Order (Commercial) p.45-46,
    // and the product pages that pair D38999/20 with TVP00/TVPS00/CTVP00/CTVPS00, /24 with TV07/TVS07/CTV07/CTVS07, /26 with TV06/TVS06/CTV06/CTVS06.
    // The catalog does NOT pair finish codes one to one; the pairs below match the catalog's own descriptions (finish, material, rating).
    public const string AmphenolSource = "Amphenol Aerospace MIL-DTL-38999 catalog: military/commercial product pages (shell style stated); finish matched by catalog description";

    public static readonly Regex AmphenolTV = new(
        @"^(C?)TV(P?)(S?)(00|07|06)(RKN|RGW|RGF|DSN|DSK|RW|DT|DZ|DW|RF|RB|DS|DB|RK|RS|RL)-?(\d{1,2})-(\d{1,3})([PSHJX])([A-E])?(-?LC)?$");

    public static readonly Dictionary<string, string> AmphenolFinish = new()
    {
        ["RW"] = "Olive drab cadmium, 500 h salt spray", ["RGW"] = "Olive drab cadmium with ground plane",
        ["DT"] = "Durmalon (nickel-PTFE), 500 h salt spray", ["DZ"] = "Black zinc (nickel), 500 h salt spray",
        ["DW"] = "Corrosion resistant olive drab cadmium, 1000 h salt spray", ["RF"] = "Electroless nickel, 48 h salt spray",
        ["RGF"] = "Electroless nickel with ground plane", ["RB"] = "Marine bronze, 2000 h salt spray",
        ["DS"] = "AP-93 tri-nickel alloy, 1000 h salt spray", ["DB"] = "Black electroless nickel, 100 h salt spray",
        ["RK"] = "Stainless steel, passivated (firewall)", ["RKN"] = "Stainless steel, passivated (non-firewall)",
        ["RS"] = "Stainless steel, nickel plated (firewall)", ["RL"] = "Stainless steel, nickel plated (non-firewall)",
        ["DSN"] = "Stainless steel, AP-93 tri-nickel (non-firewall)", ["DSK"] = "Stainless steel, AP-93 tri-nickel (firewall)",
    };

    // (composite C, 200-degree S, finish) -> D38999 class, matched by description
    private static readonly Dictionary<(string, string, string), string> AmphToMilClass = new()
    {
        [("", "", "RW")] = "W", [("", "", "DT")] = "T", [("", "", "DZ")] = "Z",
        [("", "S", "RF")] = "F", [("", "S", "RK")] = "K", [("", "S", "RS")] = "S", [("", "S", "RL")] = "L",
        [("C", "", "RW")] = "J", [("C", "S", "RF")] = "M",
    };
    private static readonly Dictionary<string, string> AmphStyleToSheet = new() { ["00"] = "20", ["07"] = "24", ["06"] = "26" };

    public static Translation FromAmphenol(string pn)
    {
        var m = AmphenolTV.Match(pn.Replace(" ", ""));
        if (!m.Success) return new(null, "not an Amphenol TV part number");
        string c = m.Groups[1].Value, p = m.Groups[2].Value, s = m.Groups[3].Value, style = m.Groups[4].Value, fin = m.Groups[5].Value,
               shell = m.Groups[6].Value, lay = m.Groups[7].Value, ct = m.Groups[8].Value, key = m.Groups[9].Value, lc = m.Groups[10].Value;
        if (style == "00" && p != "P") return new(null, "the catalog pairs D38999/20 with TVP00 / TVPS00 / CTVP00 / CTVPS00 (P = panel mounted)");
        if (style != "00" && p == "P") return new(null, "P (panel mounted) is used with shell style 00 only");
        if (!AmphToMilClass.TryGetValue((c, s, fin), out var cls))
            return new(null, AmphToMilClass.ContainsKey((c, s == "S" ? "" : "S", fin))
                ? $"finish {fin} is listed in the catalog as a {(s == "S" ? "175" : "200")} C finish ({c}TV{(s == "S" ? "" : "S")}...), not with {c}TV{s}"
                : $"{(c == "C" ? "composite " : "")}{(s == "S" ? "200 C " : "")}finish {fin} has no matching D38999 class in the catalog descriptions");
        if (ct == "X") return new(null, "X (eyelet contacts) is for hermetic connectors only");
        int idx = Array.IndexOf(Shells, int.Parse(shell));
        if (idx < 0) return new(null, $"shell {shell} is not a Series III shell size");
        var milCt = lc != "" ? (ct == "P" ? "A" : ct == "S" ? "B" : null) : ct;
        if (milCt == null) return new(null, "LC (less contacts) is listed with P and S contacts only");
        return new($"D38999/{AmphStyleToSheet[style]}{cls}{Letters[idx]}{int.Parse(lay):00}{milCt}{(key == "" ? "N" : key)}", null);
    }

    private static string? AmphenolFromMil(string sheet, string cls, string shell, string lay, string ct, string key)
    {
        if (ct is not ("P" or "S" or "H" or "J")) return null;
        var hit = AmphToMilClass.FirstOrDefault(kv => kv.Value == cls);
        if (hit.Value == null) return null;
        var (c, s, fin) = hit.Key;
        var style = sheet switch { "20" => "P00", "24" => "07", _ => "06" };
        return $"{c}TV{(style == "P00" ? "P" + s + "00" : s + style)}{fin}-{int.Parse(shell)}-{int.Parse(lay)}{ct}{(key == "N" ? "" : key)}";
    }

    /// <summary>Any supported manufacturer part number -> MIL part number, with the source name for display.</summary>
    public static (string? MilPn, string Source) ToMil(string pn)
    {
        var u = pn.ToUpperInvariant().Replace(" ", "");
        var s = FromSouriau(u); if (s.MilPn != null) return (s.MilPn, "the Souriau 8D catalog");
        var a = FromAmphenol(u); if (a.MilPn != null) return (a.MilPn, "the Amphenol Aerospace 38999 catalog (finish matched by description)");
        return (null, "");
    }

    // BACC63 (Boeing) as printed in the Souriau 8D catalog (BACC63CT 13 - 98 P N H) and the Amphenol Aerospace 38999 catalog p.48
    public static readonly Regex Bacc63 = new(@"^BACC63(CT|CU|DB|DC)(\d{2})(-|G|D|C)?-?(\d{2})([PS])([NA-E])(H)?$");
    public static readonly Dictionary<string, string> BaccFamilies = new()
    {
        ["CT"] = "Composite plug (Souriau 8D5 composite)",
        ["CU"] = "Composite square flange receptacle (Souriau 8D0 composite)",
        ["DB"] = "Stainless steel plug (Souriau 8D5 stainless)",
        ["DC"] = "Stainless steel square flange receptacle (Souriau 8D0 stainless)",
    };
}
