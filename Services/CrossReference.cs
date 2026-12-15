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

    private static readonly Regex D38999III = new(@"^D38999/(20|24|26)([WFZJMKS])([A-J])(\d{2})([PSABHJ])([NA-E])$");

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
            var mat = Platings[cls].Material;
            bool ok = MilLayouts.Contains($"{shell}-{lay}")
                      && !(mat == "Composite" && sheet == "24")
                      && !(ct is "H" or "J" && mat != "Composite");      // 1500-cycle contacts are listed for composite only
            if (ok) list.Add(($"8D{SheetToStyle[sheet]}-{shell}{cls}{lay}{ct}{key}", "Souriau (Eaton)", SouriauSource));
        }
        return list;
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
