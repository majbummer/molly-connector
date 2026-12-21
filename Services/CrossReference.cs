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
            if (cls is "F" or "G" or "W" && ct is "P" or "S")
                list.Add(($"KJB{sheet switch { "20" => "0", "24" => "7", _ => "6" }}T{int.Parse(shell)}{cls}{lay}{ct}{key}", "ITT Cannon", IttSource));
        }
        var jt = AmphenolJtFromMil(milPn);
        if (jt != null) list.Add((jt, "Amphenol Aerospace", AmphenolJtSource));
        var k5 = Regex.Match(milPn, @"^MS2426([456])R(\d{1,2}[BT]\d{1,2}[PS][N6-9Y])$");
        if (k5.Success) list.Add(($"AE66{k5.Groups[1].Value}R{k5.Groups[2].Value}", "Conesys / Aero-Electric", ConesysSource));
        var ae = ConesysFromMil(milPn);
        if (ae != null) list.Add((ae, "Conesys / Aero-Electric", ConesysSource));
        var dt = DeutschFromMil(milPn);
        if (dt != null) list.Add((dt, "TE DEUTSCH", dt.StartsWith("DIV") ? DeutschDivSource : dt.StartsWith("DJT") ? DeutschDjtSource : DeutschDtsSource));
        var mil = MilnecFromMil(milPn);
        if (mil != null) list.Add((mil, "Milnec", milPn.StartsWith("M83723") ? MilnecEvSource : milPn.StartsWith("AS95234") ? MilnecRsSource : MilnecSource));
        var s1 = MsSeriesI.Match(milPn);
        if (s1.Success)
        {
            var style = KjlToMs.First(kv => kv.Value == s1.Groups[1].Value).Key;
            string f = s1.Groups[4].Value == "F" ? "N" : s1.Groups[4].Value, key = s1.Groups[7].Value == "" ? "N" : s1.Groups[7].Value;
            list.Add(($"KJL{style}{s1.Groups[2].Value}{int.Parse(s1.Groups[3].Value)}{f}{s1.Groups[5].Value}{s1.Groups[6].Value}{key}", "ITT Cannon", IttSource));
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


    // ---------------- ITT Cannon KJB / KJA (Series III), KJL (Series I), KJ (Series II) ----------------
    // ITT Cannon "38999-Style Series I, II, III Connectors" catalog: each How To Order page prints the military nomenclature
    // and the Cannon nomenclature side by side ("Mil-Spec part numbers are only for cross reference to the Commercial Equivalent"),
    // and each product page pairs them (MS27466-Style = KJL0, D38999/20-Style = KJA0/KJB0, ...).
    public const string IttSource = "ITT Cannon 38999-Style Series I, II, III catalog: military and Cannon nomenclature printed side by side";
    public static readonly Regex IttKJB = new(@"^KJ([AB])([0567])T(\d{1,2})([FGWZ])(\d{1,3})([PS])([NA-E])(L|16|17|27|A296)?$");
    public static readonly Regex IttKJL = new(@"^KJL([03-7])([EGFPT])(\d{1,2})([ABNZ])(\d{1,3})(PS|P|S)([NA-D])(L|16|17|27|A296)?$");
    public static readonly Regex IttKJ  = new(@"^KJ(G6|[0235-7])([EFGPRT])(\d{1,2})([ABNZ])(\d{1,3})([PS])([NA-D])(L|16|17|27|A296)?$");
    private static readonly Dictionary<string, string> KjlToMs = new() { ["0"] = "MS27466", ["3"] = "MS27656", ["5"] = "MS27505", ["6"] = "MS27467", ["7"] = "MS27468" };
    private static readonly Dictionary<string, string> KjToMs = new()
    {
        ["0"] = "MS27472", ["6"] = "MS27473", ["7"] = "MS27474", ["G6"] = "MS27484", ["3"] = "MS27497",
        ["2E"] = "MS27499", ["2R"] = "MS27513", ["5E"] = "MS27508",
    };
    public static readonly Dictionary<string, string> IttFinish = new()
    {
        ["A"] = "Bright cadmium over electroless nickel, -65 to +150 C", ["B"] = "Olive drab cadmium over electroless nickel, -65 to +175 C",
        ["N"] = "Electroless nickel, -65 to +200 C", ["F"] = "Electroless nickel, -65 to +200 C",
        ["G"] = "Electroless nickel, space grade", ["W"] = "Olive drab cadmium over electroless nickel, -65 to +175 C",
        ["Z"] = "Zinc nickel, black",
    };

    public static Translation FromItt(string pn)
    {
        var u = pn.Replace(" ", "");
        var m = IttKJB.Match(u);
        if (m.Success)
        {
            string style = m.Groups[2].Value, shell = m.Groups[3].Value, fin = m.Groups[4].Value, lay = m.Groups[5].Value,
                   ct = m.Groups[6].Value, key = m.Groups[7].Value, mod = m.Groups[8].Value;
            var sheet = style switch { "0" => "20", "7" => "24", "6" => "26", _ => null };
            if (sheet == null) return new(null, "shell style 5 (box mount receptacle) has no D38999 slash sheet in the catalog");
            if (mod != "" && mod != "L") return new(null, $"modification code {mod} has no D38999 equivalent");
            int idx = Array.IndexOf(Shells, int.Parse(shell));
            if (idx < 0) return new(null, $"shell {shell} is not a Series III shell size");
            var milCt = mod == "L" ? (ct == "P" ? "A" : "B") : ct;
            return new($"D38999/{sheet}{fin}{Letters[idx]}{int.Parse(lay):00}{milCt}{key}", null);
        }
        m = IttKJL.Match(u);
        if (m.Success)
        {
            string style = m.Groups[1].Value, cls = m.Groups[2].Value, shell = m.Groups[3].Value, fin = m.Groups[4].Value,
                   lay = m.Groups[5].Value, ct = m.Groups[6].Value, key = m.Groups[7].Value, mod = m.Groups[8].Value;
            if (!KjlToMs.TryGetValue(style, out var ms)) return new(null, "shell style 4 (thru bulkhead) has no MS sheet in the catalog");
            if (cls == "F") return new(null, "class F (strain relief accessory) is a Cannon class with no MS class");
            if (fin == "Z") return new(null, "finish Z (black zinc nickel) is not one of the catalog's MS finishes (A, B, F)");
            if (ct == "PS") return new(null, "PS (pin-socket) is for the thru bulkhead receptacle only");
            if (mod != "" && mod != "L") return new(null, $"modification code {mod} has no MS equivalent");
            var msCt = mod == "L" ? (ct == "P" ? "A" : "B") : ct;
            return new($"{ms}{cls}{int.Parse(shell):00}{(fin == "N" ? "F" : fin)}{int.Parse(lay)}{msCt}{(key == "N" ? "" : key)}", null);
        }
        m = IttKJ.Match(u);
        if (m.Success)
        {
            string style = m.Groups[1].Value, cls = m.Groups[2].Value, shell = m.Groups[3].Value, fin = m.Groups[4].Value,
                   lay = m.Groups[5].Value, ct = m.Groups[6].Value, key = m.Groups[7].Value, mod = m.Groups[8].Value;
            var k = style is "2" or "5" ? style + cls : style;
            if (!KjToMs.TryGetValue(k, out var ms)) return new(null, $"KJ{style} class {cls} has no MS sheet in the catalog");
            if (style is "2" or "5") cls = "E";             // KJ2R is printed as MS27513E-Style
            if (cls is "F" or "R") return new(null, $"class {cls} is a Cannon class with no MS class");
            if (fin == "Z") return new(null, "finish Z (black zinc nickel) is not one of the catalog's MS finishes (A, B, F)");
            if (mod != "" && mod != "L") return new(null, $"modification code {mod} has no MS equivalent");
            var msCt = mod == "L" ? (ct == "P" ? "A" : "B") : ct;
            return new($"{ms}{cls}{int.Parse(shell):00}{(fin == "N" ? "F" : fin)}{int.Parse(lay)}{msCt}{(key == "N" ? "" : key)}", null);
        }
        return new(null, "not an ITT Cannon KJ / KJL / KJA / KJB part number");
    }

    private static readonly Regex MsSeriesI = new(@"^(MS27466|MS27467|MS27468|MS27656|MS27505)([EGPT])(\d{2})([ABF])(\d{1,3})([PS])([A-D]?)$");


    // ---------------- Milnec TX (Series III), DL (Series I), DS (Series II), EV (MIL-DTL-83723) ----------------
    // Milnec catalogs (2026 download): part builder page + Cross-Reference & Compatibility table on each datasheet.
    // TX / DL / DS: shell style per the cross-reference table; finish matched by description (N electroless nickel = F,
    // W olive drab cadmium = W (III) / B (I, II)); for DL / DS the MS class is not in the Milnec number - T assumed for
    // wall, jam nut and plug (accessory thread), E for box mount.
    // EV: the catalog's own "Mil-Spec Conversion" page (p. T-12/T-13) maps every field; its five worked examples check out.
    public const string MilnecSource = "Milnec catalog: part builder + Cross-Reference & Compatibility table; finish matched by description";
    public const string MilnecEvSource = "Milnec EV (MIL-DTL-83723) catalog: Mil-Spec Conversion page (p. T-12, T-13)";
    public static readonly Regex MilnecTX = new(@"^TX(0\d)([NGWKLMJ])(\d{1,2})-(\d{1,3})([PSABFGXY])([NA-E])(?:-.*)?$");
    public static readonly Regex MilnecDLDS = new(@"^(DL|DS)(0\d)([NGW])(\d{1,2})-(\d{1,3})([PSAB])([NA-D])(?:-.*)?$");
    public static readonly Regex MilnecEV = new(@"^EV([BT])(\d)([NWBS])(\d{1,2})-(\d{2})([PSAB])([N1-9Y])(?:-.*)?$");
    private static readonly Dictionary<string, string> TxSheet = new() { ["00"] = "20", ["07"] = "24", ["06"] = "26" };
    private static readonly Dictionary<string, string> TxFinish = new() { ["N"] = "F", ["G"] = "G", ["W"] = "W", ["K"] = "K", ["L"] = "L", ["M"] = "M", ["J"] = "J" };
    private static readonly Dictionary<string, string> DlSheet = new() { ["06"] = "MS27467", ["00"] = "MS27466", ["04"] = "MS27656", ["02"] = "MS27496", ["03"] = "MS27505", ["07"] = "MS27468" };
    private static readonly Dictionary<string, string> DsSheet = new() { ["06"] = "MS27473", ["05"] = "MS27484", ["00"] = "MS27472", ["04"] = "MS27497", ["02"] = "MS27499", ["03"] = "MS27508", ["07"] = "MS27474" };
    private static readonly Dictionary<string, (string S, string P)> EvSheet = new()
    {
        ["B0"] = ("71", "72"), ["B7"] = ("73", "74"), ["B6"] = ("75", "76"), ["B5"] = ("77", "78"),
        ["T0"] = ("82", "83"), ["T7"] = ("84", "85"), ["T6"] = ("86", "87"), ["T5"] = ("91", "92"), ["T9"] = ("95", "96"),
    };
    private static readonly Dictionary<string, string> EvFinish = new() { ["N"] = "R", ["W"] = "W", ["B"] = "A", ["S"] = "G" };

    // BM (MIL-DTL-26482 Series 2): shell style per the BM cross-reference tables and MIL-DTL-26482H Supplement 1
    // (BM05 RFI plug = MS3475, BM06 plug = MS3476); finish N electroless nickel = class L, W cadmium = class W (table I).
    public static readonly Regex MilnecBM = new(@"^BM(0\d)([NW])(\d{1,2})-(\d{1,3})([PSAB])([NWXYZ])(?:-.*)?$");
    private static readonly Dictionary<string, string> BmSheet = new() { ["00"] = "MS3470", ["01"] = "MS3471", ["07"] = "MS3474", ["06"] = "MS3476", ["05"] = "MS3475" };

    // RS (solder) / RC (crimp) reverse bayonet = SAE-AS95234. Shell style per each datasheet's Cross-Reference & Compatibility
    // table in the Milnec RS Series catalog (RS06 plug = /6, RS05 plug with RFI fingers = /9, RS00 = /4, RS04 = /5, RS02 = /2,
    // RS03 = /3, RS07 jam nut = /8, RS09 jam nut box mount = /7, RS01 cable receptacle = /1; RS22 thru-bulkhead lists none).
    // Finish W (olive drab cadmium) is the same code; T (nickel fluorocarbon polymer) is matched to AS95234 X by description.
    public const string MilnecRsSource = "Milnec RS Series (AS95234) catalog Rev. 1926: part builder + Cross-Reference & Compatibility tables";
    public static readonly Regex MilnecRS = new(@"^R([SC])(0[0-79]|22)(CA|CB|CC|BA|NA|W|C|B|N|T)([NVF])(10SL|14S|16S|\d{2})-(\d{1,2})([PSHXY])([NWXYZ])(?:-.*)?$");
    private static readonly Dictionary<string, string> RsSheet = new() { ["06"] = "6", ["05"] = "9", ["00"] = "4", ["04"] = "5", ["02"] = "2", ["03"] = "3", ["07"] = "8", ["09"] = "7", ["01"] = "1" };
    // Arrangements in the Milnec RS selection chart that MIL-STD-1651B w/Chg 2 rules out for SAE-AS95234
    public static readonly Dictionary<string, string> MilnecRsChartConflicts = new()
    {
        ["16S-5"] = "MIL-STD-1651B marks 16S-5 \"Not applicable to SAE-AS95234\" (inactive for new design since 1954)",
        ["16S-8"] = "MIL-STD-1651B marks 16S-8 \"Not applicable to SAE-AS95234\"",
        ["18-19"] = "MIL-STD-1651B lists 18-19 as cancelled after 6 November 2015",
        ["24-19"] = "MIL-STD-1651B lists 24-19 as cancelled after 26 June 1945",
    };

    public static Translation FromMilnec(string pn)
    {
        var u = pn.Replace(" ", "");
        var rs = MilnecRS.Match(u);
        if (rs.Success)
        {
            if (!RsSheet.TryGetValue(rs.Groups[2].Value, out var sl)) return new(null, $"R{rs.Groups[1].Value}{rs.Groups[2].Value} (thru-bulkhead) has no AS95234 equivalent in the cross-reference table");
            var fin = rs.Groups[3].Value switch { "W" => "W", "T" => "X", _ => null };
            if (fin == null) return new(null, $"finish {rs.Groups[3].Value} has no SAE-AS95234 finish equivalent");
            if (rs.Groups[4].Value != "N") return new(null, $"insert material {rs.Groups[4].Value} (Viton / flame retardant) is a Milnec option with no AS95234 code confirmed");
            bool crimp = rs.Groups[1].Value == "C";
            var ct = rs.Groups[7].Value switch { "P" => crimp ? "P" : "C", "S" => crimp ? "S" : "D", _ => null };
            if (ct == null) return new(null, "high-amperage and PC tail contacts (H / X / Y) have no AS95234 contact code");
            return new($"AS95234/{sl}{fin}{rs.Groups[5].Value}-{int.Parse(rs.Groups[6].Value)}{ct}{(rs.Groups[8].Value == "N" ? "" : rs.Groups[8].Value)}", null);
        }
        var bm = MilnecBM.Match(u);
        if (bm.Success)
        {
            if (!BmSheet.TryGetValue(bm.Groups[1].Value, out var ms)) return new(null, $"BM{bm.Groups[1].Value} has no MS sheet in the cross-reference table");
            return new($"{ms}{(bm.Groups[2].Value == "N" ? "L" : "W")}{int.Parse(bm.Groups[3].Value)}-{int.Parse(bm.Groups[4].Value)}{bm.Groups[5].Value}{(bm.Groups[6].Value == "N" ? "" : bm.Groups[6].Value)}", null);
        }
        var m = MilnecTX.Match(u);
        if (m.Success)
        {
            if (!TxSheet.TryGetValue(m.Groups[1].Value, out var sheet)) return new(null, $"TX{m.Groups[1].Value} has no D38999 slash sheet in the cross-reference table");
            var ct = m.Groups[5].Value switch { "F" => "H", "G" => "J", "X" or "Y" => null, var c => c };
            if (ct == null) return new(null, "PC tail contacts (X / Y) have no D38999 contact code");
            int idx = Array.IndexOf(Shells, int.Parse(m.Groups[3].Value));
            if (idx < 0) return new(null, $"shell {m.Groups[3].Value} is not a Series III shell size");
            return new($"D38999/{sheet}{TxFinish[m.Groups[2].Value]}{Letters[idx]}{int.Parse(m.Groups[4].Value):00}{ct}{m.Groups[6].Value}", null);
        }
        m = MilnecDLDS.Match(u);
        if (m.Success)
        {
            bool s1 = m.Groups[1].Value == "DL";
            if (!(s1 ? DlSheet : DsSheet).TryGetValue(m.Groups[2].Value, out var ms)) return new(null, $"{m.Groups[1].Value}{m.Groups[2].Value} (cable mount) has no MS sheet in the cross-reference table");
            if (m.Groups[3].Value == "G") return new(null, "finish G (space grade) is class G with finish F in the MS number - not translated");
            int sh = int.Parse(m.Groups[4].Value);
            if (s1 ? sh % 2 == 0 : sh % 2 == 1) return new(null, $"shell {sh} is not a Series {(s1 ? "I" : "II")} shell size");
            var cls = m.Groups[2].Value is "02" or "03" ? "E" : "T";
            var key = m.Groups[7].Value == "N" ? "" : m.Groups[7].Value;
            return new($"{ms}{cls}{sh}{(m.Groups[3].Value == "N" ? "F" : "B")}{int.Parse(m.Groups[5].Value)}{m.Groups[6].Value}{key}", null);
        }
        m = MilnecEV.Match(u);
        if (m.Success)
        {
            if (!EvSheet.TryGetValue(m.Groups[1].Value + m.Groups[2].Value, out var sh)) return new(null, $"EV{m.Groups[1].Value}{m.Groups[2].Value} is not a shell style on the conversion page");
            if (m.Groups[6].Value is "A" or "B") return new(null, "inserts supplied without contacts (A / B) have no M83723 equivalent - the slash sheet sets pin or socket");
            var sheet = m.Groups[6].Value == "P" ? sh.P : sh.S;
            return new($"M83723/{sheet}{EvFinish[m.Groups[3].Value]}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[7].Value}", null);
        }
        return new(null, "not a Milnec TX / DL / DS / EV / BM / RS / RC part number");
    }

    // ---------------- TE DEUTSCH 38999: DTS / ACT (Series III), DIV (Series IV), DJT (Series I) ----------------
    // DTS / ACT: "DEUTSCH MIL-DTL-38999 Series III Connectors QRG" 1-1773860-8 (10/2015) p.3 (DTS26F15-35PN = ACT26MD35PN style = D38999/26FD35PN).
    // DIV: "DEUTSCH MIL-DTL-38999 Series IV Connectors QRG" 1-1773870-9 (10/16) p.3 (DIV40E25-35PN-6139 = D38999/40WJ35PN-L/C).
    // DJT: "MIL-DTL-38999 Circular Connectors - DEUTSCH DJT Series" 1-1773922-9 (02/18) p.21 (DJT10F25-35SD = MS27466T25F35SD).
    public const string DeutschDtsSource = "TE DEUTSCH MIL-DTL-38999 Series III QRG 1-1773860-8 (10/2015), p.3";
    public const string DeutschDivSource = "TE DEUTSCH MIL-DTL-38999 Series IV QRG 1-1773870-9 (10/16), p.3";
    public const string DeutschDjtSource = "TE DEUTSCH DJT Series catalog 1-1773922-9 (02/18), p.21";
    public static readonly Regex DeutschDTS = new(@"^DTS(2[01346])([FGTWZKSLYNH])(\d{1,2})-(\d{1,3})([PAHSBJCDXZ])([NA-E])(?:-?(\w+))?$");
    public static readonly Regex DeutschACT = new(@"^ACT(2[046])([MJ])([A-HJ])(\d{1,3})([PAHSBJ])([NA-E])(?:-?(\w+))?$");
    public static readonly Regex DeutschDIV = new(@"^DIV(4[0134678])([EFGHNY])(\d{1,2})-(\d{1,3})([PSHJABXZCD])([NA-DK])(?:-?(\w+))?$");
    public static readonly Regex DeutschDJT = new(@"^DJT1([0-46-9])([EFGHZ])(\d{1,2})-(\d{1,3})([PSHJABXZCD])([NA-D])(?:-?(\w+))?$");
    private static readonly Dictionary<string, string> DjtSheet = new() { ["0"] = "MS27466", ["6"] = "MS27467", ["4"] = "MS27468", ["3"] = "MS27496", ["2"] = "MS27505", ["9"] = "MS27656" };

    public static Translation FromDeutsch(string pn)
    {
        var u = pn.Replace(" ", "").ToUpperInvariant();
        var m = DeutschDTS.Match(u);
        if (m.Success)
        {
            string st = m.Groups[1].Value, fin = m.Groups[2].Value;
            bool herm = fin is "Y" or "N" or "H";
            var sheet = herm ? st switch { "20" => "21", "24" => "23", "21" => "25", "23" => "27", _ => null }
                             : st switch { "20" => "20", "24" => "24", "26" => "26", _ => null };
            if (sheet == null) return new(null, $"DTS{st} with finish {fin} is not a style / finish pair in the QRG ({(herm ? "hermetic: 20, 24, 21, 23" : "20, 24, 26")})");
            int idx = Array.IndexOf(Shells, int.Parse(m.Groups[3].Value));
            if (idx < 0) return new(null, $"shell {m.Groups[3].Value} is not a Series III shell size");
            return new($"D38999/{sheet}{fin}{Letters[idx]}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null);
        }
        m = DeutschACT.Match(u);
        if (m.Success)
            return new($"D38999/{m.Groups[1].Value}{m.Groups[2].Value}{m.Groups[3].Value}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null);
        m = DeutschDIV.Match(u);
        if (m.Success)
        {
            string st = m.Groups[1].Value, fin = m.Groups[2].Value, mod = m.Groups[7].Value;
            bool herm = fin is "H" or "N" or "Y";
            var sheet = herm ? st switch { "41" => "45", "44" => "43", _ => null }
                             : st switch { "40" => "40", "43" => "42", "44" => "44", "46" => "46", "47" => "47", "48" => "49", _ => null };
            if (sheet == null) return new(null, $"DIV{st} with finish {fin} is not a style / finish pair in the QRG");
            if (fin == "F") return new(null, "finish F (electroless nickel, green anodized coupling ring) is commercial only - no MIL class");
            var cls = fin == "E" ? (mod is "023" or "6139" ? "W" : "F") : fin;
            int sh = int.Parse(m.Groups[3].Value);
            int idx = Array.IndexOf(Shells, sh);
            if (idx < 1) return new(null, $"shell {sh} is not a Series IV shell size (11-25)");
            return new($"D38999/{sheet}{cls}{Letters[idx]}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null);
        }
        m = DeutschDJT.Match(u);
        if (m.Success)
        {
            string st = m.Groups[1].Value, cls = m.Groups[2].Value;
            if (cls == "H") return new(null, "hermetic DJT (class H: MS27470 / MS27471) - the MS finish code is not set by the DJT number");
            if (cls is "G" or "Z") return new(null, cls == "G" ? "space grade (G) is not translated - the MS class / finish pair is not given in the catalog" : "black zinc nickel (Z) has no MS27466-series finish code");
            if (!DjtSheet.TryGetValue(st, out var ms)) return new(null, $"DJT1{st} has no MS sheet in the catalog");
            int sh = int.Parse(m.Groups[3].Value);
            if (sh % 2 == 0 || sh < 9 || sh > 25) return new(null, $"shell {sh} is not a Series I shell size");
            var msCls = st is "3" or "2" ? "E" : "T";
            var key = m.Groups[6].Value == "N" ? "" : m.Groups[6].Value;
            return new($"{ms}{msCls}{sh}{(cls == "E" ? "B" : "F")}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{key}", null);
        }
        return new(null, "not a DEUTSCH DTS / ACT / DIV / DJT part number");
    }

    private static readonly Regex D38999IVRx = new(@"^D38999/(4[0234679])([FGHNWY])([B-HJ])(\d{1,3})([PSHJABXZCD])([NA-DK])$");
    private static string? DeutschFromMil(string pn)
    {
        var m = Regex.Match(pn, @"^D38999/(2[0-7])([A-Z])([A-HJ])(\d{1,3})([PAHSBJCDXZ])([NA-E])$");
        if (m.Success)
        {
            string sheet = m.Groups[1].Value, cls = m.Groups[2].Value, rest = $"{m.Groups[4].Value}{m.Groups[5].Value}{m.Groups[6].Value}";
            if (cls is "M" or "J" && sheet is "20" or "24" or "26") return $"ACT{sheet}{cls}{m.Groups[3].Value}{rest}";
            var st = cls is "Y" or "N" or "H"
                ? sheet switch { "21" => "20", "23" => "24", "25" => "21", "27" => "23", _ => null }
                : sheet switch { "20" => "20", "24" => "24", "26" => "26", _ => null };
            if (st == null || !"FGTWZKSLYNH".Contains(cls)) return null;
            return $"DTS{st}{cls}{Shells[Letters.IndexOf(m.Groups[3].Value[0])]:00}-{int.Parse(m.Groups[4].Value):00}{m.Groups[5].Value}{m.Groups[6].Value}";
        }
        m = D38999IVRx.Match(pn);
        if (m.Success)
        {
            string sheet = m.Groups[1].Value, cls = m.Groups[2].Value;
            var st = sheet switch { "40" => "40", "42" => "43", "44" => "44", "46" => "46", "47" => "47", "49" => "48", "45" => "41", "43" => "44", _ => null };
            if (st == null) return null;
            var fin = cls is "F" or "W" ? "E" : cls;
            return $"DIV{st}{fin}{Shells[Letters.IndexOf(m.Groups[3].Value[0])]:00}-{int.Parse(m.Groups[4].Value):00}{m.Groups[5].Value}{m.Groups[6].Value}{(cls == "W" ? "-023" : "")}";
        }
        m = Regex.Match(pn, @"^(MS27466|MS27467|MS27468|MS27496|MS27505|MS27656)([TE])(\d{1,2})([BF])(\d{1,3})([PSHJAB])([A-D]?)$");
        if (m.Success)
        {
            var st = DjtSheet.FirstOrDefault(kv => kv.Value == m.Groups[1].Value).Key;
            return $"DJT1{st}{(m.Groups[4].Value == "B" ? "E" : "F")}{int.Parse(m.Groups[3].Value):00}-{int.Parse(m.Groups[5].Value):00}{m.Groups[6].Value}{(m.Groups[7].Value == "" ? "N" : m.Groups[7].Value)}";
        }
        return null;
    }

    // ---------------- Conesys / Aero-Electric (AE) ----------------
    // "Aero-Electric Connector Circular Connectors" catalog AE101A (07/2017): each family's "Military and Aero-Electric
    // Part Number Development" page prints the MIL and AE numbers field for field (only the prefix changes).
    public const string ConesysSource = "Conesys Aero-Electric catalog AE101A (07/2017), Military and Aero-Electric Part Number Development pages";
    private static readonly Dictionary<string, string> AeMs = new()
    {
        ["166"] = "MS27466", ["167"] = "MS27467", ["168"] = "MS27468", ["196"] = "MS27496", ["105"] = "MS27505", ["156"] = "MS27656",
        ["272"] = "MS27472", ["273"] = "MS27473", ["274"] = "MS27474", ["284"] = "MS27484", ["297"] = "MS27497", ["299"] = "MS27499",
        ["200"] = "MS27500", ["208"] = "MS27508", ["213"] = "MS27513",
    };
    public static readonly Regex AeSeries12 = new(@"^AE(1(?:66|67|68|96|05|56)|2(?:72|73|74|84|97|99|00|08|13))([TEP])(\d{1,2})(BN|[ABCEFSZ])(\d{1,3})([PSAB])([A-D]?)(?:-(\d+))?$");
    public static readonly Regex AeSeries3 = new(@"^AE3(20|24|26)(BN|BZ|ZC|[FWTZKSL])([A-HJ])(\d{1,3})([PSAB])([NA-E])(?:-(\d+))?$");
    public static readonly Regex Ae5015 = new(@"^AE5(50|51|52|54|56|59)(KS|KT|LS|[ALWZ])(\d{1,2}(?:SL|S)?)-(\d{1,3})([PSAB])([WXYZ]?)(?:-(\d+))?$");
    public static readonly Regex Ae26482 = new(@"^AE7(70|71|72|74|75|76)(BN|[ALWSZ])(\d{1,2})-(\d{1,3})([PSAB])([WXYZ]?)(?:-(\d+))?$");
    public static readonly Regex Ae83723 = new(@"^AE833(6[89]|7\d|8[2-7]|9[1-25-8])([AGKRWSN])(\d{1,2})(\d{2})([N1-9Y])(?:-(\d+))?$");
    public static bool IsConesys(string u) => AeSeries12.IsMatch(u) || AeSeries3.IsMatch(u) || Ae5015.IsMatch(u) || Ae26482.IsMatch(u) || Ae83723.IsMatch(u);

    /// <summary>AE number -> MIL number. Note carries the modification / Aero-only remarks.</summary>
    public static (string? MilPn, string? WhyNot, string? Note) FromConesys(string pn)
    {
        var u = pn.Replace(" ", "").ToUpperInvariant();
        string ModNote(string mod) => mod switch
        {
            "" => "", "01" => "Mod -01: supplied less contacts. ",
            "340" => "Mod -340: kitted with an E-nut (M85049). ", "341" => "Mod -341: kitted with a straight clamp (M85049). ",
            "342" => "Mod -342: kitted with a right angle clamp (M85049). ", _ => $"Mod -{mod}: Aero-Electric modification (consult Conesys). "
        };
        var m = AeSeries12.Match(u);
        if (m.Success)
        {
            string ms = AeMs[m.Groups[1].Value], cls = m.Groups[2].Value, fin = m.Groups[4].Value;
            bool s1 = m.Groups[1].Value[0] == '1';
            int sh = int.Parse(m.Groups[3].Value);
            if (s1 ? sh % 2 == 0 : sh % 2 == 1) return (null, $"shell {sh} is not a Series {(s1 ? "I" : "II")} shell size", null);
            if (fin is "S" or "BN" or "Z" || (s1 && fin is "C" or "E")) return (null, $"finish {fin} is an Aero-Electric part number only (not QPL)", null);
            if (s1 && cls == "P") return (null, "class P is listed for Series II only", null);
            var note = ModNote(m.Groups[8].Value) + (fin == "E" ? "Finish E (passivated stainless) is a MIL-DTL-38999 finish, but Conesys lists it as Aero part number only. " : "");
            return ($"{ms}{cls}{sh}{fin}{int.Parse(m.Groups[5].Value)}{m.Groups[6].Value}{m.Groups[7].Value}", null, note);
        }
        m = AeSeries3.Match(u);
        if (m.Success)
        {
            var cls = m.Groups[2].Value;
            if (cls is "BN" or "BZ" or "ZC") return (null, $"class {cls} is an Aero-Electric part number only (not QPL)", null);
            var note = ModNote(m.Groups[7].Value) + (cls == "L" ? "Class L is a MIL-DTL-38999 class, but Conesys lists it as Aero part number only (non-firewall insert). " : "");
            return ($"D38999/{m.Groups[1].Value}{cls}{m.Groups[3].Value}{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null, note);
        }
        m = Ae5015.Match(u);
        if (m.Success)
        {
            var cls = m.Groups[2].Value;
            if (cls is "A" or "Z") return (null, $"class {cls} is an Aero-Electric part number only", null);
            var shell = m.Groups[3].Value.TrimStart('0');
            return ($"MS34{m.Groups[1].Value}{cls}{shell}-{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null, ModNote(m.Groups[7].Value));
        }
        m = Ae26482.Match(u);
        if (m.Success)
        {
            var cls = m.Groups[2].Value;
            if (cls is "S" or "BN" or "Z") return (null, $"class {cls} is an Aero-Electric part number only", null);
            var note = ModNote(m.Groups[7].Value) + (m.Groups[3].Value == "08" ? "Conesys says size 8 must be marked \"08\"; MIL-DTL-26482H 3.7.1 says single digits are marked \"8\", with \"08\" allowed only for one year to use up stock. " : "");
            return ($"MS34{m.Groups[1].Value}{cls}{int.Parse(m.Groups[3].Value)}-{int.Parse(m.Groups[4].Value)}{m.Groups[5].Value}{m.Groups[6].Value}", null, note);
        }
        m = Ae83723.Match(u);
        if (m.Success)
        {
            if (m.Groups[3].Value == "28") return (null, "shell size 28 is an Aero-Electric part number only", null);
            return ($"M83723/{m.Groups[1].Value}{m.Groups[2].Value}{m.Groups[3].Value}{m.Groups[4].Value}{m.Groups[5].Value}", null, ModNote(m.Groups[6].Value));
        }
        return (null, "not an Aero-Electric (AE) part number", null);
    }

    private static string? ConesysFromMil(string pn)
    {
        var m = Regex.Match(pn, @"^(MS27\d{3})([TEP])(\d{1,2})([ABCEF])(\d{1,3})([PSAB])([A-D]?)$");
        if (m.Success)
        {
            var ae = AeMs.FirstOrDefault(kv => kv.Value == m.Groups[1].Value).Key;
            return ae == null ? null : $"AE{ae}{pn[m.Groups[1].Length..]}";
        }
        m = Regex.Match(pn, @"^D38999/(20|24|26)([FWTZKSL])([A-HJ]\d{1,3}[PSAB][NA-E])$");
        if (m.Success) return $"AE3{m.Groups[1].Value}{m.Groups[2].Value}{m.Groups[3].Value}";
        m = Regex.Match(pn, @"^MS34(50|51|52|54|56|59)(KS|KT|LS|L|W)(\d.*)$");
        if (m.Success) return $"AE5{m.Groups[1].Value}{m.Groups[2].Value}{m.Groups[3].Value}";
        m = Regex.Match(pn, @"^MS34(7[012456])([LW])(\d.*)$");
        if (m.Success) return $"AE7{m.Groups[1].Value}{m.Groups[2].Value}{m.Groups[3].Value}";
        m = Regex.Match(pn, @"^M83723/(6[89]|7\d|8[2-7]|9[1-25-8])([AGKRWSN].*)$");
        if (m.Success) return $"AE833{m.Groups[1].Value}{m.Groups[2].Value}";
        return null;
    }

    // ---------------- Amphenol JT (38999 Series II) / LJT (Series I) ----------------
    // Amphenol "JT/LJT Subminiature Cylindrical Connectors" catalog 12-090: How to Order p.49 and the MS number printed
    // beside each crimp shell style (JT00RE = MS27472E, JT06RT = MS27473T, LJT00RT = MS27466T ...).
    // Finish suffix: none = cadmium over nickel (MS finish A), (014) = olive drab cadmium (B), (023) = electroless nickel (F);
    // (386) / (424) = B / F with strain relief.
    public const string AmphenolJtSource = "Amphenol JT/LJT catalog 12-090: How to Order (p.49) and crimp shell style pages";
    public static readonly Regex AmphenolJT = new(@"^(L?JT)(G|PQ|P)?(0[0-26-8])(R[EPT])-(\d{1,2})-(\d{1,3})([PS])([A-D]?)(?:\(?(\d{3})\)?)?(\(?SR\)?)?$");
    private static readonly Dictionary<string, string> JtMs = new()
    {
        ["JT00"] = "MS27472", ["JTPQ00"] = "MS27497", ["JT02"] = "MS27499", ["JTP02"] = "MS27508", ["JT06"] = "MS27473", ["JTG06"] = "MS27484",
        ["JT07"] = "MS27474", ["JT08"] = "MS27500",
        ["LJT00"] = "MS27466", ["LJTPQ00"] = "MS27656", ["LJT02"] = "MS27496", ["LJTP02"] = "MS27505", ["LJT06"] = "MS27467", ["LJT07"] = "MS27468",
    };
    public static (string? MilPn, string? WhyNot, string? Note) FromAmphenolJt(string pn)
    {
        var m = AmphenolJT.Match(pn.Replace(" ", "").ToUpperInvariant());
        if (!m.Success) return (null, "not an Amphenol JT / LJT crimp part number", null);
        var key = m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value;
        if (!JtMs.TryGetValue(key, out var ms)) return (null, $"{key}R has no MS sheet in the catalog (line receptacles 01 are Amphenol only)", null);
        var fin = m.Groups[9].Value switch { "" => "A", "014" or "386" => "B", "023" or "424" => "F", var x => x == "453" || x == "467" ? "space" : "?" };
        if (fin == "space") return (null, "finish (453) / (467) is space-compatible electroless nickel - no MS finish code", null);
        if (fin == "?") return (null, $"finish suffix ({m.Groups[9].Value}) is not in the catalog's finish table", null);
        int sh = int.Parse(m.Groups[5].Value);
        bool s1 = m.Groups[1].Value == "LJT";
        if (s1 ? sh % 2 == 0 : sh % 2 == 1) return (null, $"shell {sh} is not a {(s1 ? "LJT (Series I, odd)" : "JT (Series II, even)")} shell size", null);
        var cls = m.Groups[4].Value[1].ToString();
        var note = (fin == "A" ? "No finish suffix = cadmium plate over nickel (MS finish A, inactive for new design). " : "")
                 + (m.Groups[10].Value != "" || m.Groups[9].Value is "386" or "424" ? "SR = strain relief clamp (Amphenol option, not part of the MS number). " : "");
        return ($"{ms}{cls}{sh}{fin}{int.Parse(m.Groups[6].Value)}{m.Groups[7].Value}{m.Groups[8].Value}", null, note);
    }
    private static string? AmphenolJtFromMil(string pn)
    {
        var m = Regex.Match(pn, @"^(MS27\d{3})([EPT])(\d{1,2})([ABF])(\d{1,3})([PS])([A-D]?)$");
        if (!m.Success) return null;
        var k = JtMs.FirstOrDefault(kv => kv.Value == m.Groups[1].Value).Key;
        if (k == null) return null;
        var sfx = m.Groups[4].Value switch { "B" => "(014)", "F" => "(023)", _ => "" };
        return $"{k}R{m.Groups[2].Value}-{m.Groups[3].Value}-{m.Groups[5].Value}{m.Groups[6].Value}{m.Groups[7].Value}{sfx}";
    }

    // ---------------- Conesys AE664 / AE665 / AE666 = MIL-DTL-26500 MS24264 / MS24265 / MS24266 ----------------
    public static readonly Regex Ae26500 = new(@"^AE66([456])([RE])(\d{1,2})([BT])(\d{1,2})([PS])([N1-9Y])(?:-(\d+))?$");
    public static (string? MilPn, string? WhyNot) FromAe26500(string pn)
    {
        var m = Ae26500.Match(pn);
        if (!m.Success) return (null, "not an AE66x part number");
        if (m.Groups[2].Value == "E") return (null, "class E (stainless) is offered by Conesys on commercial callouts only");
        return ($"MS2426{m.Groups[1].Value}R{int.Parse(m.Groups[3].Value)}{m.Groups[4].Value}{int.Parse(m.Groups[5].Value)}{m.Groups[6].Value}{m.Groups[7].Value}", null);
    }

    private static readonly Regex MsSeriesII = new(@"^(MS27472|MS27473|MS27474|MS27484|MS27497|MS27499|MS27508)([ET])(\d{1,2})([BF])(\d{1,3})([PS])([A-D]?)$");
    private static readonly Regex M83723Rx = new(@"^M83723/(\d\d)([RWAG])(\d{1,2})(\d{2})([N1-9Y])$");

    private static string? MilnecFromMil(string pn)
    {
        var m = D38999III.Match(pn);
        if (m.Success)
        {
            var tx = TxSheet.FirstOrDefault(kv => kv.Value == m.Groups[1].Value).Key;
            var fin = TxFinish.FirstOrDefault(kv => kv.Value == m.Groups[2].Value).Key;
            if (tx == null || fin == null) return null;
            var ct = m.Groups[5].Value switch { "H" => "F", "J" => "G", var c => c };
            var shell = Shells[Letters.IndexOf(m.Groups[3].Value[0])];
            return $"TX{tx}{fin}{shell}-{m.Groups[4].Value}{ct}{m.Groups[6].Value}";
        }
        m = MsSeriesI.Match(pn);
        var s2 = MsSeriesII.Match(pn);
        if (m.Success || s2.Success)
        {
            var g = m.Success ? m : s2;
            var map = m.Success ? DlSheet : DsSheet;
            var style = map.FirstOrDefault(kv => kv.Value == g.Groups[1].Value).Key;
            bool box = style is "02" or "03";
            if (style == null || g.Groups[2].Value != (box ? "E" : "T") || g.Groups[4].Value is not ("B" or "F")) return null;
            return $"{(m.Success ? "DL" : "DS")}{style}{(g.Groups[4].Value == "F" ? "N" : "W")}{g.Groups[3].Value}-{g.Groups[5].Value}{g.Groups[6].Value}{(g.Groups[7].Value == "" ? "N" : g.Groups[7].Value)}";
        }
        var b = Regex.Match(pn, @"^(MS347[01456])([LW])(\d{1,2})-(\d{1,3})([PSAB])([WXYZ]?)$");
        if (b.Success)
        {
            var st = BmSheet.FirstOrDefault(kv => kv.Value == b.Groups[1].Value).Key;
            if (st == null) return null;
            return $"BM{st}{(b.Groups[2].Value == "L" ? "N" : "W")}{b.Groups[3].Value}-{b.Groups[4].Value}{b.Groups[5].Value}{(b.Groups[6].Value == "" ? "N" : b.Groups[6].Value)}";
        }
        var a95 = Regex.Match(pn, @"^AS95234/(\d)([WX])(10SL|14S|16S|\d{2})-(\d{1,2})([PSCD])([WXYZ]?)$");
        if (a95.Success)
        {
            var st = RsSheet.FirstOrDefault(kv => kv.Value == a95.Groups[1].Value).Key;
            if (st == null) return null;
            bool crimp = a95.Groups[5].Value is "P" or "S";
            var ct = a95.Groups[5].Value switch { "C" => "P", "D" => "S", var c => c };
            return $"R{(crimp ? "C" : "S")}{st}{(a95.Groups[2].Value == "X" ? "T" : "W")}N{a95.Groups[3].Value}-{a95.Groups[4].Value}{ct}{(a95.Groups[6].Value == "" ? "N" : a95.Groups[6].Value)}";
        }
        m = M83723Rx.Match(pn);
        if (m.Success)
        {
            var hit = EvSheet.FirstOrDefault(kv => kv.Value.S == m.Groups[1].Value || kv.Value.P == m.Groups[1].Value);
            if (hit.Key == null) return null;
            var ct = hit.Value.P == m.Groups[1].Value ? "P" : "S";
            var fin = EvFinish.FirstOrDefault(kv => kv.Value == m.Groups[2].Value).Key;
            return $"EV{hit.Key}{fin}{m.Groups[3].Value}-{m.Groups[4].Value}{ct}{m.Groups[5].Value}";
        }
        return null;
    }

    /// <summary>Any supported manufacturer part number -> MIL part number, with the source name for display.</summary>
    public static (string? MilPn, string Source) ToMil(string pn)
    {
        var u = pn.ToUpperInvariant().Replace(" ", "");
        var s = FromSouriau(u); if (s.MilPn != null) return (s.MilPn, "the Souriau 8D catalog");
        var a = FromAmphenol(u); if (a.MilPn != null) return (a.MilPn, "the Amphenol Aerospace 38999 catalog (finish matched by description)");
        var mn = FromMilnec(u); if (mn.MilPn != null) return (mn.MilPn, u.StartsWith("EV") ? "the Milnec EV catalog's Mil-Spec Conversion page" : u.StartsWith("RS") || u.StartsWith("RC") ? "the Milnec RS Series (AS95234) catalog" + (Regex.IsMatch(u, @"^R[SC]\d\dT") ? " (finish T matched to X by description)" : "") : u.StartsWith("BM") ? "the Milnec BM catalog (finish matched by description)" : "the Milnec catalog (finish matched by description" + (u.StartsWith("TX") ? ")" : "; MS class assumed)"));
        var aj = FromAmphenolJt(u); if (aj.MilPn != null) return (aj.MilPn, "the Amphenol JT/LJT catalog (finish from the suffix)");
        var a6 = FromAe26500(u); if (a6.MilPn != null) return (a6.MilPn, "the Conesys Aero-Electric catalog (MIL-DTL-26500 page)");
        var cx = FromConesys(u); if (cx.MilPn != null) return (cx.MilPn, "the Conesys Aero-Electric catalog (part number development page)");
        var dx = FromDeutsch(u); if (dx.MilPn != null) return (dx.MilPn, u.StartsWith("DIV") ? "the TE DEUTSCH Series IV QRG" + (u.Contains("-6139") || u.Contains("-6149") ? " (less contacts)" : "") : u.StartsWith("DJT") ? "the TE DEUTSCH DJT catalog (finish B / F matched by description)" : "the TE DEUTSCH Series III QRG");
        var i = FromItt(u); if (i.MilPn != null) return (i.MilPn, "the ITT Cannon 38999-Style catalog" + (u.StartsWith("KJ") && Regex.IsMatch(u, @"^KJ[AB]\d+T\d+Z") ? " (finish Z matched by description)" : ""));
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
