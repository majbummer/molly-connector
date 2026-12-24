namespace ConnectorDB.Services;

/// <summary>
/// Breaks a MIL-spec connector part number into labelled fields
/// with human-readable descriptions for each value.
/// </summary>
public static class PartNumberDecoder
{
    public record DecodedField(
        string Characters,   // the actual characters from the PN
        string FieldName,    // e.g. "Shell Style"
        string Description,  // e.g. "Straight Plug"
        string? Detail = null // extra context when helpful
    );

    public record DecodeResult(
        string PartNumber,
        string Spec,
        string SpecName,
        List<DecodedField> Fields,
        string? Warning = null
    );

    public static DecodeResult? Decode(string partNumber)
    {
        if (string.IsNullOrWhiteSpace(partNumber)) return null;
        var pn = partNumber.Trim().ToUpperInvariant();

        return pn switch
        {
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^[MD]38999/(9|10)(?!\d)") => DecodeM38999Dummy(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^D38999/(28|32|33)(?!\d)") => DecodeD38999Acc(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS2750[1-46-79]|^MS2751[0-24]") => DecodeMS275Acc(pn),
            _ when pn.StartsWith("D38999/") => DecodeD38999(pn),
            _ when pn.Replace(" ", "").StartsWith("8D") => DecodeSouriau(pn.Replace(" ", "")),
            _ when pn.Replace(" ", "").StartsWith("BACC63") => DecodeBacc63(pn.Replace(" ", "")),
            _ when CrossReference.AmphenolTV.IsMatch(pn.Replace(" ", "")) => DecodeAmphenolTV(pn.Replace(" ", "")),
            _ when CrossReference.MilnecTX.IsMatch(pn.Replace(" ", "")) || CrossReference.MilnecDLDS.IsMatch(pn.Replace(" ", ""))
                   || CrossReference.MilnecEV.IsMatch(pn.Replace(" ", "")) || CrossReference.MilnecBM.IsMatch(pn.Replace(" ", "")) || CrossReference.MilnecRS.IsMatch(pn.Replace(" ", "")) => DecodeMilnec(pn.Replace(" ", "")),
            _ when CrossReference.IttKJB.IsMatch(pn.Replace(" ", "")) || CrossReference.IttKJL.IsMatch(pn.Replace(" ", ""))
                   || CrossReference.IttKJ.IsMatch(pn.Replace(" ", "")) => DecodeItt(pn.Replace(" ", "")),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(AS|M)85049/\d") => DecodeM85049(pn),
            _ when pn.StartsWith("MS3057-") => DecodeMS3057(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(M|AS)22520/\d") => DecodeM22520(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(M|AS)81969/\d") => DecodeM81969(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS(3188|3189|3437)[ABC]") => DecodeMS318x(pn),
            _ when pn.StartsWith("MS2426") => DecodeMS26500(pn),
            _ when CrossReference.AmphenolJT.IsMatch(pn.Replace(" ", "")) => DecodeAmphenolJt(pn.Replace(" ", "")),
            _ when CrossReference.Ae26500.IsMatch(pn.Replace(" ", "")) => DecodeAe26500(pn.Replace(" ", "")),
            _ when CrossReference.IsConesys(pn.Replace(" ", "")) => DecodeConesys(pn.Replace(" ", "")),
            _ when CrossReference.DeutschDTS.IsMatch(pn.Replace(" ", "")) || CrossReference.DeutschACT.IsMatch(pn.Replace(" ", ""))
                   || CrossReference.DeutschDIV.IsMatch(pn.Replace(" ", "")) || CrossReference.DeutschDJT.IsMatch(pn.Replace(" ", "")) => DecodeDeutsch38999(pn.Replace(" ", "")),
            _ when ContactLookup?.Invoke(pn) is { } mc => DecodeMakerContact(pn, mc),
            _ when MolexRx.IsMatch(pn) => DecodeMolex(pn),
            _ when SamtecRx.IsMatch(pn) => DecodeSamtec(pn),
            _ when pn.Length > 7 && MS38999Sheets.ContainsKey(pn[..7]) => DecodeMS274xx(pn, pn[..7]),
            _ when pn.StartsWith("M27500") => DecodeM27500(pn),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS(2002[6-9]|2733[4-7])") => DecodeMS27599(pn),
            _ when pn.StartsWith("MS3110")  => DecodeMS26482(pn, "MS3110"),
            _ when pn.StartsWith("MS3111")  => DecodeMS26482(pn, "MS3111"),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS31(12|22|27)[A-DF-Z]") => DecodeMS26482(pn, pn[..6]) is { } r26 ? r26 with { Warning = ((r26.Warning ?? "").TrimEnd('.') + (string.IsNullOrEmpty(r26.Warning) ? "Note: " : "; ") + $"{pn[..6]} is class E only (sheet PIN example and QPL-26482 listings)" + ".") } : null,
            _ when pn.StartsWith("MS3112")  => DecodeMS26482(pn, "MS3112"),
            _ when pn.StartsWith("MS3113")  => DecodeMS26482(pn, "MS3113"),
            _ when pn.StartsWith("MS3114")  => DecodeMS26482(pn, "MS3114"),
            _ when pn.StartsWith("MS3119")  => DecodeMS26482(pn, "MS3119"),
            _ when pn.StartsWith("MS3116")  => DecodeMS26482(pn, "MS3116"),
            _ when pn.StartsWith("MS3120")  => DecodeMS26482(pn, "MS3120"),
            _ when pn.StartsWith("MS3121")  => DecodeMS26482(pn, "MS3121"),
            _ when pn.StartsWith("MS3122")  => DecodeMS26482(pn, "MS3122"),
            _ when pn.StartsWith("MS3124")  => DecodeMS26482(pn, "MS3124"),
            _ when pn.StartsWith("MS3126")  => DecodeMS26482(pn, "MS3126"),
            _ when pn.StartsWith("MS3127")  => DecodeMS26482(pn, "MS3127"),
            _ when pn.StartsWith("MS3128")  => DecodeMS26482(pn, "MS3128"),
            _ when System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS34(40|42|43|49|73|77|79)") => DecodeMS26482Herm2(pn),
            _ when pn.StartsWith("MS3470")  => DecodeMS26482(pn, "MS3470"),
            _ when pn.StartsWith("MS3474")  => DecodeMS26482(pn, "MS3474"),
            _ when pn.StartsWith("MS3471")  => DecodeMS26482(pn, "MS3471"),
            _ when pn.StartsWith("MS3472")  => DecodeMS26482(pn, "MS3472"),
            _ when pn.StartsWith("MS3475")  => DecodeMS26482(pn, "MS3475"),
            _ when pn.StartsWith("MS3476")  => DecodeMS26482(pn, "MS3476"),
            _ when pn.StartsWith("MS3100")  => DecodeMS5015(pn, "MS3100"),
            _ when pn.StartsWith("MS3101")  => DecodeMS5015(pn, "MS3101"),
            _ when pn.StartsWith("MS3102")  => DecodeMS5015(pn, "MS3102"),
            _ when pn.StartsWith("MS3106")  => DecodeMS5015(pn, "MS3106"),
            _ when pn.StartsWith("MS3108")  => DecodeMS5015(pn, "MS3108"),
            _ when pn.StartsWith("MS3400")  => DecodeMS5015(pn, "MS3400"),
            _ when pn.StartsWith("MS3401")  => DecodeMS5015(pn, "MS3401"),
            _ when pn.StartsWith("MS3402")  => DecodeMS5015(pn, "MS3402"),
            _ when pn.StartsWith("MS3406")  => DecodeMS5015(pn, "MS3406"),
            _ when pn.StartsWith("MS3404")  => DecodeMS5015(pn, "MS3404"),
            _ when pn.StartsWith("MS3103")  => DecodeMS5015(pn, "MS3103"),
            _ when pn.StartsWith("MS3107")  => DecodeMS5015(pn, "MS3107"),
            _ when pn.StartsWith("MS3409")  => DecodeMS5015(pn, "MS3409"),
            _ when pn.StartsWith("MS3451")  => DecodeMS5015(pn, "MS3451"),
            _ when pn.StartsWith("MS3408")  => DecodeMS5015(pn, "MS3408"),
            _ when pn.StartsWith("MS3450")  => DecodeMS5015(pn, "MS3450"),
            _ when pn.StartsWith("MS3452")  => DecodeMS5015(pn, "MS3452"),
            _ when pn.StartsWith("MS3454")  => DecodeMS5015(pn, "MS3454"),
            _ when pn.StartsWith("MS3456")  => DecodeMS5015(pn, "MS3456"),
            _ when pn.StartsWith("MS3459")  => DecodeMS5015(pn, "MS3459"),
            _ when pn.StartsWith("M83513/") => DecodeM83513(pn),
            _ when pn.StartsWith("M83723/") => DecodeM83723(pn),
            _ when pn.StartsWith("M24308/") => DecodeM24308(pn),
            _ when pn.StartsWith("MS90555") => DecodeMS22992(pn, "MS90555"),
            _ when pn.StartsWith("MS90556") => DecodeMS22992(pn, "MS90556"),
            _ when pn.StartsWith("MS90557") => DecodeMS22992(pn, "MS90557"),
            _ when pn.StartsWith("MS90558") => DecodeMS22992(pn, "MS90558"),
            _ when pn.StartsWith("MS17344") => DecodeMS22992(pn, "MS17344"),
            _ when pn.StartsWith("AS95234/")=> DecodeAS95234(pn),
            _ when SpectrumFcRx.IsMatch(pn.Replace(" ", "")) => DecodeSpectrumFc(pn.Replace(" ", "")),
            _ when DeutschFilterRx.IsMatch(pn.Replace(" ", "")) || DeutschEvoRx.IsMatch(pn.Replace(" ", "")) => DecodeDeutschFilter(pn.Replace(" ", "")),
            _ => null
        };
    }

    // ── MIL-DTL-38999 Series III/IV (D38999/XX...) ───────────────────────────
    // Pattern: D38999 / SS  C  LL  NN  II  T  K
    //          prefix  dash class shell-letter shell-num insert contact-type keying
    private static DecodeResult DecodeD38999(string pn)
    {
        // MIL-DTL-38999M w/Amd 2, 1.3b: D38999/<sheet><class><shell letter><arrangement><contact><polarization>  e.g. D38999/20WJ30PN
        var fields = new List<DecodedField>();
        // MIL-DTL-38999N w/Amd 2, 1.3b: double character classes (AA, AB) take a trailing hyphen, e.g. D38999/20AA-J35PN
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^D38999/(\d{2})(AA-|AB-|[A-Z])([A-Z])(\d{1,3})([A-Z])([A-Z])$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 Series III / IV", fields,
                "Does not follow the pattern D38999/<sheet><class><shell letter><arrangement><contact><polarization>, e.g. D38999/20WJ30PN. "
                + "The polarization letter is required, including N for normal.");
        string sheet = m.Groups[1].Value, cls = m.Groups[2].Value.TrimEnd('-'), sl = m.Groups[3].Value, arr = m.Groups[4].Value, ct = m.Groups[5].Value, key = m.Groups[6].Value;
        bool s4 = sheet.StartsWith("4");
        var warn = new List<string>();
        fields.Add(new($"D38999/{sheet}", "Slash Sheet / Shell Style", D38999ShellStyle(sheet), s4 ? "Series IV (breech coupling)" : "Series III (threaded coupling)"));
        fields.Add(new(cls, "Class", D38999Class(cls), "MIL-DTL-38999N table II"));
        if (cls.Length > 1 ? cls is not ("AA" or "AB") : !"CFGHJKLMNRSTVWYZ".Contains(cls)) warn.Add($"class {cls} is not a series III / IV class");
        if (sheet == "49" && cls == "X") warn.Add("MIL-DTL-38999/49B lists class X, but MIL-DTL-38999N table II defines no class X");
        if (sheet == "49" && !"CFRTWZX".Contains(cls)) warn.Add("/49B lists classes C, F, R, T, W, X and Z");
        if (cls is "V" or "AA" or "AB") warn.Add($"class {cls} was added in MIL-DTL-38999N and is not approved for NAVAIR use (table II note 4)");
        if (sheet is "21" or "23" or "25" or "27" && !"HNY".Contains(cls)) warn.Add($"/{sheet} is a hermetic receptacle - class should be H, N or Y");
        if (sheet is not ("21" or "23" or "25" or "27") && "HNY".Contains(cls)) warn.Add($"class {cls} is a hermetic class, /{sheet} is not a hermetic sheet");
        var shell = D38999LetterToNumeric(sl);
        fields.Add(new(sl, "Shell Size", shell == "?" ? "Not a shell size letter (A-H, J)" : $"Shell size {int.Parse(shell)}", "MIL-DTL-38999N table I"));
        if (shell == "?") warn.Add($"shell letter {sl} is not A-H or J");
        if (s4 && sl == "A") warn.Add(sheet == "49" ? "series IV has no shell size 9 (A); /49B's own PIN example D38999/49WA35PN uses shell A, but its dimension table starts at shell 11 (B)" : "series IV has no shell size 9 (A)");
        fields.Add(new(arr, "Insert Arrangement", shell == "?" ? arr : $"Arrangement {int.Parse(shell)}-{arr}", "MIL-STD-1560"));
        fields.Add(new(ct, "Contact Style", ct switch
        {
            "P" => "Pin, 500 cycles", "S" => "Socket, 500 cycles", "H" => "Pin, 1500 cycles", "J" => "Socket, 1500 cycles",
            "A" => "Less pin contacts", "B" => "Less socket contacts", "X" => "Pin with eyelet (hermetic only)",
            "Z" => "Socket with eyelet (hermetic only)", "C" => "Pin, feed-thru (hermetic only)", "D" => "Socket, feed-thru (hermetic only)",
            "R" => "Pin, rhodium plating", "M" => "Socket, rhodium plating", "G" => "Pin, heavy gold plating", "U" => "Socket, heavy gold plating",
            _ => "Not a MIL-DTL-38999 contact style"
        }, "MIL-DTL-38999N 1.4.2"));
        fields.Add(new(key, "Polarization", D38999Keying(key, s4), s4 ? "MIL-DTL-38999N figure 7" : "MIL-DTL-38999N figure 6"));
        if (s4 ? !"NABCDKLMR".Contains(key) : !"NABCDE".Contains(key)) warn.Add($"polarization {key} is not a series {(s4 ? "IV" : "III")} position");
        return new DecodeResult(pn, "MIL-DTL-38999", $"MIL-DTL-38999 Series {(s4 ? "IV" : "III")}", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    // ── MIL-DTL-38999 Series I/II (MS27466, MS27467 etc.) ───────────────────
    // Pattern: MS27466  W  9  N  03  P
    //          prefix  class shell-num keying insert contact-type
    // Souriau 8D (Eaton) - commercial numbering for MIL-DTL-38999 Series III, translated per the 8D catalog
    private static DecodeResult DecodeSouriau(string pn)
    {
        var f = new List<DecodedField>();
        var m = CrossReference.Souriau8D.Match(pn);
        if (!m.Success)
            return new DecodeResult(pn, "Souriau 8D", "Souriau 8D (commercial)", f,
                "Does not follow the 8D pattern 8D[style][type][shell][plating][layout][contact][orientation], e.g. 8D0-11W35PN.");
        string style = m.Groups[1].Value, type = m.Groups[2].Value, shell = m.Groups[3].Value, pl = m.Groups[4].Value,
               lay = m.Groups[5].Value, ct = m.Groups[6].Value, ori = m.Groups[7].Value, tail = m.Groups[8].Value;
        f.Add(new("8D", "Series", "Souriau 8D (Eaton) - MIL-DTL-38999 Series III type, triple-start threaded coupling"));
        f.Add(new(style, "Shell Style", style switch
        {
            "0" => "Square flange receptacle (MIL: /20)", "1" => "In-line receptacle (no MIL equivalent)",
            "7" => "Jam nut receptacle (MIL: /24)", "5" => "Plug with RFI shielding (MIL: /26)", _ => "Unknown"
        }));
        f.Add(new(type, "Type", type switch
        {
            "-" => "Standard crimp contacts", "L" => "Receptacle, long PC tail", "C" => "Receptacle, short PC tail",
            "S" => "Receptacle, specific PC tail", "W" => "Receptacle, #22D pins for wire wrap",
            "T" => "Receptacle, #20 pins for wire wrap", "P" => "Receptacle, solder cup contacts", _ => "Unknown"
        }));
        f.Add(new(shell, "Shell Size", $"Shell {shell}"));
        var plat = CrossReference.Platings.TryGetValue(pl, out var pv) ? $"{pv.Material}, {pv.Desc}" : "Unknown plating";
        f.Add(new(pl, "Material / Plating", plat));
        f.Add(new(lay, "Contact Layout", $"Layout {shell}-{lay}"));
        f.Add(new(ct, "Contact Type", ct switch
        {
            "P" => "Pin", "S" => "Socket", "H" => "Pin, 1500 mating cycles", "J" => "Socket, 1500 mating cycles",
            "A" => "Less pin contacts / specific contacts", "B" => "Less socket contacts / specific contacts", _ => "Unknown"
        }));
        f.Add(new(ori, "Orientation", ori == "N" ? "Normal" : ori is "T" or "V" ? $"{ori} (230 V qualified)" : $"Alternate position {ori}"));
        if (tail != "")
            f.Add(new(tail, "Options", tail == "L" ? "Delivered without contacts (marking keeps P/S + orientation)"
                                                  : "Delivery / special custom / specification options (e.g. L, M antistatic cap, 046, 251, 022, 600)"));
        var tr = CrossReference.FromSouriau(pn);
        string? warn;
        if (tr.MilPn != null)
        {
            var c = ConnectorLookup?.Invoke(tr.MilPn);
            f.Add(new(tr.MilPn, "MIL-DTL-38999 Equivalent", c != null ? $"{c.ShellStyle}, {c.ContactCount} x size {c.ContactSize}" : "Not in the database",
                      "Per the Souriau 8D catalog's MIL part number pages"));
            warn = c == null ? $"{tr.MilPn} is not in the database - check the layout and class." : null;
        }
        else warn = $"No MIL-DTL-38999 equivalent: {tr.WhyNot}.";
        return new DecodeResult(pn, "Souriau 8D", "Souriau 8D (Eaton) - commercial part", f, warn);
    }


    // Amphenol Aerospace TV / TVS / CTV (MIL-DTL-38999 Series III commercial numbering)
    private static DecodeResult DecodeAmphenolTV(string pn)
    {
        var f = new List<DecodedField>();
        var m = CrossReference.AmphenolTV.Match(pn);
        string c = m.Groups[1].Value, p = m.Groups[2].Value, s = m.Groups[3].Value, style = m.Groups[4].Value, fin = m.Groups[5].Value,
               shell = m.Groups[6].Value, lay = m.Groups[7].Value, ct = m.Groups[8].Value, key = m.Groups[9].Value, lc = m.Groups[10].Value;
        var type = $"{c}TV{p}{s}";
        f.Add(new(type, "Type", (c == "C" ? "Composite, " : "") + "tri-start (Series III type)" + (p == "P" ? ", panel mounted receptacle" : "")
                  + (s == "S" ? ", rated 200 C" : ", rated 175 C")));
        f.Add(new(style, "Shell Style", style switch
        {
            "00" => "Wall mount receptacle (MIL: /20)", "07" => "Jam nut receptacle (MIL: /24)", "06" => "Straight plug (MIL: /26)", _ => "Unknown"
        }));
        f.Add(new(fin, "Service Class / Finish", CrossReference.AmphenolFinish.TryGetValue(fin, out var fd) ? fd : "Unknown"));
        f.Add(new($"{shell}-{lay}", "Shell Size - Insert", $"Shell {shell}, insert arrangement {shell}-{lay}"));
        f.Add(new(ct, "Contact Type", ct switch
        {
            "P" => "Pin, 500 cycles", "S" => "Socket, 500 cycles", "H" => "Pin, 1500 cycles", "J" => "Socket, 1500 cycles",
            "X" => "Eyelet contacts (hermetic only)", _ => "Unknown"
        }));
        f.Add(new(key == "" ? "(blank)" : key, "Alternate Position", key == "" ? "Normal" : $"Alternate position {key}"));
        if (lc != "") f.Add(new("LC", "Less Contacts", "Supplied without contacts"));
        var tr = CrossReference.FromAmphenol(pn);
        string? warn;
        if (tr.MilPn != null)
        {
            var cn = ConnectorLookup?.Invoke(tr.MilPn);
            string? baseNote = null;
            if (cn == null && tr.MilPn[^2] is 'A' or 'B' or 'H' or 'J')
            {
                // the database lists the 500-cycle, with-contacts versions (P/S) only
                var basePn = tr.MilPn[..^2] + (tr.MilPn[^2] is 'A' or 'H' ? "P" : "S") + tr.MilPn[^1];
                cn = ConnectorLookup?.Invoke(basePn);
                if (cn != null) baseNote = $"The database lists the P/S version {basePn}; contact code {tr.MilPn[^2]} = "
                    + (tr.MilPn[^2] is 'A' or 'B' ? "less contacts." : "1500-cycle contacts.");
            }
            f.Add(new(tr.MilPn, "MIL-DTL-38999 Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database",
                      "Shell style per the Amphenol catalog's military/commercial pages; finish matched by the catalog's descriptions"));
            warn = baseNote != null ? baseNote + " Finish to MIL class is matched by the catalog's descriptions; confirm before substituting."
                 : cn == null ? $"{tr.MilPn} is not in the database - check the layout and class."
                              : "Finish to MIL class is matched by the catalog's descriptions, not a printed one-to-one table. Confirm before substituting.";
        }
        else warn = $"No MIL-DTL-38999 equivalent: {tr.WhyNot}.";
        return new DecodeResult(pn, "Amphenol TV", "Amphenol Aerospace TV (MIL-DTL-38999 Series III type) - commercial part", f, warn);
    }


    // ITT Cannon KJA / KJB / KJL / KJ (38999-style), translated per the ITT Cannon 38999-Style catalog
    private static DecodeResult DecodeItt(string pn)
    {
        var f = new List<DecodedField>();
        string series; System.Text.RegularExpressions.Match m;
        if ((m = CrossReference.IttKJB.Match(pn)).Success)
        {
            series = "KJA / KJB - Series III type, scoop proof, threaded coupling";
            f.Add(new($"KJ{m.Groups[1].Value}", "Series Prefix", series));
            f.Add(new(m.Groups[2].Value, "Shell Style", m.Groups[2].Value switch
            { "0" => "Wall mount receptacle (MIL: /20)", "5" => "Box mount receptacle (no MIL sheet)", "6" => "Straight plug (MIL: /26)", _ => "Jam nut receptacle (MIL: /24)" }));
            f.Add(new("T", "Class", "Environment resistant (without rear accessory)"));
            f.Add(new(m.Groups[3].Value, "Shell Size", $"Shell {m.Groups[3].Value}"));
            f.Add(new(m.Groups[4].Value, "Hardware Finish", CrossReference.IttFinish[m.Groups[4].Value]));
            f.Add(new(m.Groups[5].Value, "Contact Arrangement", $"{m.Groups[3].Value}-{m.Groups[5].Value}"));
            f.Add(new(m.Groups[6].Value, "Contact Style", m.Groups[6].Value == "P" ? "Pin" : "Socket"));
            f.Add(new(m.Groups[7].Value, "Polarizing Position", m.Groups[7].Value == "N" ? "Normal" : $"Alternate position {m.Groups[7].Value}"));
        }
        else
        {
            bool s1 = (m = CrossReference.IttKJL.Match(pn)).Success;
            if (!s1) m = CrossReference.IttKJ.Match(pn);
            series = s1 ? "KJL - Series I type, scoop proof, bayonet coupling" : "KJ - Series II type, low profile, bayonet coupling";
            f.Add(new(s1 ? "KJL" : "KJ", "Series Prefix", series));
            var st = m.Groups[1].Value;
            f.Add(new(st, "Shell Style", st switch
            {
                "0" => "Wall mounting receptacle", "2" => "Box mounting receptacle", "3" => "Wall mounting receptacle (back panel mounting)",
                "4" => "Thru bulkhead receptacle", "5" => "Box mounting receptacle (back panel mounting)", "6" => s1 ? "Straight plug, grounded" : "Straight plug",
                "G6" => "Straight plug, grounded", _ => "Jam nut receptacle"
            }));
            f.Add(new(m.Groups[2].Value, "Class", m.Groups[2].Value switch
            {
                "E" => "Environment resistant with rear accessory", "F" => "Environment resistant with strain relief accessory",
                "G" => "Environment resistant, space grade", "P" => "Environment resistant with straight potting cup accessory",
                "R" => "Environment resistant with full grommet seal, without rear accessory", _ => "Environment resistant (without rear accessory)"
            }));
            f.Add(new(m.Groups[3].Value, "Shell Size", $"Shell {m.Groups[3].Value}"));
            f.Add(new(m.Groups[4].Value, "Hardware Finish", CrossReference.IttFinish[m.Groups[4].Value]));
            f.Add(new(m.Groups[5].Value, "Contact Arrangement", $"{m.Groups[3].Value}-{m.Groups[5].Value}"));
            f.Add(new(m.Groups[6].Value, "Contact Style", m.Groups[6].Value switch { "P" => "Pin", "S" => "Socket", _ => "Pin-socket (thru bulkhead only)" }));
            f.Add(new(m.Groups[7].Value, "Polarizing Position", m.Groups[7].Value == "N" ? "Normal" : $"Alternate position {m.Groups[7].Value}"));
        }
        var mod = m.Groups[8].Value;
        if (mod != "") f.Add(new(mod, "Modification Code", mod switch
        {
            "L" => "Less contacts, not stamped on connector", "16" => "Outgassed, NASA space graded", "17" => "Clinch nuts installed",
            "27" => "Outgassed, standard connector", _ => "Black zinc cobalt, RoHS compliant"
        }));
        var tr = CrossReference.FromItt(pn);
        string? warn;
        if (tr.MilPn != null)
        {
            var cn = ConnectorLookup?.Invoke(tr.MilPn);
            string? baseNote = null;
            if (cn == null && tr.MilPn.StartsWith("D38999") && tr.MilPn[^2] is 'A' or 'B')
            {
                var basePn = tr.MilPn[..^2] + (tr.MilPn[^2] == 'A' ? "P" : "S") + tr.MilPn[^1];
                cn = ConnectorLookup?.Invoke(basePn);
                if (cn != null) baseNote = $"The database lists the with-contacts version {basePn}.";
            }
            f.Add(new(tr.MilPn, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database",
                      "Military nomenclature printed beside the Cannon nomenclature in the ITT catalog"));
            var zNote = pn.StartsWith("KJA") || pn.StartsWith("KJB") ? (m.Groups[4].Value == "Z" ? " Finish Z is listed on the Cannon side only; matched to D38999 class Z by description." : "") : "";
            bool seriesII = pn.StartsWith("KJ") && !pn.StartsWith("KJL") && !pn.StartsWith("KJA") && !pn.StartsWith("KJB");
            warn = cn == null && seriesII
                ? "Series II MS connectors are not in the database yet; the MS number is shown for reference."
                : baseNote != null ? baseNote + zNote
                : cn == null ? $"{tr.MilPn} is not in the database - check the layout and class." + zNote
                : zNote == "" ? null : zNote.Trim();
        }
        else warn = $"No MIL equivalent: {tr.WhyNot}.";
        return new DecodeResult(pn, "ITT Cannon", $"ITT Cannon {series} - commercial part", f, warn);
    }


    // Milnec TX / DL / DS / EV (commercial numbering for 38999 Series III / I / II and MIL-DTL-83723)
    private static DecodeResult DecodeMilnec(string pn)
    {
        var f = new List<DecodedField>();
        var tr = CrossReference.FromMilnec(pn);
        string fam = pn[..2] switch { "TX" => "TX - MIL-DTL-38999 Series III type", "DL" => "DL - MIL-DTL-38999 Series I type",
                                      "DS" => "DS - MIL-DTL-38999 Series II type", "BM" => "BM - MIL-DTL-26482 Series 2 type", "RS" => "RS - SAE-AS95234 reverse bayonet type (solder)", "RC" => "RC - SAE-AS95234 reverse bayonet type (crimp)", _ => "EV - MIL-DTL-83723 Series III type" };
        f.Add(new(pn[..(pn.StartsWith("EV") ? 4 : 4)], "Series / Shell Style", fam));
        var dash = pn.IndexOf("-R", StringComparison.Ordinal) > 0 || pn.Count(c => c == '-') > 1;
        if (dash) f.Add(new(pn[(pn.IndexOf('-', pn.IndexOf('-') + 1))..], "Kit Options", "Backshell / accessory kit suffix (not part of the connector equivalence)"));
        string? warn;
        if (tr.MilPn != null)
        {
            var cn = ConnectorLookup?.Invoke(tr.MilPn);
            f.Add(new(tr.MilPn, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database",
                      pn.StartsWith("EV") ? CrossReference.MilnecEvSource : pn[0] == 'R' ? CrossReference.MilnecRsSource : CrossReference.MilnecSource));
            warn = cn == null ? $"{tr.MilPn} is not in the database - check the layout and class."
                 : pn[0] == 'R' ? (pn[4] == 'T' ? "Finish T (nickel fluorocarbon polymer) matched to AS95234 finish X by description." : null)
                 : pn.StartsWith("EV") ? null
                 : pn.StartsWith("BM") ? "Finish matched by the catalog's descriptions (N electroless nickel = class L, W cadmium = class W). Class L is for space applications only per MIL-DTL-26482H."
                 : "Finish matched by the catalog's descriptions" + (pn.StartsWith("TX") ? "." : "; the MS class (T, or E for box mount) is not in the Milnec number and is assumed.");
        }
        else warn = $"No MIL equivalent: {tr.WhyNot}.";
        if (pn[0] == 'R')
        {
            var am = System.Text.RegularExpressions.Regex.Match(pn, @"(10SL|14S|16S|\d{2})-(\d{1,2})");
            if (am.Success && CrossReference.MilnecRsChartConflicts.TryGetValue($"{am.Groups[1].Value}-{int.Parse(am.Groups[2].Value)}", out var cf2))
                warn = (warn == null ? "" : warn + " ") + $"{cf2}, although the Milnec RS chart offers it.";
        }
        return new DecodeResult(pn, "Milnec", $"Milnec {fam} - commercial part", f, warn);
    }

    private static DecodeResult DecodeConesys(string pn)
    {
        var f = new List<DecodedField>();
        var (milPn, why, note) = CrossReference.FromConesys(pn);
        string fam = pn[2] switch { '1' => "MIL-DTL-38999 Series I", '2' => "MIL-DTL-38999 Series II", '3' => "MIL-DTL-38999 Series III",
                                    '5' => "MIL-DTL-5015 rear release", '7' => "MIL-DTL-26482 Series 2", _ => "MIL-DTL-83723 Series III" };
        f.Add(new(pn[..(pn.StartsWith("AE833") ? 7 : 5)], "Series / Shell Style", $"Conesys Aero-Electric - {fam}"));
        string? warn;
        if (milPn != null)
        {
            var cn = ConnectorLookup?.Invoke(milPn);
            f.Add(new(milPn, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database", CrossReference.ConesysSource));
            warn = ((note ?? "") + (cn == null ? $"{milPn} is not in the database - check the arrangement and class." : "")).Trim();
            if (warn == "") warn = null;
        }
        else warn = $"No MIL equivalent: {why}.";
        return new DecodeResult(pn, "Conesys", $"Conesys Aero-Electric {fam} - commercial part", f, warn);
    }

    private static DecodeResult DecodeDeutsch38999(string pn)
    {
        var f = new List<DecodedField>();
        var tr = CrossReference.FromDeutsch(pn);
        string fam = pn[..3] switch { "DTS" => "DTS - MIL-DTL-38999 Series III (aluminum / stainless)", "ACT" => "ACT - MIL-DTL-38999 Series III (composite)",
                                      "DIV" => "DIV - MIL-DTL-38999 Series IV", _ => "DJT - MIL-DTL-38999 Series I" };
        string src = pn[..3] switch { "DIV" => CrossReference.DeutschDivSource, "DJT" => CrossReference.DeutschDjtSource, _ => CrossReference.DeutschDtsSource };
        f.Add(new(pn[..Math.Min(pn.Length, pn.StartsWith("DJT") ? 5 : 5)], "Series / Shell Style", fam));
        string? warn;
        if (tr.MilPn != null)
        {
            var mil = tr.MilPn;
            var cn = ConnectorLookup?.Invoke(mil);
            // inserts below 10 are stored both ways in older rows (A7 / A07)
            if (cn == null && System.Text.RegularExpressions.Regex.Match(mil, @"^(D38999/\d\d[A-Z][A-Z])(\d)([A-Z]{2})$") is { Success: true } z)
            { var alt = $"{z.Groups[1].Value}0{z.Groups[2].Value}{z.Groups[3].Value}"; var c2 = ConnectorLookup?.Invoke(alt); if (c2 != null) { mil = alt; cn = c2; } }
            f.Add(new(mil, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database", src));
            var notes = new List<string>();
            if (cn == null) notes.Add($"{mil} is not in the database - check the arrangement (TE marks some inserts as not MIL spec) and class.");
            if (pn.StartsWith("DIV") && System.Text.RegularExpressions.Regex.IsMatch(pn, @"-(6139|6149)$")) notes.Add("Mod 6139 / 6149 = supplied less contacts (MIL callout adds -L/C).");
            if (pn.StartsWith("DIV") && pn[5] == 'E' && !System.Text.RegularExpressions.Regex.IsMatch(pn, @"-(023|6139)$")) notes.Add("DIV finish E is MIL class F; add mod 023 for class W (olive drab cadmium).");
            if (pn.StartsWith("DJT")) notes.Add("DJT class E (olive drab cadmium) = MS finish B, F = finish F; MS class T assumed (E for box mount MS27496 / MS27505).");
            warn = notes.Count > 0 ? string.Join(" ", notes) : null;
        }
        else warn = $"No MIL equivalent: {tr.WhyNot}.";
        return new DecodeResult(pn, "TE DEUTSCH", $"TE DEUTSCH {fam} - commercial part", f, warn);
    }

    // Manufacturer contact part number (Amphenol / Glenair / ITT Cannon) -> AS39029
    public static Func<string, (string Mil, string Maker, string Source)?>? ContactLookup { get; set; }
    private static DecodeResult DecodeMakerContact(string pn, (string Mil, string Maker, string Source) c)
    {
        var f = new List<DecodedField>
        {
            c.Maker == "Superseded number" ? new(pn, "Superseded Number", "Old MS / M39029 contact number, replaced by the AS39029 number below")
                                           : new(pn, "Manufacturer Part", $"{c.Maker} contact"),
            new(c.Mil, "AS39029 Equivalent", $"Open the Contacts page for {c.Mil} for wire range and tooling", c.Source),
        };
        return new DecodeResult(pn, "M39029", c.Maker == "Superseded number" ? "Superseded contact number" : $"{c.Maker} contact - commercial part number", f, null);
    }

    // BACC63 (Boeing standard) as printed in the Souriau 8D catalog
    // Boeing BACC63CM / CN stainless steel firewall connectors (MIL-DTL-83723 Series III family), from the Amphenol Pyle
    // "MIL-DTL-83723, Series III" catalog section: How to Order - Boeing Designation, quick-reference pages and insert chart.
    private static readonly System.Text.RegularExpressions.Regex Bacc63CmCn =
        new(@"^BACC63(CM|CN)(\d{2})([BD]?)(\d{2})([PS])([6789NY]?)(A?)$");
    // Boeing qualified insert arrangements (catalog insert chart, marked ***): contacts x size
    private static readonly Dictionary<string, (int n, string size, bool ms)> Bacc63CmCnInserts = new()
    {
        ["12-03"] = (3, "16", true), ["14-04"] = (4, "12", true), ["14-07"] = (7, "16", true), ["16-10"] = (10, "16", true),
        ["18-14"] = (14, "16", true), ["20-16"] = (16, "16", true), ["22-19"] = (19, "16", true), ["24-30"] = (30, "16", false), ["28-42"] = (42, "16", false)
    };
    private const string PyleCatalog = "Amphenol Aerospace Pyle catalog, MIL-DTL-83723 Series III section (How to Order - Boeing Designation, p. 31)";
    private static DecodeResult DecodeBacc63CmCn(string pn)
    {
        var f = new List<DecodedField>();
        if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^BACC63(BR|BT)"))
        {
            var now = pn.StartsWith("BACC63BR") ? "BACC63CM" : "BACC63CN";
            f.Add(new(pn[..8], "Boeing Standard", pn.StartsWith("BACC63BR") ? "Firewall plug - superseded" : "Firewall square flange receptacle - superseded", $"Superseded by {now}"));
            return new DecodeResult(pn, "BACC63", "Boeing BACC63 (superseded)", f,
                $"The Pyle catalog says {now} supersedes {pn[..8]} but does not give the {pn[..8]} part number format, so the rest of the number is not decoded. Source: {PyleCatalog}.");
        }
        var m = Bacc63CmCn.Match(pn);
        if (!m.Success)
            return new DecodeResult(pn, "BACC63", "Boeing BACC63", f, "Does not follow BACC63[CM|CN][shell][B|D or none][insert][P|S][N|6|7|8|9|Y][A or none], e.g. BACC63CM18B14P8A.");
        string sty = m.Groups[1].Value, shell = m.Groups[2].Value, mod = m.Groups[3].Value, ins = m.Groups[4].Value,
               ct = m.Groups[5].Value, key = m.Groups[6].Value, opt = m.Groups[7].Value, arr = $"{shell}-{ins}";
        var warn = new List<string>();
        f.Add(new("BACC63", "Boeing Standard", "Boeing BACC63 firewall connector"));
        f.Add(new(sty, "Shell Style", sty == "CM" ? "Threaded, non-decoupling plug, stainless steel firewall" : "Threaded, square flange receptacle, stainless steel firewall",
                  sty == "CM" ? "Supersedes BACC63BR. Pyle lists it as a Boeing special on its M83723/95-/97 non-decoupling plug page" : "Supersedes BACC63BT. Pyle lists it as a Boeing special on its M83723/82-/83 square flange receptacle page"));
        f.Add(new(shell, "Shell Size", $"Shell {shell}"));
        f.Add(new(mod == "" ? "(none)" : mod, "Shell Modification", mod switch
        {
            "B" => "360\u00b0 accessory teeth per MS3155, plug and receptacle",
            "D" => "360\u00b0 accessory teeth per MS3155, EMI grounding spring on plug only",
            _ => "Accessory teeth per MIL-DTL-83723 Series III (normally 3 teeth)"
        }));
        if (Bacc63CmCnInserts.TryGetValue(arr, out var ia))
            f.Add(new(ins, "Insert Arrangement", $"{arr}: {ia.n} contacts, size {ia.size}", ia.ms ? "Boeing qualified arrangement" : "Boeing qualified arrangement; the catalog marks it \"not an MS layout\""));
        else
        {
            f.Add(new(ins, "Insert Arrangement", $"{arr}"));
            warn.Add($"NOT QUALIFIED: {arr} is not one of the Boeing qualified arrangements (12-03, 14-04, 14-07, 16-10, 18-14, 20-16, 22-19, 24-30, 28-42).");
        }
        f.Add(new(ct, "Contact Type", ct == "P" ? "Pin contacts (crimp), gold plated per SAE AS39029" : "Socket contacts (crimp), gold plated per SAE AS39029"));
        if (key == "") warn.Add("No keying letter: the catalog says to use N for normal keying.");
        f.Add(new(key == "" ? "(none)" : key, "Keying", key switch { "N" => "Normal", "" => "Not given", _ => $"Alternate keying position {key} (rotation of the master key/keyway)" }));
        f.Add(new(opt == "" ? "(none)" : opt, "Contacts Option", opt == "A" ? "With contacts and sealing plugs" : "Without contacts and sealing plugs"));
        var bsk = string.Join(" ", new[] { "BSK", sty == "CM" ? "-12" : "-17", mod == "B" ? "E" : mod == "D" ? "F" : "", arr, ct, opt == "A" ? "D" : "E",
                                            key is "" or "N" ? "" : key == "Y" ? "Y" : "0" + key, "Y126" }.Where(x => x != ""));
        f.Add(new(bsk, "Pyle Commercial Equivalent", "Pyle BSK firewall connector qualified to Boeing, with variation Y126 (contact marking, required with BACC63CM/CN)",
                  "Fields from the catalog's Boeing and commercial ordering tables, spaced as the catalog prints them; confirm the exact part number with Amphenol before ordering"));
        warn.Add($"Decoded from the {PyleCatalog}. Confirm the exact part against the Boeing BACC63 standard.");
        return new DecodeResult(pn, "BACC63", "Boeing BACC63CM/CN (MIL-DTL-83723 Series III family)", f, string.Join(" ", warn));
    }

    private static DecodeResult DecodeBacc63(string pn)
    {
        if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^BACC63(CM|CN|BR|BT)")) return DecodeBacc63CmCn(pn);
        var f = new List<DecodedField>();
        var m = CrossReference.Bacc63.Match(pn);
        if (!m.Success)
            return new DecodeResult(pn, "BACC63", "Boeing BACC63", f, "Does not follow the pattern BACC63[CT|CU|DB|DC][shell][code]-[layout][P|S][orientation][H], e.g. BACC63CT13-98PN.");
        string fam = m.Groups[1].Value, shell = m.Groups[2].Value, code = m.Groups[3].Value, lay = m.Groups[4].Value,
               ct = m.Groups[5].Value, ori = m.Groups[6].Value, h = m.Groups[7].Value;
        f.Add(new($"BACC63{fam}", "Boeing Standard", CrossReference.BaccFamilies[fam]));
        f.Add(new(shell, "Shell Size", $"Shell {shell}"));
        if (fam is "CT" or "CU")
            f.Add(new(code == "" ? "-" : code, "Plating & Grounding", code switch
            {
                "G" => "Nickel plated, grounded", "D" => "Cadmium plated, ungrounded",
                "C" => "Cadmium plated, grounded (CT plug only)", _ => "Nickel plated, ungrounded"
            }));
        if (code == "C" && fam != "CT")
            return new DecodeResult(pn, "BACC63", "Boeing BACC63", f, "Finish code C (cadmium, grounded) is listed for the CT plug only.");
        f.Add(new(lay, "Contact Layout", $"Layout {shell}-{lay} (per BACC63)"));
        f.Add(new(ct, "Contact Type", ct == "P" ? "Pin" : "Socket"));
        f.Add(new(ori, "Orientation", ori == "N" ? "Normal" : $"Alternate position {ori}"));
        f.Add(new(h == "" ? "(none)" : "H", "Contacts", h == "" ? "Supplied with contacts" : "Without contacts and without filler plugs"));
        return new DecodeResult(pn, "BACC63", "Boeing BACC63 (Souriau 8D family)", f,
            "Decoded from the BACC63 ordering pages in the Souriau 8D and Amphenol Aerospace 38999 catalogs. Confirm the exact part against the Boeing BACC63 standard.");
    }

    // Molex Mini-Fit Jr. / MLX (commercial). Molex part numbers carry no field codes, so the decoder reads the
    // listed part from the database. Accepts 39-01-2020, 39012020 or 0039012020.
    private static readonly System.Text.RegularExpressions.Regex MolexRx =
        new(@"^(00)?(39-?0[0-3]-?\d{4}|50-?84-?[12]\d{3}|02-?08-?[12]00[24]|46999-?\d{4})$");

    private static DecodeResult DecodeMolex(string raw)
    {
        var d = raw.Replace("-", "");
        if (d.Length == 10 && d.StartsWith("00")) d = d[2..];
        var pn = d.StartsWith("46999") ? $"46999-{d[5..]}" : $"{d[..2]}-{d[2..4]}-{d[4..]}";
        var f = new List<DecodedField>();
        string? warn = pn != raw ? $"Read as Molex {pn}." : null;
        var terminals = new Dictionary<string, (string spec, string desc)>
        {
            ["39-00-0039"] = ("Molex Mini-Fit Jr.", "Female terminal, 24-18 AWG, for receptacle housings 39-01-20x0. Crimp tool 63819-0900, extraction tool 11-03-0044"),
            ["39-00-0041"] = ("Molex Mini-Fit Jr.", "Male terminal, 24-18 AWG, for plug housings 39-01-20x1 and 39-01-30x3. Crimp tool 63819-0900, extraction tool 11-03-0044"),
            ["02-08-1002"] = ("Molex MLX", "Socket terminal, 20-14 AWG, for plug bodies 50-84-1xx0. Crimp tool 64016-0204, extraction tool 11-01-0168"),
            ["02-08-2004"] = ("Molex MLX", "Pin terminal, 20-14 AWG, for cap bodies 50-84-2xx0. Crimp tool 64016-0204, extraction tool 11-01-0168"),
        };
        if (terminals.TryGetValue(pn, out var t))
        {
            f.Add(new(pn, "Terminal", t.desc));
            return new DecodeResult(pn, t.spec, t.spec + " - commercial part, not mil-spec", f, warn);
        }
        var c = ConnectorLookup?.Invoke(pn);
        if (c == null)
            return new DecodeResult(pn, "Molex", "Molex - commercial part", f,
                $"Molex {pn} is not in the database. Molex part numbers have no field codes, so only listed parts can be decoded.");
        f.Add(new(pn, "Part", $"{c.ConnectorType}: {c.ShellStyle}", c.Series));
        f.Add(new(c.InsertArrangement ?? "", "Circuits", $"{c.ContactCount} circuits"));
        f.Add(new(c.ContactType == "S" ? "Socket/female" : "Pin/male", "Terminals", c.ContactType == "S" ? "Female (socket) terminals" : "Male (pin) terminals"));
        return new DecodeResult(pn, c.Spec ?? "Molex", (c.Spec ?? "Molex") + " - commercial part, not mil-spec", f, warn);
    }

    // Samtec mini mate (.100" / 2.54 mm pitch) - commercial parts, from Samtec catalog F-226 ordering pages.
    private static readonly System.Text.RegularExpressions.Regex SamtecRx =
        new(@"^(IPD1|IPM1|IPR1|IPL1|IPT1|IPS1|MMSDT?|MMSST?|MMTDT?|MMTST?|MRTDT?|CC79[LR]|T1M74-[LR])-");

    private static DecodeResult DecodeSamtec(string pn)
    {
        const string spec = "Samtec Mini Mate";
        var f = new List<DecodedField>();
        var p = pn.Split('-').ToList();
        string Plate(string c) => c switch
        {
            "F" => "Gold flash on contact, tin on tail",
            "L" => "10 µin (0.25 µm) gold on contact, tin on tail",
            _ => "Unknown plating option"
        };
        string Rows(string c) => c switch { "S" => "Single row", "D" => "Double row", "SH" => "Single row horizontal (-02 lead style only)", _ => "Unknown row option" };
        DecodeResult Done(string? warn = null) =>
            new(pn, spec, "Samtec mini mate (.100\" pitch) - commercial part, not mil-spec", f, warn);
        DecodeResult Bad(string pattern) => Done($"Does not follow the Samtec ordering pattern {pattern}.");
        bool Size(string n, params string[] ok) => ok.Contains(n);
        string[] std = { "02", "03", "04", "05", "06", "08", "10", "12", "15", "16", "20", "25" };

        var series = p[0];
        if (series == "T1M74") series = $"T1M74-{p[1]}";

        switch (series)
        {
            case "IPD1":
            {
                // IPD1-nn-S|D[-K][-M]
                if (p.Count < 3 || p.Count > 5) return Bad("IPD1-[positions]-[S|D][-K][-M]");
                f.Add(new("IPD1", "Series", "Socket housing, crimp, loose body (cable end of MMSD/MMSS)", "Uses CC79 socket contacts; mates with IPL1 board headers (not IPT1)"));
                f.Add(new(p[1], "Positions per Row", $"{p[1].TrimStart('0')} per row", Size(p[1], std) ? null : "Not a standard size - confirm with Samtec"));
                f.Add(new(p[2], "Row Option", Rows(p[2])));
                foreach (var o in p.Skip(3))
                    f.Add(new(o, o == "K" ? "Polarization" : o == "M" ? "Latch" : "Option",
                        o == "K" ? "Keyed polarization" : o == "M" ? "Metal latch (blank = plastic latch)" : "Unknown option"));
                return Done(p[2] is "S" or "D" ? null : "Row option must be S or D.");
            }
            case "IPM1":
            case "IPR1":
            {
                if (p.Count != 3) return Bad($"{series}-[positions]-{(series == "IPR1" ? "D" : "[S|D]")}");
                f.Add(new(series, "Series", series == "IPM1" ? "Pin housing, crimp, loose body (cable end of MMTD/MMTS)"
                                                             : "Panel mount pin housing, crimp, loose body (cable end of MRTD)",
                          "Uses T1M74 pin contacts; mates with IPD1 (MMSD) cable ends"));
                f.Add(new(p[1], "Positions per Row", $"{p[1].TrimStart('0')} per row"));
                f.Add(new(p[2], "Row Option", Rows(p[2])));
                return Done(series == "IPR1" && p[2] != "D" ? "IPR1 is double row only." : null);
            }
            case "IPL1":
            {
                // IPL1-1nn-01|02-F|L-S|SH|D[-RA|-RE1][-K][-TR|-FR]
                if (p.Count < 5 || p[1].Length != 3 || p[1][0] != '1') return Bad("IPL1-1[positions]-[01|02]-[F|L]-[S|SH|D][-RA|-RE1][-K][-TR|-FR]");
                f.Add(new("IPL1", "Series", "Wire-to-board terminal (pin) header", "Cable mates MMSD/MMSS/MMSDT/MMSST (IPD1 housing)"));
                f.Add(new(p[1], "Positions per Row", $"{p[1][1..].TrimStart('0')} per row", "Leading 1 is fixed in the part number"));
                f.Add(new(p[2], "Lead Style", p[2] == "01" ? "Through-hole" : p[2] == "02" ? "Surface mount" : "Unknown lead style"));
                f.Add(new(p[3], "Plating", Plate(p[3])));
                f.Add(new(p[4], "Row Option", Rows(p[4])));
                var warn = new List<string>();
                foreach (var o in p.Skip(5))
                {
                    f.Add(new(o, "Option", o switch
                    {
                        "RA" => "Right-angle (-01 lead style only)",
                        "RE1" => "Right-angle elevated (-01 lead style only; -K required)",
                        "K" => "Keyed polarization",
                        "TR" => "Tape & reel with pick & place pad (-02 lead style only)",
                        "FR" => "Full reel tape & reel with pick & place pad (-02 lead style only)",
                        _ => "Unknown option"
                    }));
                    if (o is "RA" or "RE1" && p[2] != "01") warn.Add($"-{o} requires the -01 lead style");
                    if (o is "TR" or "FR" && p[2] != "02") warn.Add($"-{o} requires the -02 lead style");
                }
                if (p[4] == "SH" && p[2] != "02") warn.Add("-SH requires the -02 lead style");
                if (p.Contains("RE1") && !p.Contains("K")) warn.Add("-K is a required callout with -RE1");
                return Done(warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
            }
            case "IPT1":
            case "IPS1":
            {
                if (p.Count < 5 || p[1].Length != 3 || p[1][0] != '1') return Bad($"{series}-1[positions]-[lead style]-L-D[-RA|-VS][options]");
                f.Add(new(series, "Series", series == "IPT1" ? "Shrouded power terminal strip (pins), board-to-board" : "Shrouded power socket strip, board-to-board",
                          series == "IPT1" ? "Board mate IPS1" : "Board mate IPT1"));
                f.Add(new(p[1], "Positions per Row", $"{p[1][1..].TrimStart('0')} per row, double row", "Leading 1 is fixed in the part number"));
                f.Add(new(p[2], "Lead Style", series == "IPS1" ? "Fixed (-01)" : $"Lead style -{p[2]} (sets mated height; see Samtec chart)"));
                int i = 3;
                if (p.Count > i && p[i] is "L") { f.Add(new("L", "Plating", Plate("L"))); i++; }
                if (p.Count > i && p[i] is "D") { f.Add(new("D", "Row", "Double row (fixed)")); i++; }
                var warn = new List<string>();
                bool vs = p.Contains("VS");
                foreach (var o in p.Skip(i))
                {
                    f.Add(new(o, "Option", o switch
                    {
                        "RA" => "Right-angle", "VS" => "Surface mount (vertical)",
                        "A" => "Alignment pin (-VS only, not with -LC)", "LC" => "Locking clip (-VS only)",
                        "K" => "Polyimide pick & place pad (-VS only)", "TR" => "Tape & reel (-VS only)", "FR" => "Full reel tape & reel (-VS only)",
                        _ => "Unknown option"
                    }));
                    if (o is "A" or "LC" or "K" or "TR" or "FR" && !vs) warn.Add($"-{o} is -VS only");
                }
                if (p.Contains("A") && p.Contains("LC")) warn.Add("-A and -LC cannot be combined");
                if ((p.Contains("RA") || vs) && p[2] != "01") warn.Add("-RA and -VS require the -01 lead style");
                return Done(warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
            }
            case "CC79L":
            case "CC79R":
            {
                if (p.Count != 4) return Bad("CC79L|CC79R-[2630|2024]-01-[F|L]");
                f.Add(new(series, "Contact", series == "CC79L" ? "Socket contact, loose" : "Socket contact, full reel (12,000 per reel)", "For IPD1 housings (MMSD/MMSS)"));
                f.Add(new(p[1], "Wire Gauge", p[1] == "2630" ? "26 to 30 AWG" : p[1] == "2024" ? "20 to 24 AWG" : "Unknown"));
                f.Add(new(p[2], "Fixed", "01"));
                f.Add(new(p[3], "Plating", Plate(p[3])));
                return Done();
            }
            case "T1M74-L":
            case "T1M74-R":
            {
                if (p.Count != 4) return Bad("T1M74-L|R-[01|02]-[F|L]");
                f.Add(new(series, "Contact", p[1] == "L" ? "Pin contact, loose" : "Pin contact, full reel (15,300 per reel)", "For IPM1 / IPR1 housings (MMTD/MMTS, MRTD)"));
                f.Add(new(p[2], "Wire Gauge", p[2] == "01" ? "26 to 30 AWG" : p[2] == "02" ? "20 to 24 AWG" : "Unknown"));
                f.Add(new(p[3], "Plating", Plate(p[3])));
                return Done();
            }
            default:
            {
                // Cable assemblies: MMSD/MMSS(T), MMTD/MMTS(T): series-nn-gauge-plating-length-S|D[-option]; MRTD(T): no end option
                bool mrt = series.StartsWith("MRT");
                if (p.Count < (mrt ? 5 : 6)) return Bad($"{series}-[positions]-[AWG]-[plating]-[length]{(mrt ? "[-L1|-L4]" : "-[S|D][-options]")}");
                bool dbl = series[3] == 'D';
                bool teflon = series.EndsWith("T");
                string end = series.StartsWith("MMS") ? "socket ends (IPD1 housing)" : series.StartsWith("MMT") ? "pin ends (IPM1 housing)" : "panel mount pin end (IPR1 housing)";
                f.Add(new(series, "Series", $"Cable assembly, {(dbl ? "double" : "single")} row, {(teflon ? "blue Teflon fluoropolymer" : "PVC")} cable, {end}"));
                f.Add(new(p[1], "Positions per Row", $"{p[1].TrimStart('0')} per row"));
                f.Add(new(p[2], "Wire Gauge", p[2].EndsWith("C") ? $"{p[2][..^1]} AWG, color coded cable (pin 1 brown, 2 red, 3 orange ... 10 black, repeat)" : $"{p[2]} AWG"));
                f.Add(new(p[3], "Plating", Plate(p[3])));
                f.Add(new(p[4], "Assembly Length", $"{p[4]} in", "±.125\" (3.18 mm)"));
                foreach (var o in p.Skip(5))
                    f.Add(new(o, "Option", o switch
                    {
                        "S" => "Single ended", "D" => "Double ended", "K" => "Keyed polarization", "M" => "Metal latches (single ended)",
                        "LUS" => "Plastic latch up, straight", "LDS" => "Plastic latch down, straight",
                        "LUX" => "Plastic latch up, crossed", "LDX" => "Plastic latch down, crossed",
                        "MUS" => "Metal latch up, straight", "MDS" => "Metal latch down, straight",
                        "MUX" => "Metal latch up, crossed", "MDX" => "Metal latch down, crossed",
                        "TUS" => "Socket on end 2, latch up", "TDS" => "Socket on end 2, latch down",
                        "L1" => "Plastic transfer latch up, straight", "L4" => "Plastic transfer latch down, straight",
                        _ => "Unknown option"
                    }));
                return Done();
            }
        }
    }

    // MIL-DTL-38999 Series I / II MS part numbers.
    // PIN: MS<sheet> <class> <shell> <finish> <arrangement> <contact> [polarization]   e.g. MS27466T23B35SD
    // Sources: MIL-C-38999J 1.2.1 and 3.4.3a; MIL-DTL-38999M w/Amd 2 1.3a, 1.4.1, 6.1.1d; Conesys and TE DEUTSCH Series I
    // catalogs; Amphenol, Socapex and ITT Cannon Series II military nomenclature pages; NASA NEPP Series I & II page.
    private static readonly Dictionary<string, (string series, string style)> MS38999Sheets = new()
    {
        ["MS27466"] = ("Series I", "Wall mount receptacle, front panel mount"),
        ["MS27467"] = ("Series I", "Straight plug with EMI grounding fingers"),
        ["MS27468"] = ("Series I", "Jam nut receptacle"),
        ["MS27656"] = ("Series I", "Wall mount receptacle, rear panel mount"),
        ["MS27496"] = ("Series I", "Box mount receptacle, front panel mount"),
        ["MS27505"] = ("Series I", "Box mount receptacle, rear panel mount"),
        ["MS27469"] = ("Series I", "Wall mount receptacle, hermetic, solder type (class Y)"),
        ["MS27652"] = ("Series I", "Wall mount receptacle, crimp, classes E and T (inactive for new design after 13 Aug 1974, use MS27466)"),
        ["MS27653"] = ("Series I", "Straight plug, crimp, classes E and T (inactive for new design after 13 Aug 1974, use MS27467)"),
        ["MS27654"] = ("Series I", "Back panel wall mount receptacle, crimp, classes E and T (inactive for new design after 20 Feb 1978, use MS27656)"),
        ["MS27661"] = ("Series I", "Lanyard release plug, fail-safe, crimp, classes E and T"),
        ["MS27662"] = ("Series I", "Thru-bulkhead receptacle, class E, feed-through contacts"),
        ["MS27475"] = ("Series II", "Wall mount receptacle, hermetic, solder type (class Y)"),
        ["MS27476"] = ("Series II", "Box mount receptacle, hermetic, solder type (class Y)"),
        ["MS27479"] = ("Series II", "Wall mount receptacle, crimp, classes E and T (inactive for new design after 27 Jun 2012, use MS27472)"),
        ["MS27515"] = ("Series I", "Wall mount receptacle, back panel mount, class E (MS27515C: inactive for new design after 7 Jul 1971, use MS27656)"),
        ["MS27470"] = ("Series I", "Jam nut receptacle, hermetic"),
        ["MS27471"] = ("Series I", "Solder mount receptacle, hermetic"),
        ["MS27472"] = ("Series II", "Wall mount receptacle"),
        ["MS27473"] = ("Series II", "Straight plug"),
        ["MS27474"] = ("Series II", "Jam nut receptacle"),
        ["MS27484"] = ("Series II", "Straight plug with EMI grounding fingers"),
        ["MS27497"] = ("Series II", "Wall mount receptacle, back panel mount"),
        ["MS27499"] = ("Series II", "Box mount receptacle, front panel mount"),
        ["MS27513"] = ("Series II", "Box mount receptacle with grommet"),
        ["MS27508"] = ("Series II", "Box mount receptacle, rear panel mount"),
        ["MS27500"] = ("Series II", "Plug with 90 deg backshell (class E)"),
        ["MS27480"] = ("Series II", "Straight plug, crimp, classes E and T (MS27480H: inactive for new design after 27 Jun 2012, use MS27473)"),
        ["MS27477"] = ("Series II", "Jam nut receptacle, hermetic"),
        ["MS27478"] = ("Series II", "Solder mount receptacle, hermetic"),
    };


    // D38999/28H w/Amd 2 (hex nut, series III and IV), /32E w/Amd 3 (plug cover, series III), /33E w/Amd 3 (receptacle cover, series III)
    // MIL-DTL-38999/9B w/Amendment 1 (series I) and /10B w/Amendment 2 (series II): dummy stowage receptacles.
    // Dimensions read from figure 1 of each sheet; the sheets print the PIN with the M38999 prefix (M38999/9-11B, M38999/10-10B).
    private static DecodeResult DecodeM38999Dummy(string pn)
    {
        var w = new List<string>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^([MD])38999/(9|10)(-?)(\d{1,2})?([A-Z])?$");
        bool s1 = pn.Length > 7 && pn[7] == '9';
        string sheet = s1 ? "M38999/9" : "M38999/10";
        string src = s1 ? "MIL-DTL-38999/9B w/Amendment 1 (20 Oct 2017), validated by Notice 1 (9 Feb 2023)" : "MIL-DTL-38999/10B w/Amendment 2 (11 Aug 2022)";
        var f = new List<DecodedField> { new(sheet, "Specification Sheet",
            s1 ? "Dummy stowage receptacle, series I (MIL-DTL-27599 series I and MIL-DTL-38999 series I) - parks and seals an unmated plug"
               : "Dummy stowage receptacle, series II (MIL-DTL-27599 series II and MIL-DTL-38999 series II) - parks and seals an unmated plug", src) };
        if (!m.Success || !m.Groups[4].Success)
            return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 dummy stowage receptacle", f, $"Does not follow {sheet}-<shell size><finish>, e.g. {(s1 ? "M38999/9-11B" : "M38999/10-10B")} (sheet PIN example).");
        if (m.Groups[1].Value == "D") w.Add($"the sheet and QPL-38999 print this PIN with the M38999 prefix ({sheet}-...), not D38999");
        if (m.Groups[3].Value == "") w.Add("the sheet requires a dash between the sheet number and the shell size");
        string sh = m.Groups[4].Value.TrimStart('0'), fin = m.Groups[5].Value;
        if (m.Groups[4].Value.StartsWith("0")) w.Add("the sheet's PIN example shows no leading zero on the shell size");
        bool shellOk = s1 ? new[] { "9", "11", "13", "15", "17", "19", "21", "23", "25" }.Contains(sh) : new[] { "8", "10", "12", "14", "16", "18", "20", "22", "24" }.Contains(sh);
        if (s1)
        {
            var d = new Dictionary<string, (string r, string s, string x, string y)> {
                ["9"] = (".3595", ".938", "77", "113"), ["11"] = (".406", "1.031", "67", "123"), ["13"] = (".453", "1.125", "63", "127"),
                ["15"] = (".4845", "1.219", "61", "129"), ["17"] = (".531", "1.312", "65", "125"), ["19"] = (".578", "1.438", "65", "125"),
                ["21"] = (".625", "1.562", "65", "125"), ["23"] = (".6875", "1.688", "69", "121"), ["25"] = (".750", "1.812", "69", "121") };
            if (d.TryGetValue(sh, out var v))
            {
                int n = int.Parse(sh);
                string k = n <= 19 ? ".085" : ".115", mm = n <= 19 ? ".727" : ".697", t = n <= 21 ? ".128" : ".147";
                f.Add(new(m.Groups[4].Value, "Shell Size", $"Shell size {sh}: flange S {v.s} \u00b1.020 square, mounting holes {v.r} BSC from center (R), T dia {t} +.010/-.005 (4 holes)",
                          $"K {k} +.015/-.000, M {mm} \u00b1.010, J .567 +.010/-.015; detail A angles X {v.x}\u00b0, Y {v.y}\u00b0 (TP) - /9B figure 1"));
            }
            else { f.Add(new(m.Groups[4].Value, "Shell Size", $"Shell size {sh} - not listed")); w.Add("/9B lists shell sizes 9 to 25 (odd, series I)"); }
        }
        else
        {
            var d = new Dictionary<string, (string r, string s, string x, string y)> {
                ["8"] = (".297", ".828", "82", "118"), ["10"] = (".3595", ".954", "72", "128"), ["12"] = (".406", "1.047", "68", "132"),
                ["14"] = (".453", "1.141", "66", "134"), ["16"] = (".4845", "1.234", "70", "130"), ["18"] = (".531", "1.328", "70", "130"),
                ["20"] = (".578", "1.453", "70", "130"), ["22"] = (".625", "1.578", "74", "126"), ["24"] = (".6875", "1.703", "74", "126") };
            if (d.TryGetValue(sh, out var v))
            {
                string t = sh == "24" ? ".147" : ".120";
                f.Add(new(m.Groups[4].Value, "Shell Size", $"Shell size {sh}: flange S {v.s} max square, mounting holes {v.r} BSC from center (R), T dia {t} +.010/-.005 (4 holes)",
                          $"Detail A angles X {v.x}\u00b0, Y {v.y}\u00b0 (TYP) - /10B figure 1"));
                if (sh == "8") w.Add("the sheet's only PIN example is shell 10, so it does not show whether shell 8 is written 8 or 08");
            }
            else { f.Add(new(m.Groups[4].Value, "Shell Size", $"Shell size {sh} - not listed")); w.Add("/10B lists shell sizes 8 to 24 (even, series II)"); }
        }
        string okFin = s1 ? "BTZ" : "B";
        if (fin == "") { f.Add(new("(none)", "Finish", "Missing - the PIN ends with the finish letter")); w.Add("no finish letter"); }
        else
        {
            f.Add(new(fin, "Finish", fin switch
            {
                "B" => "Aluminum alloy, olive drab cadmium (conductive)",
                "T" => "Aluminum alloy, nickel fluorocarbon polymer (conductive)",
                "Z" => "Aluminum alloy, zinc-nickel (conductive)",
                _ => $"{fin} - not a finish on this sheet"
            }, s1 ? "/9B: aluminum alloy per MIL-DTL-38999 with finishes B, T or Z" : "/10B: aluminum alloy per MIL-DTL-38999 with finish B (the only finish on the sheet)"));
            if (!okFin.Contains(fin)) w.Add($"finish {fin} is not on {(s1 ? "/9B (B, T, Z)" : "/10B (B only)")}");
        }
        f.Add(new("Mates", "Mates With", s1 ? "MS27467, MS27653 and MS27661 plugs of the same shell size, any polarization" : "MS27473, MS27480, MS27484 and MS27500 plugs of the same shell size, any polarization",
                  (s1 ? "/9B" : "/10B") + " requirements (\"Fits all polarization positions\")"));
        f.Add(new("Build", "Construction", "No insert or contacts; solid flange with a non-corrosive silicone or fluorosilicone sealing gasket",
                  s1 ? "Air leakage no more than 1 atmospheric cubic inch per hour at 10 psi, mated to a plug with its contacts or insert removed (EIA-364-02, 10 s minimum)" : "Qualified by dynamic salt spray, altitude immersion, coupling torque and coupling pin strength"));
        var q = shellOk && fin != "" ? Qpl24308Lookup?.Invoke($"{sheet}-{sh}{fin}") ?? new() : new();
        foreach (var (s, mf) in q) f.Add(new(mf, "Qualified Source", s, "QPL-38999 Supplemental Information Sheet (29 Oct 2026); the listing gives finishes only, not shell sizes"));
        if (q.Count == 0 && shellOk && fin != "" && okFin.Contains(fin)) w.Add($"no qualified source on QPL-38999 lists finish {fin} for {sheet}");
        return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 dummy stowage receptacle", f, w.Count > 0 ? "Note: " + string.Join("; ", w) + "." : null);
    }

    private static DecodeResult DecodeD38999Acc(string pn)
    {
        var w = new List<string>();
        if (pn.StartsWith("D38999/28"))
        {
            var f = new List<DecodedField> { new("D38999/28", "Specification Sheet", "Nut, hexagon, connector mounting (jam nut), series III and IV, metric", "MIL-DTL-38999/28H w/Amendment 2 (11 Aug 2022)") };
            var m = System.Text.RegularExpressions.Regex.Match(pn[9..], @"^-(\d{1,2})([A-Z])(-C)?$");
            if (!m.Success) return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", f, "Does not follow D38999/28-<dash><finish>[-C], e.g. D38999/28-11F-C (/28H PIN example).");
            var dash = new Dictionary<int, (string s3, string s4, string thd, string hex)>
            {
                [1] = ("9", "-", "M17X1-6H (modified minor dia 16.04-16.15 mm)", "21.82-24.00"), [2] = ("11", "-", "M20X1-6H (modified minor dia 19.07-19.15 mm)", "24.99-27.00"),
                [3] = ("13", "11", "M25X1-6H", "29.77-32.00"), [4] = ("15", "13", "M28X1-6H", "32.91-36.00"), [5] = ("-", "15", "M31X1-6H", "39.26-41.00"),
                [6] = ("17", "-", "M32X1-6H", "36.12-37.00"), [7] = ("-", "17", "M34X1-6H", "39.25-41.00"), [8] = ("19", "-", "M35X1-6H", "39.25-41.00"),
                [9] = ("21", "19", "M38X1-6H", "42.47-46.00"), [10] = ("23", "21", "M41X1-6H", "45.61-50.00"), [11] = ("25", "23", "M44X1-6H", "49.25-51.23"),
                [12] = ("-", "25", "M47X1-6H", "53.54-55.00"),
            };
            int d = int.Parse(m.Groups[1].Value);
            if (dash.TryGetValue(d, out var di))
                f.Add(new("-" + d, "Dash Number", $"Series III shell {di.s3}; series IV shell {di.s4} (MIL-DTL-38999/43 and /44 only); thread {di.thd}; hex across flats {di.hex} mm; thickness 4.54 +0.29 mm", "/28H figure 1"));
            else { f.Add(new("-" + d, "Dash Number", "Not listed (dash numbers are -1 to -12)")); w.Add("/28H lists dash numbers 1 to 12"); }
            string fin = m.Groups[2].Value;
            f.Add(new(fin, "Finish", fin switch
            {
                "C" => "Aluminum alloy, anodic (nonconductive) - for connector class C", "F" => "Aluminum alloy, electroless nickel (conductive) - for classes F, G, R",
                "W" => "Aluminum alloy, olive drab cadmium over underplate (conductive) - for class W", "T" => "Aluminum alloy, nickel fluorocarbon polymer, non-reflective (conductive) - for class T",
                "Z" => "Aluminum alloy, zinc nickel, non-reflective (conductive) - for class Z", "K" => "Corrosion resistant steel, passivated (conductive) - for classes K, H, Y",
                "N" => "Corrosion resistant steel, electrodeposited nickel (conductive) - for classes N, S, L", "J" => "Resin, olive drab cadmium over underplate (conductive) - for class J",
                "M" => "Resin, electroless nickel (conductive) - for class M", "V" => "Resin, unplated (no finish) - for classes J and M", _ => $"{fin} - not in /28H table I"
            }, "/28H table I"));
            if (!"CFWTZKNJMV".Contains(fin)) w.Add($"finish {fin} is not in /28H table I");
            bool crimp = m.Groups[3].Success;
            f.Add(new(crimp ? "-C" : "(none)", "Safety Wire Holes", crimp ? "Crimped edge safety wire openings (alternate design)" : "Standard drilled safety wire holes", "/28H note 5"));
            return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", f, w.Count > 0 ? "Note: " + string.Join("; ", w) + "." : null);
        }
        bool plug = pn.StartsWith("D38999/32");
        string sheet = plug ? "/32E" : "/33E";
        var g = new List<DecodedField> { new(pn[..9], "Specification Sheet", plug ? "Protective cover for series III plugs (screws into the plug coupling nut, A thread 2A)" : "Protective cover for series III receptacles (internal A thread 2B)", $"MIL-DTL-38999{sheet} w/Amendment 3 (11 Aug 2022)") };
        var mm = System.Text.RegularExpressions.Regex.Match(pn[9..], @"^(AA-|AB-|[A-Z])(\d{1,2})([A-Z])$");
        if (!mm.Success) return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", g, $"Does not follow {pn[..9]}<class><shell size><style>, e.g. {pn[..9]}W15R.");
        string cls = mm.Groups[1].Value.TrimEnd('-'), sh = mm.Groups[2].Value, st = mm.Groups[3].Value;
        g.Add(new(cls, "Class", D38999Class(cls) + " - the cover's base material and finish follow the connector class", "MIL-DTL-38999N table II; " + sheet + " requirements"));
        if (cls.Length > 1 ? cls is not ("AA" or "AB") : !"CFGHJKLMNRSTVWYZ".Contains(cls)) w.Add($"class {cls} is not a series III class");
        if (cls == "F") w.Add("class F is not for Navy use and is inactive for Air Force new design (" + sheet + ")");
        if (plug && "HNY".Contains(cls) && cls.Length == 1) w.Add($"class {cls} is a hermetic (receptacle) class; /32 covers plugs");
        var thd = new Dictionary<string, string> { ["9"] = ".6250", ["11"] = ".7500", ["13"] = ".8750", ["15"] = "1.0000", ["17"] = "1.1875", ["19"] = "1.2500", ["21"] = "1.3750", ["23"] = "1.5000", ["25"] = "1.6250" };
        if (thd.TryGetValue(sh, out var t)) g.Add(new(sh, "Shell Size", $"Shell size {sh}; A thread {t}-0.1P-0.3L-TS-{(plug ? "2A" : "2B")}", sheet + " figure 1"));
        else { g.Add(new(sh, "Shell Size", $"Shell size {sh} - not listed")); w.Add($"{sheet} lists shell sizes 9 to 25 (odd)"); }
        g.Add(new(st, "Style", st switch { "R" => "R - with rope (127 mm, +13.0/-7.0)", "N" => "N - with rope and ring", "C" => "C - cover only", _ => $"{st} - not a style (R, N or C)" }, sheet + " PIN"));
        if (!"RNC".Contains(st)) w.Add($"style {st} is not R, N or C");
        if (!plug) w.Add("the /33E PIN example is printed as D38999/32 - the receptacle cover is D38999/33");
        return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", g, w.Count > 0 ? "Note: " + string.Join("; ", w) + "." : null);
    }

    // MS27501H (series I plug cover), MS27502J (series I receptacle cover), MS27510H (series II plug cover), MS27511L (series II receptacle cover),
    // MS27512H (series II hex nut); cancelled sheets point to their replacements
    private static DecodeResult DecodeMS275Acc(string pn)
    {
        string ms = pn[..7]; var w = new List<string>();
        var cancelled = new Dictionary<string, string>
        {
            ["MS27503"] = "Hermetic solder mount receptacle, series II - cancelled 4 May 1990, superseded by MS27478",
            ["MS27504"] = "Box mount flange receptacle, crimp, series II - cancelled, superseded by MS27499",
            ["MS27506"] = "Adapter, series I and II - cancelled 17 Feb 1988, superseded by SAE-AS85049/49",
            ["MS27507"] = "90 degree elbow, series I and II - cancelled 17 Feb 1988, superseded by MIL-C-85049/47",
            ["MS27509"] = "Contact assembly and disassembly tool - cancelled 30 Apr 1970, use MS27534",
            ["MS27514"] = "Slotted hex mounting nut, series I - cancelled 26 Jul 1990, superseded by MS3186",
        };
        if (cancelled.TryGetValue(ms, out var cx))
            return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", new List<DecodedField> { new(ms, "MS Sheet", cx, "ASSIST document record") }, "Note: " + cx + ".");
        if (ms == "MS27512")
        {
            var f = new List<DecodedField> { new(ms, "MS Sheet", "Nut, hexagon, connector mounting (jam nut) for MIL-DTL-38999 series II and MIL-DTL-27599 series II; reactivated after 10 Jun 2005", "MS27512H w/Amendment 1 (27 Jun 2025)") };
            var m = System.Text.RegularExpressions.Regex.Match(pn[7..], @"^-(\d{1,2})([A-Z])(-C)?$");
            if (!m.Success) return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", f, "Does not follow MS27512-<shell><material/finish>[-C], e.g. MS27512-10E-C.");
            var sz = new Dictionary<string, (string thd, string hex)>
            {
                ["8"] = (".8750-20 UNEF", "1.062"), ["10"] = ("1.0000-20 UNEF", "1.188"), ["12"] = ("1.1250-18 UNEF", "1.312"), ["14"] = ("1.2500-18 UNEF", "1.438"),
                ["16"] = ("1.3750-18 UNEF", "1.562"), ["18"] = ("1.5000-18 UNEF", "1.688"), ["20"] = ("1.6250-18 UNEF", "1.812"), ["22"] = ("1.7500-18 UNS", "2.000"), ["24"] = ("1.8750-16 UN", "2.125"),
            };
            string s = m.Groups[1].Value, fin = m.Groups[2].Value;
            if (sz.TryGetValue(s, out var si)) f.Add(new("-" + s, "Shell Size", $"Series II shell {s}; thread {si.thd}-2B; hex {si.hex} +.017/-.016 in", "MS27512H figure 1"));
            else { f.Add(new("-" + s, "Shell Size", "Not listed (shells 8 to 24, even)")); w.Add("MS27512H lists shells 8 to 24 (even)"); }
            f.Add(new(fin, "Material / Finish", fin switch
            {
                "A" => "Aluminum alloy, finish A and D", "B" => "Aluminum alloy, finish B", "C" => "Aluminum alloy, finish C", "F" => "Aluminum alloy, finish F",
                "E" => "Corrosion resistant steel, passivated (finish E)", _ => $"{fin} - not in MS27512H table I"
            } + (fin is "A" or "B" or "C" or "F" or "E" ? " (finish letters per MIL-DTL-38999 series II)" : ""), "MS27512H table I"));
            if (!"ABCFE".Contains(fin)) w.Add($"code {fin} is not in MS27512H table I");
            bool cr = m.Groups[3].Success;
            f.Add(new(cr ? "-C" : "(none)", "Safety Wire Holes", cr ? "Crimped edge safety wire openings (alternate design)" : "Standard drilled safety wire holes", "MS27512H note 5"));
            return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", f, w.Count > 0 ? "Note: " + string.Join("; ", w) + "." : null);
        }
        (string desc, string ser, string styles, string lens, string rev) info = ms switch
        {
            "MS27501" => ("Protective cover for series I plugs (MIL-DTL-38999 and MIL-DTL-27599 series I), aluminum cap, elastomer disk", "I", "CA", "LMN", "MS27501H w/Amendment 1 (29 Oct 2024)"),
            "MS27502" => ("Protective cover for series I receptacles (MIL-DTL-38999 and MIL-DTL-27599 series I), aluminum cover, elastomer disk", "I", "CNA", "L", "MS27502J w/Amendment 2 (29 Oct 2024)"),
            "MS27510" => ("Protective cover for series II plugs (MIL-DTL-38999 and MIL-DTL-27599 series II); reactivated after 10 Jun 2005", "II", "CA", "LMN", "MS27510H w/Amendment 1 (27 Jun 2025)"),
            _ => ("Protective cover for series II receptacles (MIL-DTL-38999 and MIL-DTL-27599 series II); reactivated after 10 Jun 2005", "II", "CNRA", "L", "MS27511L w/Amendment 1 (27 Jun 2025)"),
        };
        var g = new List<DecodedField> { new(ms, "MS Sheet", info.desc, info.rev) };
        var mm = System.Text.RegularExpressions.Regex.Match(pn[7..], @"^([A-Z])(\d{1,2})([A-Z])([A-Z])?$");
        if (!mm.Success) return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", g, $"Does not follow {ms}<finish><shell><style>[chain length], e.g. {ms}A{(info.ser == "I" ? "11" : "10")}C.");
        string fn = mm.Groups[1].Value, sh = mm.Groups[2].Value, st = mm.Groups[3].Value, ln = mm.Groups[4].Value;
        g.Add(new(fn, "Finish", $"Finish {fn} - see MIL-DTL-38999 series {info.ser} finishes", info.rev + " note 3"));
        int sn = int.Parse(sh); bool ok = info.ser == "I" ? sn is >= 9 and <= 25 && sn % 2 == 1 : sn is >= 8 and <= 24 && sn % 2 == 0;
        g.Add(new(sh, "Shell Size", $"Series {info.ser} shell {sh}"));
        if (!ok) w.Add($"series {info.ser} shells are {(info.ser == "I" ? "9-25 (odd)" : "8-24 (even)")}");
        g.Add(new(st, "Style", st switch { "C" => "C - with chain", "N" => "N - with chain and ring", "R" => "R - with wire rope", "A" => "A - without chain" + (ms == "MS27511" ? " or rope" : ""), _ => $"{st} - not a style" }));
        if (!info.styles.Contains(st)) w.Add($"{ms} styles are {string.Join(", ", info.styles.ToCharArray())}");
        if (ln != "")
        {
            g.Add(new(ln, "Chain Length", ln switch { "L" => "5 inch chain in lieu of standard", "M" => "6 inch chain in lieu of standard", "N" => "7 inch chain in lieu of standard", _ => $"{ln} - not a length code" }));
            if (!info.lens.Contains(ln)) w.Add($"{ms} length codes are {string.Join(", ", info.lens.ToCharArray())}");
            if (st is "A" or "R") w.Add("the length code does not apply to style " + st);
        }
        w.Add("not for space-borne applications");
        return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 hardware", g, "Note: " + string.Join("; ", w) + ".");
    }

    private static DecodeResult DecodeMS274xx(string pn, string prefix)
    {
        var (series, style) = MS38999Sheets[prefix];
        var fields = new List<DecodedField> { new(prefix, "MS Sheet / Shell Style", style, $"MIL-DTL-38999 {series}") };
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], @"^([A-Z])(\d{1,2})([A-Z])(\d{1,3})([A-Z])([A-Z])?$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-38999", $"MIL-DTL-38999 {series}", fields,
                "Does not follow the Series I/II pattern MS<sheet> class shell finish arrangement contact [polarization], e.g. MS27466T23B35SD");

        string cls = m.Groups[1].Value, shell = m.Groups[2].Value, fin = m.Groups[3].Value,
               ins = m.Groups[4].Value, ct = m.Groups[5].Value, key = m.Groups[6].Value;
        bool box = prefix is "MS27496" or "MS27505" or "MS27508" or "MS27499" or "MS27513";
        var warn = new List<string>();

        fields.Add(new(cls, "Class", cls switch
        {
            "T" => "Environment resisting, with rear accessory thread",
            "E" => box ? "Environment resisting, box mount (no accessory thread)"
                       : "Environment resisting; same as T but not approved for new design (E-nut not included)",
            "G" => "Environment resisting, space grade",
            "H" => "Hermetically sealed, space grade",
            "P" => "For potting (inactive for new design for Air Force)",
            "Y" => "Hermetically sealed",
            _ => "Unknown class"
        }));
        if ("TEGHPY".IndexOf(cls) < 0) warn.Add($"class {cls} is not a Series I/II class");

        bool s1 = series == "Series I";
        int sn = int.Parse(shell);
        bool shellOk = s1 ? sn is >= 9 and <= 25 && sn % 2 == 1 : sn is >= 8 and <= 24 && sn % 2 == 0;
        fields.Add(new(shell, "Shell Size", $"Shell size {shell}", s1 ? "Series I: 9-25 (odd)" : "Series II: 8-24 (even)"));
        if (!shellOk) warn.Add($"shell {shell} is not a {series} size");

        fields.Add(new(fin, "Finish", fin switch
        {
            "A" => "Bright (silver to light iridescent yellow) cadmium over nickel, conductive, -65 to +150 C (inactive for new design)",
            "B" => "Olive drab cadmium over a suitable underplate, conductive, -65 to +175 C",
            "C" => "Hard anodic, nonconductive, -65 to +200 C",
            "D" => "Fused tin, carbon steel, conductive, -65 to +150 C",
            "E" => "Corrosion resistant steel, passivated, conductive, -65 to +200 C",
            "F" => "Electroless nickel, conductive, -65 to +200 C",
            "N" => "Hermetic seal or environment resisting, corrosion resistant steel, electrodeposited nickel, -65 to +200 C",
            "L" => "Corrosion resistant steel, electrodeposited nickel, -65 to +200 C",
            "R" => "Electroless nickel, higher corrosion requirement, -65 to +200 C",
            "T" => "Nickel fluorocarbon polymer, conductive, -65 to +175 C",
            "U" => "Bright cadmium, higher corrosion requirement, -65 to +150 C",
            "Z" => "Zinc nickel, conductive, -65 to +175 C",
            "V" => "Tin-zinc, conductive, -65 to +175 C (added in MIL-DTL-38999N; not approved for NAVAIR)",
            _ => "Unknown finish"
        }));
        if ("ABCDEFNLRTUVZ".IndexOf(fin) < 0) warn.Add($"finish {fin} is not a Series I/II finish");

        fields.Add(new(ins, "Insert Arrangement", $"Arrangement {shell}-{ins}", "Contact layout per MIL-STD-1560"));

        fields.Add(new(ct, "Contact Style", ct switch
        {
            "P" => "Pin, 500-cycle (hermetic: solder cup)",
            "S" => "Socket, 500-cycle (hermetic: solder cup)",
            "H" => "Pin, 1500-cycle",
            "J" => "Socket, 1500-cycle",
            "X" => "Pin with eyelet (hermetic)",
            "Z" => "Socket with eyelet (hermetic)",
            "C" => "Pin, PC tail / feedthrough (hermetic)",
            "D" => "Socket, PC tail (hermetic)",
            "A" => "Pin insert, supplied less contacts (non-standard contacts)",
            "B" => "Socket insert, supplied less contacts (non-standard contacts)",
            _ => "Unknown contact style"
        }));

        fields.Add(new(key == "" ? "(none)" : key, "Polarization",
            key == "" ? "Normal (N is omitted from the part number)" : $"Alternate key position {key}"));
        if (key != "" && "ABCD".IndexOf(key) < 0) warn.Add($"polarization {key} is not A, B, C or D");
        if (s1 && sn == 9 && key is "B" or "C") warn.Add("positions B and C are not available in shell size 9");
        if (!s1 && sn == 8 && key is "B" or "C") warn.Add("positions B and C are not available in Series II shell size 8");
        if (!s1 && cls == "T" && box) warn.Add("class T does not apply to Series II box mount receptacles (use E)");
        if (prefix == "MS27515" && cls != "E") warn.Add("MS27515C shows class E only");
        if (prefix == "MS27480" && cls is not ("E" or "T")) warn.Add("MS27480H shows classes E and T only");
        if (prefix is "MS27469" or "MS27470" or "MS27471" or "MS27475" or "MS27476" or "MS27477" or "MS27478" && cls is not ("Y" or "H")) warn.Add($"{prefix} is a hermetic receptacle - class Y (the QPL also lists space grade class H)");
        if (prefix is "MS27652" or "MS27653" or "MS27654" or "MS27661" or "MS27479" && cls is not ("E" or "T")) warn.Add($"{prefix} shows classes E and T only");
        if (prefix == "MS27662" && cls != "E") warn.Add("MS27662E shows class E only");
        if (prefix is "MS27652" or "MS27653") warn.Add($"{prefix} is inactive for new design after 13 August 1974 - use {(prefix == "MS27652" ? "MS27466" : "MS27467")}");
        if (prefix == "MS27654") warn.Add("MS27654 is inactive for new design after 20 February 1978 - use MS27656");
        if (prefix == "MS27479") warn.Add("MS27479 is inactive for new design after 27 June 2012 - use MS27472");
        if (prefix == "MS27661" && cls == "E") warn.Add("MS27661 restrictions: class E is inactive for new design");
        if (prefix == "MS27480") warn.Add("MS27480 is inactive for new design after 27 June 2012 - use MS27473");
        // specification restrictions printed on the current MS sheets
        if (prefix is "MS27466" or "MS27468") warn.Add($"{prefix} restrictions: Navy - entire sheet inactive for new design; Army - for ground equipment only, class E inactive for new design; Air Force - classes E and P inactive for new design");
        if (prefix == "MS27656") warn.Add("MS27656 restrictions: Navy - class E inactive for new design; Army - for ground equipment only, class E inactive for new design; Air Force - classes E and P inactive for new design");
        if (prefix == "MS27467" && cls is "E" or "P") warn.Add("MS27467 restrictions: classes E and P are inactive for new design for the Air Force");
        if (prefix is "MS27472" or "MS27473" or "MS27474" or "MS27484" or "MS27497" && cls == "E") warn.Add($"{prefix} restrictions: class E is inactive for new design");
        if (prefix is "MS27472" or "MS27473" or "MS27474" or "MS27484" or "MS27497" && cls == "P") warn.Add($"{prefix} restrictions: class P is inactive for new design for the Air Force");
        if (prefix is "MS27496" or "MS27499" or "MS27505" or "MS27500" && cls != "E") warn.Add($"{prefix} shows class E only (figure 1 and PIN example)");
        if (prefix is "MS27508" or "MS27513" && cls != "E") warn.Add($"{prefix} names no class other than E (PIN example)");
        if (fin == "F" && prefix is "MS27472" or "MS27473" or "MS27474" or "MS27484" or "MS27497" or "MS27500" or "MS27513") warn.Add("finish F is not for Navy use and is inactive for new design for the Air Force (" + prefix + " restrictions)");
        if (prefix == "MS27515") warn.Add("MS27515 is inactive for new design after 7 July 1971 - use MS27656; mates with MS27467, MS27653 and MS27661");
        if (!s1 && ct is "H" or "J") warn.Add("1500-cycle contacts (H/J) are not listed for Series II in the catalogs on file");

        return new DecodeResult(pn, "MIL-DTL-38999", $"MIL-DTL-38999 {series}", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    //          prefix class insert contact keying
    // MIL-DTL-27599E w/Amd 1 1.1.1: MS<sheet><class P/T><shell><finish A/B/T/Z><insert><contact P/S>[position A-D]  e.g. MS20026T15A18PA
    private static DecodeResult DecodeMS27599(string pn)
    {
        var sheets = new Dictionary<string, (string desc, string ser, string cls, string fin, string rev, string mates)>
        {
            ["MS20026"] = ("Wall mount receptacle", "I", "T", "ABTZ", "MS20026F", "MS20027, MS20028"),
            ["MS20027"] = ("Line (in-line) plug", "I", "T", "ABTZ", "MS20027F", "MS20026, MS20029"),
            ["MS20028"] = ("Straight plug", "I", "T", "ABFTZ", "MS20028G", "MS20026, MS20029"),
            ["MS20029"] = ("Jam nut receptacle", "I", "P", "ABTZ", "MS20029G", "MS20027, MS20028"),
            ["MS27334"] = ("Wall mount (flange) receptacle", "II", "PT", "ABTZ", "MS27334E", "MS27336"),
            ["MS27335"] = ("Box mount (flange) receptacle", "II", "T", "ABTZ", "MS27335E", "MS27336"),
            ["MS27336"] = ("Straight plug", "II", "PT", "ABTZ", "MS27336G", "MS27334, MS27335, MS27337"),
            ["MS27337"] = ("Jam nut receptacle", "II", "PT", "ABTZ", "MS27337E", "MS27336"),
        };
        var ms = pn[..7]; var info = sheets[ms];
        var f = new List<DecodedField> { new(ms, "MS Sheet / Shell Style", $"Series {info.ser} - {info.desc}; mates with {info.mates}", $"{info.rev} (31 Aug 2010)") };
        var m = System.Text.RegularExpressions.Regex.Match(pn[7..], @"^([A-Z])(\d{1,2})([A-Z])(\d{1,3})([PS])([A-D])?$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-27599", $"MIL-DTL-27599 Series {info.ser}", f,
                $"Does not follow the pattern {ms}<class P/T><shell><finish><insert><P/S>[A-D], e.g. {ms}{info.cls[^1]}{(info.ser == "I" ? "15" : "14")}A{(info.ser == "I" ? "18" : "15")}PA.");
        var w = new List<string>();
        string cls = m.Groups[1].Value, sh = m.Groups[2].Value, fin = m.Groups[3].Value, ins = m.Groups[4].Value, ct = m.Groups[5].Value, pos = m.Groups[6].Value;
        f.Add(new(cls, "Class", cls switch { "P" => "P - for potting (includes potting form)", "T" => "T - general duty; pressurized (receptacles only)", _ => $"Class {cls} - not a MIL-DTL-27599 class" }, "MIL-DTL-27599E 1.3.1c"));
        if (!info.cls.Contains(cls)) w.Add($"{info.rev} lists class {string.Join(" and ", info.cls.ToCharArray())} only");
        int shn = int.Parse(sh);
        f.Add(new(sh, "Shell Size", $"Shell size {sh}"));
        if (info.ser == "I" ? (shn % 2 == 0 || shn < 9 || shn > 25) : (shn % 2 == 1 || shn < 8 || shn > 24)) w.Add($"series {info.ser} shell sizes are {(info.ser == "I" ? "9-25 (odd)" : "8-24 (even)")}");
        f.Add(new(fin, "Finish", fin switch
        {
            "A" => "A - bright cadmium over nickel, -65 to +150 C", "B" => "B - olive drab cadmium, -65 to +175 C",
            "T" => "T - nickel fluorocarbon polymer, -65 to +175 C", "Z" => "Z - zinc-nickel, -65 to +175 C",
            "F" => "F - electroless nickel (listed on MS20028G only; not a MIL-DTL-27599E finish)", _ => $"Finish {fin} - not listed"
        }, "MIL-DTL-27599E 1.3.1d"));
        if (!info.fin.Contains(fin)) w.Add($"finish {fin} is not listed for {ms}");
        f.Add(new(ins, "Insert Arrangement", $"Arrangement {sh}-{ins}", "MIL-STD-1560"));
        f.Add(new(ct, "Contact Style", ct == "P" ? "Pin contacts, solder cups" : "Socket contacts, solder cups", "MIL-DTL-27599E 1.3.1e"));
        f.Add(new(pos == "" ? "(none)" : pos, "Polarizing Position", pos == "" ? "Normal (no letter)" : $"Alternate position {pos} (figure 7)", "MIL-DTL-27599E figure 7"));
        if ((shn == 8 || shn == 9) && pos is "B" or "C") w.Add($"shell {sh} has alternate positions A and D only (figure 7)");
        w.Add($"MIL-DTL-27599 is inactive for new design (7 Dec 1998); intermateable with MIL-DTL-38999 series {info.ser}");
        return new DecodeResult(pn, "MIL-DTL-27599", $"MIL-DTL-27599 Series {info.ser}", f, "Note: " + string.Join("; ", w) + ".");
    }


    // MIL-DTL-27500H w/Amd 1, 6.3: M27500<ident/coverage><size><basic wire symbol><no. of wires><shield><jacket>  e.g. M27500-22SD3T23
    private static readonly Dictionary<string, string> M27500Wire = new() { ["A"]="MIL-W-5086/1", ["AA"]="MIL-W-5086/5", ["AB"]="MIL-W-5086/6", ["AD"]="MIL-W-5086/7", ["B"]="MIL-W-5086/2", ["C"]="MIL-W-5086/3", ["CA"]="MIL-W-22759/13", ["CB"]="MIL-W-22759/14", ["CC"]="MIL-W-22759/15", ["E"]="MIL-W-22759/2", ["EA"]="MIL-W-22759/1", ["F"]="MIL-W-8777, MS27110", ["H"]="MIL-W-8777, MS25471", ["JA"]="MIL-W-25038/1", ["JB"]="MIL-W-22759/28", ["JC"]="MIL-W-22759/29", ["JD"]="MIL-W-22759/30", ["JE"]="MIL-W-22759/31", ["JF"]="MIL-W-25038/3", ["LE"]="MIL-W-22759/9", ["LH"]="MIL-W-22759/10", ["MD"]="MIL-W-81044/5", ["ME"]="MIL-W-81044/6", ["MF"]="MIL-W-81044/7", ["MG"]="MIL-W-81044/8", ["MH"]="MIL-W-81044/9", ["MJ"]="MIL-W-81044/10", ["MK"]="MIL-W-81044/11", ["ML"]="MIL-W-81044/12", ["MM"]="MIL-W-81044/13", ["MR"]="MIL-W-81381/7", ["MS"]="MIL-W-81381/8", ["MT"]="MIL-W-81381/9", ["MV"]="MIL-W-81381/10", ["MW"]="MIL-W-81381/11", ["MY"]="MIL-W-81381/12", ["NA"]="MIL-W-81381/13", ["NB"]="MIL-W-81381/14", ["NE"]="MIL-W-81381/17", ["NF"]="MIL-W-81381/18", ["NG"]="MIL-W-81381/19", ["NH"]="MIL-W-81381/20", ["NK"]="MIL-W-81381/21", ["NL"]="MIL-W-81381/22", ["P"]="MIL-W-5086/4", ["RA"]="MIL-W-22759/3", ["RB"]="MIL-W-22759/4", ["RC"]="MIL-W-22759/11", ["RE"]="MIL-W-22759/12", ["SA"]="MIL-W-22759/7", ["SB"]="MIL-W-22759/32", ["SC"]="MIL-W-22759/33", ["SD"]="MIL-W-22759/34", ["SE"]="MIL-W-22759/35", ["SM"]="MIL-W-22759/41", ["SN"]="MIL-W-22759/42", ["SP"]="MIL-W-22759/43", ["SR"]="MIL-W-22759/44", ["SS"]="MIL-W-22759/45", ["ST"]="MIL-W-22759/46", ["TA"]="MIL-W-22759/8", ["TE"]="MIL-W-22759/16", ["TF"]="MIL-W-22759/17", ["TG"]="MIL-W-22759/18", ["TH"]="MIL-W-22759/19", ["TK"]="MIL-W-22759/20", ["TL"]="MIL-W-22759/21", ["TM"]="MIL-W-22759/22", ["TN"]="MIL-W-22759/23", ["VA"]="MIL-W-22759/5", ["WA"]="MIL-W-22759/6", ["WB"]="MIL-W-22759/80", ["WC"]="MIL-W-22759/81", ["WE"]="MIL-W-22759/82", ["WF"]="MIL-W-22759/83", ["WG"]="MIL-W-22759/84", ["WH"]="MIL-W-22759/85", ["WJ"]="MIL-W-22759/86", ["WK"]="MIL-W-22759/87", ["WL"]="MIL-W-22759/88", ["WM"]="MIL-W-22759/89", ["WN"]="MIL-W-22759/90", ["WP"]="MIL-W-22759/91", ["WR"]="MIL-W-22759/92" };
    // last MIL revision temperature ratings for the basic wires transcribed on the Reference page (wire tab), and their sizes
    private static readonly Dictionary<string, (int temp, string sizes)> M27500WireRef = new()
    {
        ["RC"] = (200, "28-8"), ["RE"] = (260, "28-8"), ["TE"] = (150, "24-4"), ["SB"] = (150, "30-12"), ["SC"] = (200, "30-20"),
        ["SD"] = (150, "24-1"), ["SM"] = (200, "26-1"), ["SN"] = (200, "26-20"), ["SP"] = (200, "26-1"), ["SR"] = (200, "28-12"),
        ["SS"] = (200, "28-12"), ["ST"] = (200, "28-20"), ["WJ"] = (200, "26-1"), ["WK"] = (260, "26-1"), ["WL"] = (150, "26-1"),
        ["WM"] = (200, "26-20"), ["WN"] = (260, "26-20"), ["WP"] = (200, "26-10"), ["WR"] = (260, "26-10"),
    };
    // table XI: symbols used in MIL-C-27500 before revision H and what replaced them
    private static readonly Dictionary<string, string> M27500Former = new()
    {
        ["D"] = "EA (MIL-W-22759/1; was MIL-W-7139 class I)", ["V"] = "VA (MIL-W-22759/5; was MS17411)", ["W"] = "WA (MIL-W-22759/6; was MS17412)",
        ["S"] = "SA (MIL-W-22759/7; was MS18000)", ["T"] = "TA (MIL-W-22759/8; was MS18001)", ["LC"] = "JB (MIL-W-22759/28; was MS18104)",
        ["LD"] = "JC (MIL-W-22759/29; was MS18105)", ["LA"] = "LE (MIL-W-22759/9; was MS18113)", ["LB"] = "LH (MIL-W-22759/10; was MS18114)",
        ["R"] = "RC (MIL-W-22759/11; was MS21985)", ["L"] = "RE (MIL-W-22759/12; was MS21986)", ["K"] = "RE (MIL-W-22759/12; was MS24284 or MIL-W-27300)",
        ["J"] = "JA (MIL-W-25038/1; was MS27125)", ["M"] = "ME (MIL-W-81044/6; was MIL-W-81044/1)", ["MA"] = "ME (MIL-W-81044/6; was MIL-W-81044/2)",
        ["MB"] = "ML (MIL-W-81044/12; was MIL-W-81044/3)", ["MC"] = "ML (MIL-W-81044/12; was MIL-W-81044/4)", ["MN"] = "MH (MIL-W-81044/9; was MIL-W-81044/14)",
        ["MP"] = "MJ (MIL-W-81044/10; was MIL-W-81044/15)", ["BA"] = "MW (MIL-W-81381/11; was MIL-W-81044/16)", ["BB"] = "NA (MIL-W-81381/13; was MIL-W-81044/17)",
        ["BC"] = "MR (MIL-W-81381/7; was MIL-W-81044/18)", ["BE"] = "MT (MIL-W-81381/9; was MIL-W-81044/19)", ["BF"] = "MW (MIL-W-81381/11) or ME (MIL-W-81044/6); was MIL-W-81044/20",
        ["BG"] = "MW (MIL-W-81381/11; was MIL-W-81044/21)", ["BH"] = "NA (MIL-W-81381/13; was MIL-W-81044/22)", ["BJ"] = "RE (MIL-W-22759/12; was MIL-W-81044/23)",
        ["BK"] = "TN (MIL-W-22759/23; was MIL-W-81044/24)", ["BL"] = "MR (MIL-W-81381/7) or ML (MIL-W-81044/12, per amendment 1); was MIL-W-81044/25",
        ["BM"] = "ML (MIL-W-81044/12) or MR (MIL-W-81381/7); was MIL-W-81044/26", ["BN"] = "RC (MIL-W-22759/11) or MH (MIL-W-81044/9); was MIL-W-81044/27",
        ["BP"] = "RE (MIL-W-22759/12; was MIL-W-81044/28)", ["BR"] = "TN (MIL-W-22759/23; was MIL-W-81044/29)",
        ["Y"] = "MW (MIL-W-81381/11) or MR (MIL-W-81381/7); was MIL-W-81381/1", ["YA"] = "MY (MIL-W-81381/12; was MIL-W-81381/2)",
        ["YB"] = "MS (MIL-W-81381/8; was MIL-W-81381/3)", ["YC"] = "MW (MIL-W-81381/11; was MIL-W-81381/4)", ["N"] = "MY (MIL-W-81381/12) or RB (MIL-W-22759/4); was MS90294",
        ["TT"] = "no replacement (was MIL-W-22759/24)", ["TP"] = "no replacement (was MIL-W-22759/25)", ["TR"] = "no replacement (was MIL-W-22759/26)",
        ["TS"] = "no replacement (was MIL-W-22759/27)", ["SF"] = "no replacement (was MIL-W-22759/36)", ["SG"] = "no replacement (was MIL-W-22759/37)",
        ["SJ"] = "no replacement (was MIL-W-22759/38)", ["SK"] = "no replacement (was MIL-W-22759/39)", ["SL"] = "no replacement (was MIL-W-22759/40)",
    };
    private static DecodeResult DecodeM27500(string pn)
    {
        const string spec = "MIL-DTL-27500", fam = "MIL-DTL-27500 cable (now NEMA WC 27500)";
        var f = new List<DecodedField> { new("M27500", "Specification", "MIL-DTL-27500 power and special purpose cable, shielded and unshielded", "MIL-DTL-27500H (10 Dec 1997) w/Amendment 1 (26 Nov 1999)") };
        var m = System.Text.RegularExpressions.Regex.Match(pn[6..], @"^([-A-Z])(\d{1,2})([A-Z]{1,2}?)(\d{1,2})([A-Z*#])(\d{2})$");
        if (!m.Success)
            return new DecodeResult(pn, spec, fam, f, "Does not follow M27500<ident><size><wire symbol><number of wires><shield><jacket>, e.g. M27500-22SD3T23 (MIL-DTL-27500H 6.3).");
        var w = new List<string>();
        string id = m.Groups[1].Value, sz = m.Groups[2].Value, sym = m.Groups[3].Value, nw = m.Groups[4].Value, sh = m.Groups[5].Value, jk = m.Groups[6].Value;
        int size = int.Parse(sz), n = int.Parse(nw), jn = int.Parse(jk);
        bool c90 = "CHDJEMNRT".Contains(id);
        string method = id switch
        {
            "-" or "C" => "preferred method, table III A (white with colored stripes)", "F" or "H" => "preferred method, table III B",
            "A" or "D" => "optional method A, table III A (solid colors)", "G" or "J" => "optional method A, table III B (solid colors)",
            "B" or "E" => "optional method B, table III C (all wires one color showing wire size, with bands)",
            "K" or "M" => "optional method C (all wires one solid color, with bands)", "L" or "N" => "optional method D (white or natural, with bands)",
            "P" or "R" => "optional method E (white with a size-color stripe and bands; added by amendment 1)",
            "S" or "T" => "optional method F (white with bands; added by amendment 1)", _ => ""
        };
        f.Add(new(id, "Wire Identification / Shield Coverage", method == "" ? $"{id} - not a MIL-DTL-27500H identification letter"
            : $"{method}; {(c90 ? "90 percent minimum shield coverage" : "unshielded, or 85 percent minimum shield coverage")}", "MIL-DTL-27500H 1.2.1.1, 3.4"));
        if (method == "") w.Add($"identification letter {id} is not in MIL-DTL-27500H 1.2.1.1");
        f.Add(new(sz, "Conductor Size", $"{size} AWG (all wires in the cable are the same size)", "MIL-DTL-27500H 1.2.1.2"));
        int wireTemp = 0;
        if (M27500Wire.TryGetValue(sym, out var ws))
        {
            string extra = sym switch
            {
                "A" or "AA" or "AB" or "AD" or "P" => "; not for aerospace use", "B" or "C" => "; not for aerospace use; inactive for new design",
                "MD" or "MG" or "MK" => "; inactive for new design", _ => ""
            };
            if (sym.Length == 2 && (sym[0] == 'W' && sym != "WA" || sym.StartsWith("MR") || sym.StartsWith("MS") || sym.StartsWith("MT") || sym.StartsWith("MV") || sym.StartsWith("MW") || sym.StartsWith("MY") || sym[0] == 'N'))
                extra += "; not for Naval Air Systems Command use";
            if (M27500WireRef.TryGetValue(sym, out var wr))
            {
                wireTemp = wr.temp; extra += $"; {wr.temp} C wire, sizes {wr.sizes} (construction on the Reference page, Wire tab)";
                var parts = wr.sizes.Split('-'); int big = int.Parse(parts[0]), small = int.Parse(parts[1]);
                if (size > big || size < small) w.Add($"{ws} lists sizes {wr.sizes} only");
            }
            if (sym is "SA" or "SB" or "SC" or "SE") extra += $"; in an earlier MIL-C-27500 revision {sym} meant MIL-W-22759/{(sym == "SA" ? "28" : sym == "SB" ? "29" : sym == "SC" ? "30" : "31")} (now {(sym == "SA" ? "JB" : sym == "SB" ? "JC" : sym == "SC" ? "JD" : "JE")}) - check the drawing date";
            if (sym is "MR" or "MT") extra += $"; {sym} was also used for MIL-W-81044/{(sym == "MR" ? "30" : "31")}, cancelled with no replacement";
            f.Add(new(sym, "Basic Wire", ws + extra, "MIL-DTL-27500H table I, table XI"));
            if (sym is "A" or "AA" or "AB" or "AD" or "B" or "C" or "P")
                w.Add($"for manned aerospace use 6.6.1 suggests {(sym switch { "A" => "ME", "AA" or "AD" => "CA", "AB" => "MM", "B" => "AA", "C" => "AB", _ => "no replacement" })} instead of {sym}");
        }
        else if (M27500Former.TryGetValue(sym, out var fr))
        {
            f.Add(new(sym, "Basic Wire", $"{sym} - former symbol, not in MIL-DTL-27500H table I; replaced by {fr}", "MIL-DTL-27500H table XI"));
            w.Add($"wire symbol {sym} is a superseded symbol (table XI) - replaced by {fr}");
        }
        else
        {
            f.Add(new(sym, "Basic Wire", $"{sym} - not in MIL-DTL-27500H table I (it may be a symbol added later in NEMA WC 27500, which is not on file)", "MIL-DTL-27500H table I"));
            w.Add($"wire symbol {sym} is not in MIL-DTL-27500H table I");
        }
        f.Add(new(nw, "Number of Wires", n == 1 ? "1 wire (single shielded and/or jacketed)" : $"{n} wires, spirally laid", "MIL-DTL-27500H 1.2.1.4"));
        if (n < 1 || n > 15) w.Add("cables have 1 to 15 wires");
        if (n >= 10 && size < 12) w.Add("cables with 10 to 15 wires are limited to size 12 and smaller");
        if (n > 1 && n <= 15)
        {
            string[] col = { "White", "Blue", "Orange", "Green", "Red", "Black", "Yellow", "Violet", "Gray", "Brown", "Blue/Blue", "Orange/Orange", "Green/Green", "Red/Red", "Black/Black" };
            if (id is "-" or "C" or "A" or "D")
                f.Add(new("", "Wire Colors", string.Join(", ", col.Take(n).Select((c, i) => $"{i + 1} {c}")) + (n > 10 ? " (double tracers above 10 wires)" : "")
                    + (sym.Length > 0 && M27500Wire.TryGetValue(sym, out var sp) && sp.Contains("81381") ? "; on MIL-W-81381 wire, yellow is a brown stripe and brown is brown and white stripes" : ""), "MIL-DTL-27500H table III A"));
        }
        var shields = new Dictionary<char, (string mat, int t)>
        {
            ['T'] = ("Tin-coated copper, round", 150), ['S'] = ("Silver-coated copper, round", 200), ['N'] = ("Nickel-coated copper, round", 260),
            ['F'] = ("Stainless steel, round", 400), ['C'] = ("Heavy nickel-coated copper, round", 400), ['M'] = ("Silver-coated high strength copper alloy, round", 200),
            ['P'] = ("Nickel-coated high strength copper alloy, round", 260), ['G'] = ("Silver-coated copper, flat", 200), ['H'] = ("Silver-coated high strength copper alloy, flat", 200),
            ['*'] = ("Nickel-coated copper, flat", 260), ['J'] = ("Tin-coated copper, flat", 150), ['E'] = ("Nickel-coated high strength copper alloy, flat", 260),
            ['I'] = ("Nickel-chromium alloy, flat", 400),
        };
        var dbl = new Dictionary<char, char> { ['V'] = 'T', ['W'] = 'S', ['Y'] = 'N', ['Z'] = 'F', ['R'] = 'C', ['K'] = 'M', ['L'] = 'P', ['A'] = 'G', ['B'] = 'H', ['#'] = '*', ['D'] = 'J', ['X'] = 'E', ['Q'] = 'I' };
        char sc = sh[0]; bool doubleSh = dbl.ContainsKey(sc); int shTemp = 999;
        if (sc == 'U') f.Add(new(sh, "Shield", "U - no shield", "MIL-DTL-27500H table I A"));
        else if (shields.TryGetValue(doubleSh ? dbl[sc] : sc, out var si))
        {
            shTemp = si.t;
            f.Add(new(sh, "Shield", $"{(doubleSh ? "Two shields" : "One shield")}, {si.mat} ({si.t} C max for the shield material, information only)"
                + (sc is 'I' or 'Q' ? "; intended for magnetic shielding" : "") + ("NFCYZREX".Contains(sc) ? "; corrosion resistant" : ""), "MIL-DTL-27500H table I A, 6.4"));
        }
        else { f.Add(new(sh, "Shield", $"{sh} - not in table I A")); w.Add($"shield letter {sh} is not in MIL-DTL-27500H table I A"); }
        if (sc == 'U' && n < 2) w.Add("unshielded cables have 2 to 15 wires");
        if (sc == 'U' && c90) w.Add($"identification letter {id} calls for 90 percent shield coverage on an unshielded cable");
        var jackets = new Dictionary<int, (string mat, int t)>
        {
            [0] = ("No jacket", 999), [1] = ("Extruded white PVC", 90), [2] = ("Extruded clear polyamide (ASTM D4066)", 105), [3] = ("White polyamide braid with clear polyamide finisher over polyester tape", 105),
            [4] = ("Polyester braid with high temperature finishers over polyester tape", 150), [5] = ("Extruded clear FEP", 200), [6] = ("Extruded or taped and heat sealed white PTFE", 260),
            [7] = ("White PTFE-treated glass braid with PTFE finisher over presintered PTFE tape", 260), [8] = ("Crosslinked white extruded PVF2 (polyvinylidene fluoride)", 150),
            [9] = ("Extruded white FEP", 200), [10] = ("Extruded clear PVF2", 125), [11] = ("Natural polyimide / clear FEP tape, heat sealed, FEP outer surface", 200),
            [12] = ("Polyimide / FEP tape, heat sealed, polyimide outer surface", 200), [14] = ("Extruded white ETFE", 150), [15] = ("Extruded clear ETFE", 150),
            [16] = ("Aromatic polyamide braid with high temperature finisher over presintered PTFE tape", 200), [17] = ("White extruded ECTFE", 150), [18] = ("Clear extruded ECTFE", 150),
            [20] = ("Extruded white PFA", 260), [21] = ("Extruded clear PFA", 260), [22] = ("Polyimide / clear FEP tape, heat sealed, opaque polyimide outer surface", 200),
            [23] = ("White crosslinked extruded modified ETFE (XLETFE)", 200), [24] = ("White PTFE tape over polyimide/FEP tape, heat sealed", 260),
        };
        bool dblJ = jn >= 51; int jb = dblJ ? jn - 50 : jn; int jTemp = 999;
        if (jackets.TryGetValue(jb, out var ji) && (jn <= 24 || jn >= 51 && jn <= 74))
        {
            jTemp = ji.t;
            string je = jb switch
            {
                1 => "; PVC is not for aerospace use", 2 => "; not for cables 0.251 in (6.38 mm) diameter or larger", 8 or 10 => "; not for cables 0.401 in (10.19 mm) diameter or larger",
                11 or 12 => "; not for Naval Air Systems Command use", 17 or 18 => "; inactive for new design", _ => ""
            };
            if (jb == 24) je += "; table I B printed 200 C, amendment 1 changed it to 260 C";
            f.Add(new(jk, "Jacket", jn == 0 ? "00 - no jacket" : $"{(dblJ ? "Two jackets (one between the shields, one outer)" : "One outer jacket")}, {ji.mat} ({ji.t} C max for the jacket material, information only){je}", "MIL-DTL-27500H table I B, amendment 1"));
            if (jb is 17 or 18) w.Add($"jacket {jk} is inactive for new design");
            if (jb == 1) w.Add("PVC jackets are not for aerospace use");
        }
        else { f.Add(new(jk, "Jacket", $"{jk} - not in table I B")); w.Add($"jacket code {jk} is not in MIL-DTL-27500H table I B"); }
        if (dblJ && !doubleSh) w.Add($"double jacket {jk} goes with a double shield letter (1.2.1.6); {sh} is {(sc == 'U' ? "no shield" : "a single shield")}");
        int cable = Math.Min(Math.Min(shTemp, jTemp), wireTemp == 0 ? 999 : wireTemp);
        if (wireTemp > 0) f.Add(new("", "Cable Temperature Rating", $"{cable} C - the lowest of the basic wire, shield and jacket ratings", "MIL-DTL-27500H 3.8.12"));
        else if (cable < 999) f.Add(new("", "Cable Temperature Rating", $"No higher than {cable} C (shield/jacket); the cable rating is the lowest of the basic wire, shield and jacket ratings", "MIL-DTL-27500H 3.8.12"));
        w.Add("MIL-DTL-27500H was cancelled 16 Apr 2001; new purchases use NEMA WC 27500, which keeps the M27500 part numbers");
        return new DecodeResult(pn, spec, fam, f, "Note: " + string.Join("; ", w) + ".");
    }


    // MIL-DTL-26482 series 2 hermetic receptacles: MS<sheet><class H/N><shell><termination A-D><insert><contact P/C/A><position>, e.g. MS3440H24C61PW
    private static DecodeResult DecodeMS26482Herm2(string pn)
    {
        string ms = pn[..6]; var w = new List<string>();
        var info = new Dictionary<string, (string desc, string cls, string rev)>
        {
            ["MS3440"] = ("Narrow flange mount receptacle, solder pin contact", "H", "MS3440D w/Amd 1"), ["MS3442"] = ("Wide flange mount receptacle, solder pin contact", "H", "MS3442C w/Amd 1"),
            ["MS3443"] = ("Solder or welded flange mount receptacle, solder pin contact", "H", "MS3443C w/Amd 1"), ["MS3449"] = ("Single hole mount receptacle, solder pin contact", "H", "MS3449E w/Amd 1"),
            ["MS3473"] = ("Solder mounting receptacle, hermetic, solderless (crimp) - CANCELLED, no superseding document", "N", "MS3473B"),
            ["MS3477"] = ("Box mounting receptacle, hermetic, solderless (crimp)", "N", "MS3477B w/Amd 1"), ["MS3479"] = ("Rear mounting jam nut receptacle, hermetic, solderless (crimp)", "N", "MS3479C w/Amd 1"),
        };
        var i = info[ms];
        var f = new List<DecodedField> { new(ms, "MS Sheet", "MIL-DTL-26482 series 2 " + i.desc + $", class {i.cls}", i.rev) };
        var m = System.Text.RegularExpressions.Regex.Match(pn[6..], @"^([A-Z])(\d{1,2})([A-DY])(\d{1,3})([PSCAB])([WXYZ])?$");
        if (!m.Success) return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482 Series 2 hermetic", f, $"Does not follow {ms}<class><shell><termination><insert><contact>[position], e.g. {ms}{i.cls}24{(i.cls == "H" ? "C" : "D")}61PW.");
        string cls = m.Groups[1].Value, sh = m.Groups[2].Value, t = m.Groups[3].Value, ins = m.Groups[4].Value, ct = m.Groups[5].Value, pos = m.Groups[6].Value;
        f.Add(new(cls, "Class", cls == "H" ? "H - hermetic seal, conductive" : cls == "N" ? "N - hermetic seal, crimp termination, conductive" : $"{cls} - not a hermetic class", "MIL-DTL-26482J table I"));
        if (cls != i.cls) w.Add($"{ms} is class {i.cls}");
        f.Add(new(sh, "Shell Size", $"Shell size {sh}"));
        f.Add(new(t, "Termination / Shell Material", t switch
        {
            "A" => "A - solder cup, stainless steel shell", "B" => "B - eyelet, stainless steel shell", "C" => "C - solder cup, ferrous alloy shell",
            "D" => "D - crimp termination, ferrous alloy shell (series 2)", _ => "Y - eyelet, ferrous alloy shell (series 1 only)"
        }, "MIL-DTL-26482J 1.2.3"));
        if (i.cls == "N" && t != "D") w.Add("class N receptacles use termination type D");
        if (i.cls == "H" && t is "D" or "Y") w.Add($"termination {t} is not used on series 2 class H receptacles");
        if (ms == "MS3443" && t is "A" or "B") w.Add("MS3443C: PIN MS3443H*C*** supersedes MS3443H*A*** and MS3443H*B***");
        f.Add(new(ins, "Insert Arrangement", $"Arrangement {sh}-{ins}", "MIL-STD-1669"));
        f.Add(new(ct, "Contact Style", ct switch { "P" => "Pin contacts", "S" => "Socket contacts", "C" => "Feedthrough contacts", "A" => "Less pin contacts", _ => "Less socket contacts" }, "MIL-DTL-26482J 1.2.5"));
        f.Add(new(pos == "" ? "(none)" : pos, "Insert Position", pos == "" ? "Normal" : MS26482Keying(pos)));
        w.Add($"mates with MS3475 and MS3476 ({i.rev})");
        if (ms is "MS3440" or "MS3442" or "MS3443" or "MS3449") w.Add("inactive for new design after 15 December 1998");
        if (ms == "MS3473") w.Add("MS3473 is cancelled with no superseding document");
        return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482 Series 2 hermetic", f, "Note: " + string.Join("; ", w) + ".");
    }

    private static DecodeResult DecodeMS26482(string pn, string prefix)
    {
        // MIL-DTL-26482H 1.1.1: series 1  MS<sheet><class><shell>-<insert><contact>[position][finish]  e.g. MS3114E12-10PYT
        //                       series 2  MS<sheet><class><shell>-<insert><contact>[position]          e.g. MS3470L12-10PY
        var fields = new List<DecodedField> { new(prefix, "MS Sheet / Shell Style", MS26482PrefixInfo(prefix), "MIL-DTL-26482H Supplement 1") };
        bool s2 = prefix.StartsWith("MS347");
        // Series 1 hermetic receptacles (class H): MS<sheet>H<shell><termination A/B/C/Y><insert><contact>[position], e.g. MS3113H12C10PW
        var hm = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], @"^H(\d{1,2})([ABCY])(\d{1,3})([PS])([WXYZ])?$");
        if (!s2 && hm.Success)
        {
            var hw = new List<string>();
            if (prefix is not ("MS3113" or "MS3114")) hw.Add($"{prefix} has no class H");
            if (prefix == "MS3113" && hm.Groups[4].Value == "S") hw.Add("MS3113J shows a pin insert only");
            fields.Add(new("H", "Class", "H - hermetic seal, solder terminations", "MIL-DTL-26482J table I"));
            fields.Add(new(hm.Groups[1].Value, "Shell Size", $"Shell size {hm.Groups[1].Value}"));
            fields.Add(new(hm.Groups[2].Value, "Termination / Shell Material", hm.Groups[2].Value switch
            {
                "A" => "A - solder cup, stainless steel shell", "B" => "B - eyelet, stainless steel shell",
                "C" => "C - solder cup, tin-plated ferrous alloy shell", _ => "Y - eyelet, tin-plated ferrous alloy shell"
            }, "MIL-DTL-26482J 1.2.3"));
            fields.Add(new(hm.Groups[3].Value, "Insert Arrangement", $"Arrangement {hm.Groups[1].Value}-{hm.Groups[3].Value}", "MIL-STD-1669"));
            fields.Add(new(hm.Groups[4].Value, "Contact Style", hm.Groups[4].Value == "P" ? "Pin contacts" : "Socket contacts"));
            var hp = hm.Groups[5].Value;
            fields.Add(new(hp == "" ? "(none)" : hp, "Insert Position", hp == "" ? "Normal (no letter)" : MS26482Keying(hp)));
            hw.Add(prefix == "MS3113" ? "MS3113 is inactive for new design (10 Jun 1993) and not for Air Force use - MS3113J points to MS3443"
                                      : "MS3114 class H is inactive for new design - MS3114M points to MS3449");
            return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482 Series 1, hermetic", fields, "Note: " + string.Join("; ", hw) + ".");
        }
        if (prefix == "MS3119")
        {
            // MS3119E w/Amd 2: MS3119E12-3WD - adapter, no contact style; finish letter only when not W
            var am = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], @"^([A-Z])(\d{1,2})-(\d{1,3})([WXYZ])?(-?(?:AA|AB|[DTKVZ]))?$");
            if (!am.Success)
                return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482 Series 1", fields,
                    "Does not follow the MS3119E pattern MS3119E<shell>-<insert>[W/X/Y/Z][finish], e.g. MS3119E12-3W. The sheet's PIN has no contact style letter.");
            var aw = new List<string>();
            if (am.Groups[1].Value != "E") aw.Add($"MS3119E lists class E only");
            fields.Add(new(am.Groups[1].Value, "Class", MS26482Class(am.Groups[1].Value)));
            fields.Add(new(am.Groups[2].Value, "Shell Size", $"Shell size {am.Groups[2].Value}"));
            fields.Add(new(am.Groups[3].Value, "Insert Arrangement", $"Arrangement {am.Groups[2].Value}-{am.Groups[3].Value}", "MIL-STD-1669"));
            var apos = am.Groups[4].Value;
            fields.Add(new(apos == "" ? "(none)" : apos, "Insert Position", apos == "" ? "Normal (no letter)" : MS26482Keying(apos)));
            fields.Add(new(am.Groups[5].Value == "" ? "(none)" : am.Groups[5].Value, "Finish", am.Groups[5].Value == "" ? "W - cadmium (default, no letter)" : $"Finish {am.Groups[5].Value.TrimStart('-')}", "MIL-DTL-26482J 3.3.9.4"));
            aw.Add("MS3119 is inactive for new design (15 Dec 1998)");
            return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482 Series 1, thru-bulkhead adapter", fields, "Note: " + string.Join("; ", aw) + ".");
        }
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], s2 ? @"^([A-Z])(\d{1,2})-(\d{1,3})([PSABC])([WXYZ])?$"
                                                                                : @"^([A-Z])(\d{1,2})-(\d{1,3})([PSABC])([WXYZ])?(-?(?:AA|AB|[DTKVZ]))?$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482", fields,
                s2 ? "Does not follow the series 2 pattern MS<sheet> class shell-insert contact [W/X/Y/Z], e.g. MS3470L12-10PY."
                   : "Does not follow the series 1 pattern MS<sheet> class shell-insert contact [W/X/Y/Z] [D/T/K], e.g. MS3114E12-10PYT.");
        var warn = new List<string>();
        string cls = m.Groups[1].Value;
        fields.Add(new(cls, "Class", MS26482Class(cls)));
        var ok = s2 ? "ALWKTDSN" : "EPJFH";
        if (s2 && cls == "E") warn.Add("series 2 class E was cancelled and superseded by class L (MS3470E; MIL-DTL-26482J table I note 1)");
        if (s2 && cls == "Z") warn.Add("series 2 class Z was cancelled and superseded by class K (MS3470E)");
        if (!ok.Contains(cls)) warn.Add($"class {cls} is not a series {(s2 ? "2" : "1")} class");
        fields.Add(new(m.Groups[2].Value, "Shell Size", $"Shell size {m.Groups[2].Value}"));
        fields.Add(new(m.Groups[3].Value, "Insert Arrangement", $"Arrangement {m.Groups[2].Value}-{m.Groups[3].Value}", "MIL-STD-1669"));
        fields.Add(new(m.Groups[4].Value, "Contact Style", m.Groups[4].Value switch
        {
            "P" => "Pin contacts", "S" => "Socket contacts", "C" => "Feedthrough contacts",
            "A" => "Less pin contacts (non-standard complement)", _ => "Less socket contacts (non-standard complement)"
        }));
        var pos = m.Groups[5].Value;
        fields.Add(new(pos == "" ? "(none)" : pos, "Insert Position", pos == "" ? "Normal (no letter)" : MS26482Keying(pos)));
        if (!s2)
        {
            var fin = m.Groups[6].Value;
            fields.Add(new(fin == "" ? "(none)" : fin, "Finish", fin switch
            {
                "" => "W - cadmium (default, no letter)", "T" => "T - nickel fluorocarbon polymer", "K" => "K - zinc-nickel, black",
                "V" => "V - tin-zinc (not approved for NAVAIR use)", "-AA" or "AA" => "AA - tri-nickel alloy (not approved for NAVAIR use)",
                "-AB" or "AB" => "AB - tin-zinc, 1000 h salt spray (not approved for NAVAIR use)",
                "D" => "D - pure electrodeposited aluminum (MIL-DTL-26482H); not in the MIL-DTL-26482J series 1 finish list, though MS3114M still cites it",
                _ => "Z - cited by MS3119E; not in the MIL-DTL-26482J series 1 finish list"
            }, "MIL-DTL-26482J 3.3.9.4"));
        }
        return new DecodeResult(pn, "MIL-DTL-26482", $"MIL-DTL-26482 Series {(s2 ? "2" : "1")}", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }
    //          prefix class insert contact
    private static DecodeResult DecodeMS5015(string pn, string prefix)
    {
        // MIL-DTL-5015H 6.6: MS<sheet> <class> [material S/T] <shell>-<insert> <contact> [position]   e.g. MS3400D18-10PW
        var fields = new List<DecodedField> { new(prefix, "MS Sheet / Shell Style", MS5015PrefixInfo(prefix), "MIL-DTL-5015H 6.3") };
        string series = prefix.StartsWith("MS310") ? "I (solder)" : prefix.StartsWith("MS345") ? "III (rear release crimp)" : "II (front release crimp)";
        // Series II front-release sheets: classes listed on the last MIL revision of each sheet; all cancelled 23 Dec 2009.
        var s2 = new Dictionary<string, (string classes, string rev, string sae)>
        {
            ["MS3400"] = ("D K L U W", "MS3400G", "SAE-AS34001"), ["MS3401"] = ("D L U W", "MS3401G", "SAE-AS34011"),
            ["MS3402"] = ("D L U W", "MS3402G", "SAE-AS34021"), ["MS3404"] = ("D L U", "MS3404G", "SAE-AS34041"),
            ["MS3406"] = ("D K L U W", "MS3406H", "SAE-AS34061"), ["MS3408"] = ("D L", "MS3408D", "SAE-AS34081"),
            ["MS3409"] = ("D", "MS3409B", "SAE-AS34091"),
        };
        var djm = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], @"^DJ(S)?(\d{2})([A-H])(\d{1,3})([PSDEAB])([WXYZ])?$");
        if (djm.Success)
        {
            var dw = new List<string>();
            var bs = prefix is "MS3408" ? "MS3188" : prefix is "MS3409" ? "MS3189" : "MS3437";
            if (!(prefix is "MS3400" or "MS3401" or "MS3406" or "MS3408" or "MS3409")) dw.Add($"{prefix} has no class DJ assembly");
            var code = djm.Groups[2].Value;
            var shellName = code switch { "10" => "10S", "11" => "10SL", "13" => "12S", "15" => "14S", "17" => "16S", _ => code };
            var djLet = new Dictionary<string, string> { ["10"] = "ABD", ["11"] = "ABD", ["12"] = "ABDE", ["13"] = "ABDE", ["14"] = "ABDE", ["15"] = "ABDE",
                ["16"] = "ABDE", ["17"] = "ABDE", ["18"] = "ABEF", ["20"] = "ABEFG", ["22"] = "ABDEFGH", ["24"] = "ABDEFG", ["28"] = "ABDE", ["32"] = "ABDE",
                ["36"] = "ABDEFG", ["40"] = "ABDEF", ["44"] = "ABDEF", ["48"] = "ABDE" };
            if (!djLet.TryGetValue(code, out var lets)) dw.Add($"{code} is not a class DJ shell code");
            else
            {
                if (prefix is "MS3408" or "MS3409" && code == "24") lets = "ADEFG";
                if (!lets.Contains(djm.Groups[3].Value)) dw.Add($"sealing letter {djm.Groups[3].Value} is not listed for shell {code} on the {prefix} assembly table (listed: {string.Join(", ", lets.ToCharArray())})");
            }
            fields.Add(new("DJ", "Class", "DJ - high-impact shock, connector with backshell assembly for jacketed cable", "MIL-DTL-5015H table XIX"));
            if (djm.Groups[1].Value != "") fields.Add(new("S", "Shell Material", "Stainless steel"));
            fields.Add(new(code, "Shell Size", $"Shell size {shellName} (DJ code {code}, MIL-DTL-5015H 6.6.3)"));
            fields.Add(new(djm.Groups[3].Value, "Sealing Range", $"Cable sealing range letter {djm.Groups[3].Value} of the {bs} backshell - see the {prefix} assembly table"));
            fields.Add(new(djm.Groups[4].Value, "Insert Arrangement", $"Arrangement {shellName}-{djm.Groups[4].Value}", "MIL-STD-1651"));
            fields.Add(new(djm.Groups[5].Value, "Contact Designator", djm.Groups[5].Value switch
            {
                "P" => "Pin contacts", "S" => "Socket contacts", "D" => "16-22 pin contacts in lieu of 16-16 (or 12-16 in lieu of 12-12)",
                "E" => "16-22 socket contacts in lieu of 16-16 (or 12-16 in lieu of 12-12)", "A" => "Less pin contacts", _ => "Less socket contacts"
            }));
            var dp = djm.Groups[6].Value;
            fields.Add(new(dp == "" ? "(none)" : dp, "Insert Position", dp == "" ? "Normal" : $"Alternate insert position {dp} (MIL-STD-1651)"));
            if (s2.TryGetValue(prefix, out var di)) dw.Add($"{prefix} was cancelled 23 Dec 2009 and superseded by {di.sae}; last MIL revision {di.rev}. The connector itself is marked with the class D number");
            return new DecodeResult(pn, "MIL-DTL-5015", "MIL-DTL-5015 Series II (front release crimp), class DJ assembly", fields, "Note: " + string.Join("; ", dw) + ".");
        }
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..],
            @"^(DJ|[A-Z])([ST])?(\d{1,2}(?:SL|S)?)([-CY])(\d{1,3})([PSCDEAB])([WXYZ])?(\(C\)|C)?$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-5015", $"MIL-DTL-5015 Series {series}", fields,
                "Does not follow the pattern MS<sheet> class [S/T] shell-insert contact [W/X/Y/Z], e.g. MS3400D18-10PW.");
        var warn = new List<string>();
        string cls = m.Groups[1].Value;
        fields.Add(new(cls, "Class", MS5015Class(cls), "MIL-DTL-5015H table XIX"));
        if (!"A B C D DJ E F H K L P R U W".Split(' ').Contains(cls)) warn.Add($"class {cls} is not a MIL-DTL-5015 class");
        bool solderSheet = prefix.StartsWith("MS310");
        if (solderSheet && cls is "L" or "U" or "W" or "DJ") warn.Add($"class {cls} is a crimp-contact class but {prefix} is a solder sheet");
        if (!solderSheet && cls is "A" or "B" or "C" or "E" or "F" or "P") warn.Add($"class {cls} is a solder-contact class but {prefix} is a crimp sheet");
        if (s2.TryGetValue(prefix, out var si))
        {
            if (!si.classes.Split(' ').Contains(cls)) warn.Add($"class {cls} is not listed on {si.rev} (classes {si.classes.Replace(" ", ", ")})");
            warn.Add($"{prefix} was cancelled 23 Dec 2009 and superseded by {si.sae}; last MIL revision {si.rev}");
        }
        if (m.Groups[2].Value != "")
            fields.Add(new(m.Groups[2].Value, "Shell Material", m.Groups[2].Value == "S" ? "Stainless steel" : "Ferrous alloy (cadmium, or fused tin for class H)"));
        fields.Add(new(m.Groups[3].Value, "Shell Size", $"Shell size {m.Groups[3].Value}"));
        if (m.Groups[4].Value != "-")
            fields.Add(new(m.Groups[4].Value, "Termination (class H)", m.Groups[4].Value == "C" ? "Solder cup" : "Eyelet"));
        fields.Add(new(m.Groups[5].Value, "Insert Arrangement", $"Arrangement {m.Groups[3].Value}-{m.Groups[5].Value}", "MIL-STD-1651"));
        fields.Add(new(m.Groups[6].Value, "Contact Designator", m.Groups[6].Value switch
        {
            "P" => "Pin contacts", "S" => "Socket contacts", "C" => "Feed through",
            "D" => "16-22 pin contacts in lieu of 16-16 (or 12-16 in lieu of 12-12, series II)",
            "E" => "16-22 socket contacts in lieu of 16-16 (or 12-16 in lieu of 12-12, series II)",
            "A" => "Less pin contacts", _ => "Less socket contacts"
        }));
        var pos = m.Groups[7].Value;
        fields.Add(new(pos == "" ? "(none)" : pos, "Insert Position", pos == "" ? "Normal" : $"Alternate insert position {pos} (MIL-STD-1651)"));
        if (m.Groups[8].Value != "")
        {
            fields.Add(new(m.Groups[8].Value, "Modification Letter", "C - AN/MS modification letter (marked on the part); not a class or finish", "MS3107C PIN example; MIL-DTL-5015H 6.11-6.13"));
            if (!(prefix.StartsWith("MS310"))) warn.Add("a modification letter is only shown on series I (MS310x) sheets");
            else warn.Add("MIL-DTL-5015H 6.12-6.13: the modification letter has no bearing on interchangeability of pin contact connectors; socket connectors marked AN without the letter need probe-damage certification to replace lettered parts");
        }
        // series I classes: one figure per class on the last revision of each sheet
        var s1 = new Dictionary<string, (string classes, string rev)>
        {
            ["MS3100"] = ("A C E F K R", "MS3100F"), ["MS3101"] = ("A B E F R", "MS3101D"), ["MS3102"] = ("A C E K R", "MS3102E"),
            ["MS3106"] = ("A E F K R", "MS3106D"), ["MS3108"] = ("A B E K R", "MS3108D"), ["MS3107"] = ("A B", "MS3107C"),
        };
        if (s1.TryGetValue(prefix, out var s1i) && !s1i.classes.Split(' ').Contains(cls))
        {
            string qpl = (prefix, cls) switch
            {
                ("MS3101", "C") => " - QPL-50151 lists ITT Cannon for MS3100, MS3101 and MS3102 classes A and C as one group",
                ("MS3102", "F") => " - MIL-DTL-5015H 6.1q refers to MS3102 (F and R), and QPL-50151 groups MS3102 with class F",
                ("MS3108", "F") => " - QPL-50151 groups MS3108 with classes R and F",
                _ => ""
            };
            warn.Add($"class {cls} has no figure on {s1i.rev} (classes {s1i.classes.Replace(" ", ", ")}){qpl}");
        }
        if (series.StartsWith("I ")) warn.Add("all series I (solder) classes are cancelled or inactive for new design (MIL-DTL-5015H 6.3k) - check the MS sheet");
        return new DecodeResult(pn, "MIL-DTL-5015", $"MIL-DTL-5015 Series {series}", fields,
            warn.Count > 0 ? "Check: " + string.Join("; ", warn) + "." : null);
    }

    // ── MIL-DTL-83513 Micro-D (M83513/XX-NNT) ────────────────────────────────
    // Pattern: M83513/03  -  9  P
    //          prefix     dash contacts type
    private static DecodeResult DecodeM83513(string pn)
    {
        // Slash sheet groups and shell size codes per the Milnec micro-D catalog cross-reference and PCB datasheets
        // (e.g. "9 Pin MDP4 (M83513/10-A Type)"). The full PIN suffix needs the MIL-DTL-83513 slash sheets (not on file).
        var fields = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^M83513/(\d{2})-([A-H])(.*)$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-83513", "MIL-DTL-83513 Micro-D", fields,
                "Does not follow M83513/<sheet>-<size letter A-H>... The size is a letter (A = 9 ... H = 100 contacts), not a contact count.");
        fields.Add(new($"M83513/{m.Groups[1].Value}", "Slash Sheet", M83513SlashSheet(m.Groups[1].Value), "Milnec micro-D catalog cross-reference"));
        fields.Add(new(m.Groups[2].Value, "Size", m.Groups[2].Value switch
        {
            "A" => "9 contacts", "B" => "15 contacts", "C" => "21 contacts", "D" => "25 contacts",
            "E" => "31 contacts", "F" => "37 contacts", "G" => "51 contacts", _ => "100 contacts"
        }));
        if (m.Groups[3].Value != "")
            fields.Add(new(m.Groups[3].Value, "Remaining Codes", "Termination / finish / hardware codes - see the slash sheet"));
        return new DecodeResult(pn, "MIL-DTL-83513", "MIL-DTL-83513 Micro-D", fields,
            "Only the sheet and size are decoded; the MIL-DTL-83513 slash sheets are not on file yet.");
    }

    // ── MIL-DTL-83723 (M83723/71...) ─────────────────────────────────────────
    // Pattern: M83723/71  W  10  3  P  N
    //          prefix    class shell insert type keying
    // MIL-DTL-83723 Series II threaded sheets on file: /17B-/24C (all w/Amendments, 26 Jan 2024). Inserts per MIL-STD-1651.
    private static readonly Dictionary<string, (string desc, string rev, string classes)> M83723Series2 = new()
    {
        ["17"] = ("Receptacle, cable connecting, threaded coupling, crimp socket contacts", "MIL-DTL-83723/17B w/Amendment 4", "A, G, R"),
        ["18"] = ("Receptacle, cable connecting, threaded coupling, crimp pin contacts", "MIL-DTL-83723/18B w/Amendment 4", "A, G, R"),
        ["19"] = ("Receptacle, wall mount, threaded coupling, crimp socket contacts", "MIL-DTL-83723/19C w/Amendment 4", "A, G, K, R"),
        ["20"] = ("Receptacle, wall mount, threaded coupling, crimp pin contacts", "MIL-DTL-83723/20C w/Amendment 4", "A, G, K, R"),
        ["22"] = ("Receptacle, box mount, threaded coupling, crimp pin contacts", "MIL-DTL-83723/22B w/Amendment 4", "A, G, R"),
        ["52"] = ("Plug, threaded coupling, self-locking, crimp pin contacts (CANCELLED 26 Apr 1989 - procure MS3459 of MIL-C-5015)", "MIL-C-83723/52B", "K"),
        ["53"] = ("Plug, threaded coupling, self-locking, crimp socket contacts (CANCELLED 7 Sep 2001 - replaced by MS3459 of MIL-DTL-5015)", "MIL-C-83723/53B", "K"),
        ["21"] = ("Receptacle, box mount, threaded coupling, crimp socket contacts", "MIL-DTL-83723/21B w/Amendment 4", "A, G, R"),
        ["23"] = ("Plug, threaded coupling, crimp socket contacts", "MIL-DTL-83723/23D w/Amendment 3", "A, G, K, R"),
        ["24"] = ("Plug, threaded coupling, crimp pin contacts", "MIL-DTL-83723/24C w/Amendment 4", "A, G, K, R"),
    };
    private static readonly Dictionary<string, string> M83723S2Shell = new()
    {
        ["08"] = "8S", ["10"] = "10S", ["11"] = "10SL", ["12"] = "12", ["13"] = "12S", ["14"] = "14", ["15"] = "14S", ["16"] = "16", ["17"] = "16S",
        ["18"] = "18", ["20"] = "20", ["22"] = "22", ["24"] = "24", ["28"] = "28", ["32"] = "32", ["36"] = "36", ["40"] = "40"
    };
    private static DecodeResult DecodeM83723Series2(string pn, string sheet)
    {
        var info = M83723Series2[sheet];
        var f = new List<DecodedField>(); var warn = new List<string>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^M83723/(\d{2})([A-Z])(\d{2})(\d{2})([NWXYZ])$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-83723", "MIL-DTL-83723 Series II", f, $"Does not follow M83723/{sheet}<class><shell 2 digits><insert 2 digits><N|W|X|Y|Z>, e.g. M83723/{sheet}R0801N.");
        string cls = m.Groups[2].Value, shell = m.Groups[3].Value, ins = m.Groups[4].Value, pos = m.Groups[5].Value;
        f.Add(new($"M83723/{sheet}", "Slash Sheet", $"Series II - {info.desc}", sheet is "52" or "53" ? info.rev : $"{info.rev}; inactive for new design after 13 July 1976"));
        f.Add(new(cls, "Class", cls switch
        {
            "A" => "A - aluminum, anodize (nonconductive)", "G" => "G - stainless steel, passivated",
            "K" => "K - stainless steel, passivated, firewall", "R" => "R - aluminum, electroless nickel", _ => $"Class {cls}"
        }, $"Classes on this sheet: {info.classes}"));
        if (!info.classes.Contains(cls)) warn.Add($"class {cls} is not on MIL-DTL-83723/{sheet} (classes {info.classes})");
        var asShell = M83723S2Shell.GetValueOrDefault(shell);
        f.Add(new(shell, "Shell Size", asShell == null ? $"Shell {shell} - not a Series II shell code" : $"Shell code {shell} = SAE-AS50151 shell {asShell}"));
        if (asShell == null || (sheet == "21" && shell == "22")) warn.Add($"shell {shell} is not in the MIL-DTL-83723/{sheet} figure 1 table");
        var c = ConnectorLookup?.Invoke(pn);
        if (c != null)
            f.Add(new(ins, "Insert Arrangement", $"{c.InsertArrangement}: {c.ContactCount} contacts, size {c.ContactSize}", "MIL-STD-1651B"));
        else
        {
            f.Add(new(ins, "Insert Arrangement", $"Arrangement {shell}-{int.Parse(ins)}", "MIL-STD-1651"));
            if (warn.Count == 0) warn.Add($"arrangement {shell}-{int.Parse(ins)} with position {pos} is not an active or inactive MIL-STD-1651B arrangement for this shell (it may be cancelled)");
        }
        f.Add(new(pos, "Polarizing Position", pos == "N" ? "Normal" : $"Alternate position {pos} (MIL-STD-1651)"));
        warn.Add(sheet is "52" or "53" ? $"Decoded from {info.rev} and MIL-STD-1651B w/Change 2" : $"Decoded from {info.rev} and MIL-STD-1651B w/Change 2. Qualification is not required for this sheet; first article inspection when specified in the contract.");
        return new DecodeResult(pn, "MIL-DTL-83723", "MIL-DTL-83723 Series II", f, string.Join(". ", warn.Select(w => char.ToUpper(w[0]) + w[1..])));
    }

    // MIL-C-83723 Series I bayonet sheets (all cancelled 26 Apr 1989): last full revisions from ASSIST scans. Inserts per MIL-STD-1669.
    private static readonly Dictionary<string, (string desc, string rev, string classes, string ms, int minShell)> M83723Series1 = new()
    {
        ["01"] = ("Receptacle, narrow flange mount, crimp socket contacts", "MIL-C-83723/1B", "A, G, R", "MS3470", 8),
        ["02"] = ("Receptacle, narrow flange mount, crimp pin contacts", "MIL-C-83723/2B", "A, G, R", "MS3470", 8),
        ["03"] = ("Receptacle, wide flange mount, crimp socket contacts", "MIL-C-83723/3B", "A, G, R", "MS3472", 10),
        ["04"] = ("Receptacle, wide flange mount, crimp pin contacts", "MIL-C-83723/4B", "A, G, R", "MS3472", 10),
        ["05"] = ("Receptacle, single hole mount, crimp socket contacts", "MIL-C-83723/5C", "A, G, R", "MS3474", 8),
        ["06"] = ("Receptacle, single hole mount, crimp pin contacts", "MIL-C-83723/6C", "A, G, R", "MS3474", 8),
        ["07"] = ("Receptacle, cable connecting, crimp socket contacts", "MIL-C-83723/7B", "A, G, R", "MS3471", 8),
        ["08"] = ("Receptacle, cable connecting, crimp pin contacts", "MIL-C-83723/8B", "A, G, R", "MS3471", 8),
        ["09"] = ("Receptacle, narrow flange mount, solder pin contacts", "MIL-C-83723/9B", "H", "MS3440", 10),
        ["10"] = ("Receptacle, wide flange mount, solder pin contacts", "MIL-C-83723/10B", "H", "MS3442", 10),
        ["11"] = ("Receptacle, solder flange mount, solder pin contacts", "MIL-C-83723/11B", "H", "MS3443", 10),
        ["12"] = ("Receptacle, single hole mount, solder pin contacts", "MIL-C-83723/12B", "H", "MS3449", 10),
        ["13"] = ("Plug, crimp socket contacts", "MIL-C-83723/13B", "A, G, R", "MS3476", 8),
        ["14"] = ("Plug, crimp pin contacts", "MIL-C-83723/14B", "A, G, R", "MS3476", 8),
        ["36"] = ("Plug, prewired pin contacts (shell 8, inserts 8-2, 8-3, 8-4)", "MIL-C-83723/36A", "A, G, R", "no replacement", 8),
        ["37"] = ("Plug, prewired socket contacts (shell 8, inserts 8-2, 8-3, 8-4)", "MIL-DTL-83723/37B w/Amendment 1", "A, G, R", "", 8),
        ["38"] = ("Receptacle, narrow flange mount, prewired pin contacts", "MIL-C-83723/38A", "A, G, R", "no replacement", 8),
        ["39"] = ("Receptacle, narrow flange mount, prewired socket contacts", "MIL-C-83723/39A", "A, G, R", "no replacement", 8),
        ["40"] = ("Receptacle, wide flange mount, prewired pin contacts", "MIL-C-83723/40A", "A, G, R", "no replacement", 8),
        ["41"] = ("Receptacle, wide flange mount, prewired socket contacts", "MIL-C-83723/41A", "A, G, R", "no replacement", 8),
        ["48"] = ("Plug, RFI grounding, prewired pin contacts", "MIL-C-83723/48A", "A, G, R", "no replacement", 8),
        ["49"] = ("Plug, RFI grounding, prewired socket contacts", "MIL-C-83723/49A", "A, G, R", "no replacement", 8),
        ["42"] = ("Plug, RFI grounding, crimp pin contacts", "MIL-C-83723/42A", "G, R", "MS3475", 8),
        ["43"] = ("Plug, RFI grounding, crimp socket contacts", "MIL-C-83723/43A", "G, R", "MS3475", 8),
    };
    private static DecodeResult DecodeM83723Series1(string pn, string sheet)
    {
        var info = M83723Series1[sheet];
        var f = new List<DecodedField>(); var warn = new List<string>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^M83723/(\d{2})([A-Z])(\d{2})(\d{2})([NWXYZ])$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-83723", "MIL-C-83723 Series I", f, $"Does not follow M83723/{sheet}<class><shell 2 digits><insert 2 digits><N|W|X|Y|Z>, e.g. M83723/{sheet}R2255N.");
        string cls = m.Groups[2].Value, shell = m.Groups[3].Value, ins = m.Groups[4].Value, pos = m.Groups[5].Value;
        f.Add(new($"M83723/{sheet}", "Slash Sheet", $"Series I (bayonet) - {info.desc}", sheet == "37" ? $"{info.rev}; inactive for new design as of 25 May 1993" : info.ms == "no replacement" ? $"{info.rev}; CANCELLED 26 Apr 1989 without replacement" : $"{info.rev}; CANCELLED 26 Apr 1989 - procure as {info.ms} of MIL-C-26482"));
        f.Add(new(cls, "Class", cls switch
        {
            "A" => "A - aluminum alloy", "R" => "R - aluminum alloy", "G" => "G - corrosion resistant steel",
            "H" => "H - cold rolled steel, solder contacts", _ => $"Class {cls}"
        }, $"Classes on this sheet: {info.classes}"));
        if (!info.classes.Contains(cls)) warn.Add($"class {cls} is not on {info.rev} (classes {info.classes}); it may come from an earlier revision");
        var sz = int.Parse(shell);
        f.Add(new(shell, "Shell Size", $"Shell size {sz}"));
        if (sz < info.minShell || sz > (info.desc.Contains("prewired") ? 8 : 24) || sz % 2 == 1) warn.Add($"shell {sz} is not in the {info.rev} dimension table ({(info.desc.Contains("prewired") ? "shell 8 only" : $"shells {info.minShell}-24")})");
        var c = ConnectorLookup?.Invoke(pn);
        if (c != null) f.Add(new(ins, "Insert Arrangement", $"{c.InsertArrangement}: {c.ContactCount} contacts, size {c.ContactSize}", "MIL-STD-1669A"));
        else
        {
            f.Add(new(ins, "Insert Arrangement", $"Arrangement {sz}-{int.Parse(ins)}", "MIL-STD-1669"));
            if (warn.Count == 0) warn.Add($"arrangement {sz}-{int.Parse(ins)} with position {pos} is not in MIL-STD-1669A");
        }
        f.Add(new(pos, "Insert Position", pos == "N" ? "Normal" : $"Alternate position {pos} (MIL-STD-1669)"));
        warn.Add($"Decoded from {info.rev} and MIL-STD-1669A w/Change 2");
        return new DecodeResult(pn, "MIL-DTL-83723", "MIL-C-83723 Series I", f, string.Join(". ", warn.Select(w => char.ToUpper(w[0]) + w[1..])));
    }

    private static DecodeResult DecodeM83723(string pn)
    {
        var s2 = System.Text.RegularExpressions.Regex.Match(pn, @"^M83723/(\d{2})");
        if (s2.Success && M83723Series2.ContainsKey(s2.Groups[1].Value)) return DecodeM83723Series2(pn, s2.Groups[1].Value);
        if (s2.Success && M83723Series1.ContainsKey(s2.Groups[1].Value)) return DecodeM83723Series1(pn, s2.Groups[1].Value);
        // MIL-DTL-83723G 3.7.1: M83723/<sheet><class><shell><insert 2 digits><position>   e.g. M83723/72W808N
        var fields = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^M83723/(\d{2})([A-Z])(\d{1,2})(\d{2})([N1-9Y])$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-83723", "MIL-DTL-83723 Series III", fields,
                "Does not follow the pattern M83723/<sheet><class><shell><insert 2 digits><position>, e.g. M83723/72W808N.");
        string sheet = m.Groups[1].Value, cls = m.Groups[2].Value, shell = m.Groups[3].Value, ins = m.Groups[4].Value, pos = m.Groups[5].Value;
        var warn = new List<string>();
        fields.Add(new($"M83723/{sheet}", "Slash Sheet", M83723SlashSheet(sheet), "MIL-DTL-83723G"));
        fields.Add(new(cls, "Class", cls switch
        {
            "A" => "A - aluminum, anodize (nonconductive)", "G" => "G - stainless steel, passivated",
            "K" => "K - stainless steel, passivated, firewall (threaded sheets)", "M" => "M - aluminum, electrodeposited aluminum",
            "R" => "R - aluminum, electroless nickel", "T" => "T - aluminum, nickel fluorocarbon polymer",
            "W" => "W - aluminum, olive drab cadmium", "Z" => "Z - aluminum, zinc-nickel",
            "H" or "J" or "L" or "N" or "P" or "S" or "Y" => $"{cls} - hermetic or firewall class; depends on the spec sheet",
            _ => $"Class {cls} - not a MIL-DTL-83723 class"
        }, "MIL-DTL-83723G 1.2 / table I"));
        fields.Add(new(shell, "Shell Size", $"Shell size {shell}"));
        fields.Add(new(ins, "Insert Arrangement", $"Arrangement {shell}-{ins}", "MIL-STD-1554"));
        fields.Add(new(pos, "Position", pos switch
        {
            "N" => "Normal", "6" or "7" or "8" or "9" or "Y" => $"Alternate shell key position {pos}",
            _ => $"Insert rotation {pos} (inactive for new design)"
        }, "MIL-STD-1554A"));
        if (shell == "8" && pos is "1" or "2" or "3" or "4" or "5" or "Y") warn.Add($"position {pos} is not available in shell size 8");
        if (M83723SlashSheet(sheet).StartsWith("Slash sheet")) warn.Add($"/{sheet} is not one of the sheets the decoder knows (71-78, 82-87, 91, 92, 95, 96)");
        return new DecodeResult(pn, "MIL-DTL-83723", "MIL-DTL-83723 Series III", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    // MIL-DTL-24308 D-subminiature: M24308/<sheet>-<dash>[finish]  (MIL-DTL-24308K w/Amd 1, 1.2 and Table XIV)
    // The dash number is an assigned number from the slash sheet's Table I, so its meaning comes from the database
    // (rule-built from the slash sheets by scripts/gen_24308.py) through ConnectorLookup, set at startup.
    public static Func<string, ConnectorDB.Models.Connector?>? ConnectorLookup { get; set; }

    private static readonly Dictionary<int, (string classes, string desc, bool built)> M24308Sheets = new()
    {
        [1]  = ("D, G", "Receptacle, socket contacts, solder cup", true),
        [2]  = ("D, G", "Receptacle, socket contacts, crimp (removable)", true),
        [3]  = ("D, G", "Plug, pin contacts, solder cup", true),
        [4]  = ("D, G", "Plug, pin contacts, crimp (removable)", true),
        [5]  = ("M, N", "Receptacle, socket contacts, solder cup, non-magnetic", true),
        [6]  = ("M, N", "Receptacle, socket contacts, crimp (removable), non-magnetic", true),
        [7]  = ("M, N", "Plug, pin contacts, solder cup, non-magnetic", true),
        [8]  = ("M, N", "Plug, pin contacts, crimp (removable), non-magnetic", true),
        [9]  = ("H, K", "Plug, pin contacts, hermetic, solder cup or eyelet", true),
        [23] = ("G, M, N, D", "Receptacle, socket contacts, PCB tails (straight or right angle)", true),
        [24] = ("G, M, N, D", "Plug, pin contacts, PCB tails (straight or right angle)", true),
        [25] = ("-", "Male screw lock (hardware)", true),
        [26] = ("-", "Female screw lock (hardware)", true),
        [27] = ("G", "Receptacle, socket contacts, IDC (flat cable)", true),
        [28] = ("G", "Plug, pin contacts, IDC (flat cable)", true),
        [29] = ("D, G, M, N", "Plug, combination layout (2WK2, 5W1)", false),
        [30] = ("D, G, M, N", "Receptacle, combination layout (2WK2, 5W1)", false),
        [31] = ("D, G, M, N", "Plug, combination layout (3W3, 3WK3, 7W2, 11W1)", false),
        [32] = ("D, G, M, N", "Receptacle, combination layout (3W3, 3WK3, 7W2, 11W1)", false),
        [33] = ("D, G, M, N", "Plug, combination layout (5W5, 9W4, 13W3, 17W2, 21W1)", false),
        [34] = ("D, G, M, N", "Receptacle, combination layout (5W5, 9W4, 13W3, 17W2, 21W1)", false),
        [35] = ("D, G, M, N", "Plug, combination layout (8W8, 13W6, 17W5, 21W4, 25W3, 27W2)", false),
        [36] = ("D, G, M, N", "Receptacle, combination layout (8W8, 13W6, 17W5, 21W4, 25W3, 27W2)", false),
        [37] = ("D, G, M, N", "Plug, combination layout (24W7, 36W4, 43W2, 47W1)", false),
        [38] = ("D, G, M, N", "Receptacle, combination layout (24W7, 36W4, 43W2, 47W1)", false),
        [39] = ("D, G, M, N", "Plug, combination layout (46W4)", false),
        [40] = ("D, G, M, N", "Receptacle, combination layout (46W4)", false),
        [41] = ("D, G, M, N", "Plug or receptacle, combination layout (8W2, 19W1, 45W2)", false),
    };

    /// <summary>QPL-24308 qualified sources for a government part number (supplier, maker part number), set at startup.</summary>
    public static Func<string, List<(string Supplier, string Mfr)>>? Qpl24308Lookup { get; set; }

    // MIL-DTL-24308/25K w/Amendment 4 (5 Dec 2022): male screw-lock (jackscrew) assembly, rack and panel
    private static DecodeResult DecodeM24308Sheet25(string pn, string dash, string fin)
    {
        const string src = "MIL-DTL-24308/25K w/Amendment 4, 5 December 2022";
        var f = new List<DecodedField>();
        var warn = new List<string>();
        f.Add(new("M24308/25", "Slash Sheet", "Male screw-lock (jackscrew) assembly, rack and panel - captive .112-40 UNC-2A screw in a spring clip that holds on .030-.070 in panels", src));
        var (desc, use, detail) = dash switch
        {
            "6" => ("Configuration B clip. A: see configuration B; B = .250 +.000/-.031 in",
                    "Without shields: connectors MIL-DTL-24308/1, /2, /3, /4, shell sizes 1-6", "Clip .280 \u00b1 .025 wide, .265 \u00b1 .015 tall; alternate configuration B also allowed"),
            "7" => ("Configuration A. A = .555 \u00b1 .015 in, B = .312 \u00b1 .010 in",
                    "With shields per SAE-AS85049/48-2, -3: connectors /3, /4, shell sizes 3 and 4", null),
            "8" => ("Configuration A. A = .656 \u00b1 .015 in, B = .312 \u00b1 .010 in",
                    "With shields per SAE-AS85049/48-2, -3: connectors /3, /4, shell size 5", null),
            "9" => ("Configuration A. A = .555 \u00b1 .015 in, B = .281 \u00b1 .010 in",
                    "Without shields: connectors /1, /2, /3, /4, shell sizes 1-4. With shields: connectors /3, /4 shell sizes 1-2, and /1, /2 shell sizes 1-4", "Supersedes -1, -2, -3 and -4"),
            "10" => ("Configuration A. A = .656 \u00b1 .015 in, B = .281 \u00b1 .010 in",
                    "Without shields: connectors /1, /2, /3, /4, shell size 5. With shields: connectors /1, /2, shell size 5", "Supersedes -5"),
            "1" or "2" or "3" or "4" => ("Inactive for new design - superseded by M24308/25-9", "", null),
            "5" => ("Inactive for new design - superseded by M24308/25-10", "", null),
            _ => ("Not in the figure 1 table", "", null)
        };
        f.Add(new(dash, "Dash Number", desc, detail));
        if (use != "") f.Add(new(dash, "Applicability", use));
        if (dash is "1" or "2" or "3" or "4" or "5") warn.Add($"M24308/25-{dash} is inactive for new design (note 4); new design and logistic support should use M24308/25-{(dash == "5" ? "10" : "9")}{fin}");
        else if (dash is not ("6" or "7" or "8" or "9" or "10")) warn.Add($"dash number -{dash} is not on the sheet (-6 to -10 active, -1 to -5 inactive)");
        f.Add(new(fin == "" ? "(none)" : fin, "Finish", fin switch
        {
            "F" => "Yellow chromate over cadmium per SAE AMS-QQ-P-416",
            "K" => "Zinc nickel per ASTM B841 (class or grade optional, but type AN or BN); underplate optional",
            "T" => "Nickel fluorocarbon polymer; underplate optional",
            "A" => "Pure aluminum per MIL-DTL-83488",
            "Z" => "Zinc: screw per ASTM F1941/F1941M (type AN or BN); clip per ASTM B633 (type V or VI) or aluminum coating",
            "P" => "Corrosion resistant steel, passivated per SAE AMS2700 Method 1, Type 6 or 7, no post treatment",
            "" => "Not given - the part number requires a finish letter",
            _ => "Not a finish code on this sheet"
        }, fin == "F" ? "The sheet notes cadmium and hexavalent chromium are listed hazardous substances (R1, R2, D1)" : null));
        if (fin == "") warn.Add("no finish letter (A, F, K, P, T or Z)");
        else if ("AFKPTZ".IndexOf(fin) < 0) warn.Add($"{fin} is not a finish code (A, F, K, P, T or Z)");
        f.Add(new("Material", "Material", "Screws: cold rolled steel or corrosion resistant steel per ASTM A582/A582M, A555/A555M or A493. Clips: sheet steel or corrosion resistant steel per ASTM A666",
                  "Stainless screws go with stainless clips and cold rolled screws with sheet steel clips; the screw is captive in the clip after assembly by the end user. Socket head cap screws are permitted (note 5)"));
        f.Add(new("Qualification", "Qualification", "Visual examination, shock, vibration, visual examination on 3 samples, each assembled to a mated connector pair with M24308/26-1 or M24308/26-2 attached",
                  "Supplied as an individual order, not by the pair (note 1)"));
        var q = Qpl24308Lookup?.Invoke(pn) ?? new();
        foreach (var (s, m) in q) f.Add(new(m, "Qualified Source", s, "QPL-24308 (published 17 Oct 2026), from the DLA QPD"));
        if (q.Count == 0 && fin != "" && warn.Count == 0) warn.Add($"No qualified source is listed on QPL-24308 (17 Oct 2026) for {pn}; qualified finishes on the QPL are F, P and Z");
        warn.Add($"Decoded from {src}.");
        return new DecodeResult(pn, "MIL-DTL-24308", "MIL-DTL-24308/25 Male Screw-Lock Assembly", f, string.Join(". ", warn.Select(w => char.ToUpper(w[0]) + w[1..])));
    }

    // MIL-DTL-24308/26M w/Amendment 1 (6 Feb 2023): female screw-lock assembly, rack and panel
    private static DecodeResult DecodeM24308Sheet26(string pn, string dash, string fin)
    {
        const string src = "MIL-DTL-24308/26M w/Amendment 1, 6 February 2023";
        var f = new List<DecodedField>();
        var warn = new List<string>();
        f.Add(new("M24308/26", "Slash Sheet", "Female screw-lock assembly, rack and panel (hardware for polarized-shell miniature rectangular connectors)", src));
        f.Add(new(dash, "Dash Number", dash switch
        {
            "1" => "Dimension A = .312 \u00b1 .015 in (7.92 mm)",
            "2" => "Dimension A = .625 \u00b1 .015 in (15.88 mm)",
            _ => "Not in Table I"
        }, "Table I"));
        if (dash is not ("1" or "2")) warn.Add($"dash number -{dash} is not listed in Table I (only -1 and -2)");
        f.Add(new(fin == "" ? "(none)" : fin, "Finish", fin switch
        {
            "F" => "Yellow chromate over cadmium per SAE AMS-QQ-P-416",
            "Z" => "Electrodeposited zinc per ASTM F1941/F1941M (classification code optional, except type must be AN or BN)",
            "K" => "Zinc nickel per ASTM B841 (class or grade optional, but type AN or BN), over a suitable underplate",
            "T" => "Nickel fluorocarbon polymer over a suitable underplate",
            "A" => "Pure aluminum per MIL-DTL-83488",
            "P" => "Corrosion resistant steel, passivated per SAE AMS2700 Method 1, Type 6 or 7, no post treatment",
            "" => "Not given - the part number requires a finish letter",
            _ => "Not a finish code on this sheet"
        }, fin == "F" ? "The sheet notes cadmium and hexavalent chromium are listed hazardous substances (R1, R2, D1)" : null));
        if (fin == "") warn.Add("no finish letter (A, F, K, P, T or Z)");
        else if ("AFKPTZ".IndexOf(fin) < 0) warn.Add($"{fin} is not a finish code (A, F, K, P, T or Z)");
        f.Add(new("Material", "Material", "Cold rolled steel or corrosion resistant steel per ASTM A582/A582M; washer and lock washer cold rolled or corrosion resistant steel per ASTM A582/A582M or ASTM A666"));
        f.Add(new("Hardware", "Configuration", "Hex screw-lock .188 \u00b1 .015 across flats with .112-40 UNC-2B internal thread; .112-40 UNC-2A stud, .219 min full thread; flat washer, lock washer and nut",
                  "Figure 1 prints the threads as \"112-40\" (no leading decimal). Flat washer is a spacer when a tab-type shell is front mounted (note 3); sold individually, not per pair (note 4)"));
        f.Add(new("Torque", "Torque", "Jackpost installation 5 in-lb min, 6 in-lb max; jackpost mating 4 in-lb max"));
        f.Add(new("Qualification", "Qualification", "Per MIL-DTL-24308/25"));
        var q = Qpl24308Lookup?.Invoke(pn) ?? new();
        foreach (var (s, m) in q) f.Add(new(m, "Qualified Source", s, "QPL-24308 (published 17 Oct 2026), from the DLA QPD"));
        if (q.Count == 0 && fin != "" && warn.Count == 0) warn.Add($"No qualified source is listed on QPL-24308 (17 Oct 2026) for {pn}; qualified finishes on the QPL are F, P and Z");
        warn.Add($"Decoded from {src}.");
        return new DecodeResult(pn, "MIL-DTL-24308", "MIL-DTL-24308/26 Female Screw-Lock Assembly", f, string.Join(". ", warn.Select(w => char.ToUpper(w[0]) + w[1..])));
    }

    private static DecodeResult DecodeM24308(string pn)
    {
        const string spec = "MIL-DTL-24308";
        const string name = "MIL-DTL-24308 D-subminiature";
        var fields = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^M24308/(\d+)-(\d+)([A-Z]?)$");
        if (!m.Success)
            return new DecodeResult(pn, spec, name, fields, "Does not follow the pattern M24308/[sheet]-[dash number][finish], e.g. M24308/2-3F.");

        int sheet = int.Parse(m.Groups[1].Value);
        string dash = m.Groups[2].Value, fin = m.Groups[3].Value;
        var warn = new List<string>();

        if (!M24308Sheets.TryGetValue(sheet, out var info))
        {
            fields.Add(new($"M24308/{sheet}", "Slash Sheet", "Not a MIL-DTL-24308 specification sheet"));
            return new DecodeResult(pn, spec, name, fields, $"M24308/{sheet} is not listed in MIL-DTL-24308K Table XIV.");
        }
        if (sheet == 26) return DecodeM24308Sheet26(pn, dash, fin);
        if (sheet == 25) return DecodeM24308Sheet25(pn, dash, fin);
        fields.Add(new($"M24308/{sheet}", "Slash Sheet", info.desc, $"Classes {info.classes}"));

        // the dash number's meaning: look the connector up (D/M/H/K PINs have no suffix; G/N PINs need one)
        var c = ConnectorLookup?.Invoke(pn);
        var any = c ?? (fin == "" ? ConnectorLookup?.Invoke(pn + "F") ?? ConnectorLookup?.Invoke(pn + "Z") : ConnectorLookup?.Invoke($"M24308/{sheet}-{dash}"));
        if (any != null)
        {
            var cls = any.Class ?? "";
            fields.Add(new(dash, "Dash Number",
                $"Class {cls}, shell size {any.ShellSizeNumeric}, {any.ContactCount} x size {any.ContactSize} contacts (arrangement {any.InsertArrangement})",
                any.ShellStyle));
            if (fin == "" && cls is "G" or "N") warn.Add($"this dash number is class {cls}, which needs a finish letter (e.g. {pn}F)");
            if (fin != "" && cls is "D" or "M" or "H" or "K") warn.Add($"class {cls} PINs take no finish letter");
        }
        else if (info.built)
        {
            fields.Add(new(dash, "Dash Number", "Not in this slash sheet's table"));
            warn.Add($"dash number -{dash} is not listed in MIL-DTL-24308/{sheet} Table I");
        }
        else
            fields.Add(new(dash, "Dash Number", $"Assigned number from the MIL-DTL-24308/{sheet} table (sheet not yet in the database)"));

        if (fin != "")
        {
            fields.Add(new(fin, "Finish", fin switch
            {
                "A" => "Pure electrodeposited aluminum",
                "F" => "Cadmium (Navy-SH prohibits cadmium for shipboard use)",
                "K" => "Zinc nickel (class G only)",
                "P" => "Passivated stainless steel",
                "T" => "Nickel fluorocarbon polymer (class G only)",
                "Z" => "Zinc (replaces the old blank suffix)",
                _ => "Not a MIL-DTL-24308 finish code"
            }));
            if ("AFKPTZ".IndexOf(fin) < 0) warn.Add($"{fin} is not a finish code (A, F, K, P, T or Z)");
            if (fin is "K" or "T" && (any?.Class == "N" || info.classes == "M, N")) warn.Add($"finish {fin} is not allowed for class N");
        }
        else
            fields.Add(new("(none)", "Finish", "No suffix: classes D and K nickel, M gold, H tin"));

        return new DecodeResult(pn, spec, name, fields, warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    // ── MIL-DTL-22992 (MS90555 etc.) ─────────────────────────────────────────
    private static DecodeResult DecodeMS22992(string pn, string prefix)
    {
        // MIL-DTL-22992H 1.1.1b, MS90555G / MS90558G: MS<sheet><finish C|N><shell><key><insert 2 digits><P|S>[rotation]  e.g. MS90555C32412SY
        var fields = new List<DecodedField> { new(prefix, "MS Sheet", MS22992PrefixInfo(prefix), "MIL-DTL-22992H class L") };
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], @"^([CN])(\d{2})(\w)(\d{2})([PS])([WXYZ])?$");
        if (prefix == "MS17344" || !m.Success)
            return new DecodeResult(pn, "MIL-DTL-22992", "MIL-DTL-22992", fields, prefix == "MS17344"
                ? "MS17344 is a class C / J / R sheet - its MS sheet is not on file, so it is not decoded."
                : "Does not follow the class L pattern MS<sheet><C|N><shell><key><insert><P|S>[rotation], e.g. MS90555C32412SY.");
        var warn = new List<string>();
        fields.Add(new(m.Groups[1].Value, "Finish", m.Groups[1].Value == "C" ? "C - conductive (grounding), for AC" : "N - non-conductive, for 28 V DC"));
        fields.Add(new(m.Groups[2].Value, "Shell Size", $"Shell size {m.Groups[2].Value}"));
        fields.Add(new(m.Groups[3].Value, "Master Key (voltage)", m.Groups[3].Value switch
        {
            "1" => "1 - 450/480 VAC (Navy ground support)", "4" => "4 - 120/208 VAC 3-phase (or 120 VAC 1-phase)",
            "5" => "5 - 240/416 VAC 3-phase (or 240 VAC 1-phase)", "6" => "6 - 277/480 VAC", "N" => "N - 28 VDC",
            var k => $"Key {k}"
        }, "Amphenol and Milnec class L catalogs"));
        fields.Add(new(m.Groups[4].Value, "Insert Arrangement", $"Arrangement {m.Groups[2].Value}-{m.Groups[4].Value}"));
        var ct = m.Groups[5].Value;
        fields.Add(new(ct, "Contact Type", ct == "P" ? "Pin" : "Socket"));
        if ((prefix is "MS90555" or "MS90557") && ct != "S") warn.Add($"{prefix} is socket only");
        if ((prefix is "MS90556" or "MS90558") && ct != "P") warn.Add($"{prefix} is pin only");
        var rot = m.Groups[6].Value;
        fields.Add(new(rot == "" ? "(none)" : rot, "Insert Rotation", rot == "" ? "Normal" : $"Rotation {rot} (400 Hz)"));
        return new DecodeResult(pn, "MIL-DTL-22992", "MIL-DTL-22992 Class L", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    // ── AS95234 Reverse Bayonet ───────────────────────────────────────────────
    private static DecodeResult DecodeAS95234(string pn)
    {
        // Spacecraft Catalog 802 ordering information: AS95234/<sheet><finish><shell>-<insert><contact>[position]  e.g. AS95234/1W18-10PW
        var fields = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^AS95234/(\d{1,2})(XS|YS|ZS|[ABSWXYZ])(10SL|14S|16S|\d{2})-(\d{1,3})([A-H]|[PS])([WXYZ])?$");
        if (!m.Success)
            return new DecodeResult(pn, "AS95234", "SAE-AS95234 Reverse Bayonet", fields,
                "Does not follow the pattern AS95234/<sheet><finish><shell>-<insert><contact>[position], e.g. AS95234/1W18-10PW.");
        string sheet = m.Groups[1].Value, fin = m.Groups[2].Value, ct = m.Groups[5].Value;
        fields.Add(new($"AS95234/{sheet}", "Slash Sheet", AS95234SlashSheet(sheet)));
        fields.Add(new(fin, "Finish", fin switch
        {
            "A" => "Aluminum, black anodize", "B" => "Stainless steel, black cadmium", "S" => "Stainless steel, passivate",
            "W" => "Aluminum, olive drab cadmium", "X" => "Aluminum, nickel fluorocarbon", "XS" => "Stainless steel, nickel fluorocarbon",
            "Y" => "Aluminum, electrodeposited aluminum", "YS" => "Stainless steel, electrodeposited aluminum",
            "Z" => "Aluminum, zinc-nickel", _ => "Stainless steel, zinc-nickel"
        }));
        fields.Add(new(m.Groups[3].Value, "Shell Size", $"Shell size {m.Groups[3].Value}"));
        fields.Add(new(m.Groups[4].Value, "Insert Arrangement", $"Arrangement {m.Groups[3].Value}-{m.Groups[4].Value}", "MIL-STD-1651"));
        fields.Add(new(ct, "Contact", ct switch
        {
            "P" => "Pin, crimp (M39029/44)", "S" => "Socket, crimp (M39029/45)", "C" => "Pin, solder cup", "D" => "Socket, solder cup",
            "A" => "Less pin contacts", "B" => "Less socket contacts", "E" => "Thru-bulkhead, pin-pin", "F" => "Thru-bulkhead, socket-socket",
            "G" => "Thru-bulkhead, pin-socket", _ => "Thru-bulkhead, socket-pin"
        }));
        var pos = m.Groups[6].Value;
        fields.Add(new(pos == "" ? "(none)" : pos, "Insert Position", pos == "" ? "Normal" : $"Alternate position {pos}"));
        string? warn = (sheet == "13") != (ct is "E" or "F" or "G" or "H") ? "Contact codes E-H are for the /13 thru-bulkhead receptacle only (and /13 uses only E-H)." : null;
        return new DecodeResult(pn, "AS95234", "SAE-AS95234 Reverse Bayonet", fields,
            warn ?? "Decoded from the Spacecraft catalog 802 ordering page; the SAE-AS95234 standard itself is not on file.");
    }

    // ── TE DEUTSCH filter connectors (H91 / HDJ / H92 / H93 / H94 / AS / RR / FDBA / 983 / 984, EvoMax) ─────────
    // Source: TE "DEUTSCH Filter Connectors" catalog 1-1773870-7 (04/26): part number scheme p.80, EvoMax p.21-23,
    // mating compatibility on each series page, MIL-STD-1560 arrangement pages 32-36.
    // These are TE part numbers, not MIL part numbers: the filter values are set by the 4-digit mod number.
    public static readonly System.Text.RegularExpressions.Regex DeutschFilterRx =
        new(@"^(H9[1-4]|HDJ|AS|FDBA|RR|98[34])([0-49])([0-25-79])([FTWZKLJMYN])(\d{1,2})-(\d{1,3})(PS|SP|P|S)([NA-GWXYZ6-9])(\d{0,6})$");
    public static readonly System.Text.RegularExpressions.Regex DeutschEvoRx =
        new(@"^EVO(\d{1,2})-(\d{1,3})([PS])([NA-E])(\d{0,6})$");

    private const string DeutschFilterSource = "TE DEUTSCH Filter Connectors catalog 1-1773870-7 (04/26)";

    // Arrangement labels in the catalog's MIL-STD-1560 pages (pp.32-36) that disagree with MIL-STD-1560C
    private static readonly Dictionary<string, string> DeutschFilterArrIssues = new()
    {
        ["13-23"] = "TE's arrangement page labels 13-23 as 22 contacts, size 22M, but its own drawing is numbered to 32 and MIL-STD-1560C gives 32 x size 23.",
        ["19-35"] = "TE's arrangement page labels 19-35 as 11 x size 16 (the 19-11 label repeated); its drawing and MIL-STD-1560C give 66 x size 22D.",
        ["23-53"] = "TE's arrangement page labels 23-53 as 55 x size 22M; MIL-STD-1560C gives 53 x size 20.",
        ["25-35"] = "TE's arrangement page labels 25-35 as 4, 4, 49 x size 12, 16, 22D; its drawing and MIL-STD-1560C give 128 x size 22D.",
    };

    private static DecodeResult? DecodeDeutschFilter(string pn)
    {
        var f = new List<DecodedField>();
        string series, shell, ins, ct, key, mod; string? style = null, pcb = null, fin = null;
        var e = DeutschEvoRx.Match(pn);
        var m = DeutschFilterRx.Match(pn);
        if (e.Success) { series = "EVO"; shell = e.Groups[1].Value; ins = e.Groups[2].Value; ct = e.Groups[3].Value; key = e.Groups[4].Value; mod = e.Groups[5].Value; }
        else if (m.Success)
        {
            series = m.Groups[1].Value; pcb = m.Groups[2].Value; style = m.Groups[3].Value; fin = m.Groups[4].Value;
            shell = m.Groups[5].Value; ins = m.Groups[6].Value; ct = m.Groups[7].Value; key = m.Groups[8].Value; mod = m.Groups[9].Value;
        }
        else return null;

        var (spec, mates) = series switch
        {
            "H91" => ("MIL-DTL-38999 Series I", "MIL-DTL-38999 Series I, DEUTSCH DJT, DEUTSCH 999-1 and HDJ"),
            "HDJ" => ("MIL-DTL-38999 Series I.5 (JN1003)", "MIL-DTL-38999 Series 1.5, DEUTSCH HDJ and AS, JN1003"),
            "H92" => ("MIL-DTL-38999 Series II", "MIL-DTL-38999 Series II"),
            "H93" => ("MIL-DTL-38999 Series III", "MIL-DTL-38999 Series III, DEUTSCH DTS, DEUTSCH ACT composite"),
            "EVO" => ("MIL-DTL-38999 Series III (EvoMax)", "MIL-DTL-38999 Series III"),
            "H94" => ("MIL-DTL-38999 Series IV", "MIL-DTL-38999 Series IV, DEUTSCH DIV"),
            "AS"  => ("MIL-DTL-38999 Series 1.5 derived (Autosport)", "MIL-DTL-38999 Series 1.5, DEUTSCH HDJ and AS, JN1003"),
            "RR"  => ("MIL-DTL-26482 Series 2", "MIL-DTL-26482 Series 2, DEUTSCH RR/602"),
            "FDBA"=> ("EN3646 / NAS1599", "DEUTSCH RR/602, ASNE"),
            "983" => ("MIL-DTL-83723 Series III (ESC10 / ESC15)", "MIL-DTL-83723 Series III, ESC10 and ESC15"),
            _     => ("MIL-DTL-83723 Series III (ESC11 / ESC16)", "MIL-DTL-83723 Series III, ESC11 and ESC16"),
        };
        f.Add(new(series, "Series", $"DEUTSCH {(series == "EVO" ? "EvoMax" : series)} filter connector — {spec}", $"Mates with: {mates}"));
        if (pcb != null)
            f.Add(new(pcb, "PCB Mounting Feature", pcb switch
            {
                "0" => "No rear flange (PCB tail)", "1" => "No rear flange (solder buckets)", "2" => "In-line adaptor (PCB mounting not applicable)",
                "3" => "Additional rear flange with wash-out slots, M3 helicoils and PCB tails",
                "4" => "Additional rear flange with wash-out slots, 4-40UNC helicoils and PCB tails", _ => "Special rear flange"
            }));
        if (style != null)
            f.Add(new(style, "Connector Style", style switch
            {
                "0" => "Square flange receptacle with mounting slots", "1" => "Square flange receptacle with M3 clinch nuts",
                "2" => "Square flange receptacle with 4-40UNC clinch nuts", "5" => "In-line adaptor", "6" => "Plug",
                "7" => "Jam nut receptacle", _ => "Custom"
            }));
        if (fin != null)
            f.Add(new(fin, "Material / Finish", fin switch
            {
                "F" => "Aluminum, electroless nickel", "T" => "Aluminum, nickel PTFE", "W" => "Aluminum, olive drab cadmium",
                "Z" => "Aluminum, black zinc nickel", "K" => "Stainless steel, passivated", "L" => "Stainless steel, electrodeposited nickel",
                "J" => "Composite, olive drab cadmium", "M" => "Composite, electroless nickel",
                "Y" => "Hermetic stainless steel, passivated", _ => "Hermetic stainless steel, electrodeposited nickel"
            }));
        f.Add(new($"{shell}-{ins}", "Shell Size & Insert", $"Shell size {int.Parse(shell)}, arrangement {shell}-{ins}"));
        f.Add(new(ct, "Contacts", ct switch
        {
            "P" => "Pin", "S" => "Socket",
            "PS" => "Pins at receptacle end, sockets at plug end (adaptor only)", _ => "Sockets at receptacle end, pins at plug end (adaptor only)"
        }));
        f.Add(new(key, "Keying", key == "N" ? "Normal" : $"Alternate key {key}"));
        f.Add(new(mod == "" ? "(none)" : mod, "Mod Number", "Assigned by TE: defines the filter values, transient protection and other specific requirements", "See the TE configuration sheet for the part"));

        var warn = new List<string>();
        // Keying letters allowed by the TE scheme for each family
        bool keyOk = series switch
        {
            "RR" => key is "N" or "B" or "C" or "E" or "G",
            "FDBA" => key is "N" or "W" or "X" or "Y" or "Z",
            "983" or "984" => key is "N" or "6" or "7" or "8" or "9",
            "EVO" => key is "N" or "A" or "B" or "C" or "D" or "E",
            _ => key is "N" or "A" or "B" or "C" or "D" or "E",
        };
        if (!keyOk) warn.Add($"Key {key} is not listed for the {series} series in TE's part number scheme.");
        if (key == "E" && series is "H91" or "H92" or "H93" or "H94" or "HDJ" or "AS")
            warn.Add("TE's part number scheme (p.80) lists keys A-D for this family; MIL-DTL-38999 Series III and EvoMax also have key E - confirm with TE.");
        if ((ct is "PS" or "SP") != (style == "5")) warn.Add("PS / SP contact codes are for in-line adaptors (style 5) only.");
        int sh = int.Parse(shell);
        bool s38999 = series is "H91" or "H92" or "H93" or "H94" or "EVO";
        if (s38999 && sh % 2 == 0)
            warn.Add($"Shell {sh} is even. TE's arrangement pages say H91, H92, H93, H94 and EvoMax use odd shell sizes (HDJ / AS use even). Note: TE's own example on p.80 (H9307W16-35PN) also uses shell 16.");
        if (series == "H92" && sh % 2 == 1)
            warn.Add("MIL-DTL-38999 Series II uses even shell sizes (8-24), but TE's arrangement page lists H92 with the odd (Series I / III) sizes - check the mating Series II connector.");
        var arrKey = $"{sh}-{int.Parse(ins)}";
        if (DeutschFilterArrIssues.TryGetValue($"{sh:00}-{int.Parse(ins):00}", out var issue)) warn.Add(issue);

        // Suggest a MIL mating connector where the catalog says the series intermates with a MIL sheet
        var mateCt = ct switch { "P" => "S", "S" => "P", _ => null };
        if (mateCt != null && (series is "H93" or "EVO") && sh % 2 == 1 && sh is >= 9 and <= 25)
        {
            var letter = "ABCDEFGHJ"[(sh - 9) / 2];
            bool isPlug = style == "6";
            string? found = null;
            foreach (var cls in new[] { fin ?? "W", "W", "F", "Z", "T" }.Distinct())
                foreach (var sheet in isPlug ? new[] { "20", "24" } : new[] { "26" })
                {
                    var cand = $"D38999/{sheet}{cls}{letter}{int.Parse(ins):00}{mateCt}{key}";
                    if (found == null && ConnectorLookup?.Invoke(cand) != null) found = cand;
                }
            if (found != null)
                f.Add(new(found, "MIL Mating Connector", $"Example MIL-DTL-38999 Series III {(isPlug ? "receptacle" : "plug")} with the same arrangement and keying",
                          "Any class / sheet with the same insert, opposite contacts and same key will mate"));
            else warn.Add($"No MIL-DTL-38999 Series III connector with arrangement {letter}{int.Parse(ins):00} is in the database - this may be a TE-specific filter layout (e.g. size 24 contacts), not a MIL-STD-1560 arrangement.");
        }
        warn.Add("TE part number, not a MIL part number - the filter (capacitance / topology / TVS) is defined by the mod number on TE's configuration sheet.");
        return new DecodeResult(pn, "DEUTSCH Filter", $"TE DEUTSCH filter connector — {spec} intermateable (commercial part)", f,
                                string.Join(" ", warn) + $" Source: {DeutschFilterSource}.");
    }

    // ── Spectrum Control filtered circular connectors (FC) ──────────────────────────────────────────────
    // Source: Spectrum Control "Filtered Circular Connector Part Configurator" (1 page): FC-0AA35PPN1102.
    // The configurator refers to an Insert Configuration Table and a Capacitance Table that are not in it.
    public static readonly System.Text.RegularExpressions.Regex SpectrumFcRx =
        new(@"^FC-?([01])([A-HJ])([A-HJ])(\d{1,3})(PP|PS|SP|SS)([NA-E])([14])(\d{3})(?:-(\w+))?$");
    private const string SpectrumSource = "Spectrum Control Filtered Circular Connector Part Configurator, capacitance table, termination view and insert configurations";
    // Spectrum insert configurations (all 18 match MIL-STD-1560C counts; Spectrum writes 22D as #22)
    private static readonly Dictionary<string, (int n, string size)> SpectrumInserts = new()
    {
        ["A35"] = (6, "22D"), ["A98"] = (3, "20"), ["B35"] = (13, "22D"), ["B98"] = (6, "20"), ["C35"] = (22, "22D"), ["C98"] = (10, "20"),
        ["D35"] = (37, "22D"), ["D18"] = (18, "20"), ["E35"] = (55, "22D"), ["E26"] = (26, "20"), ["F32"] = (32, "20"), ["F35"] = (66, "22D"),
        ["G35"] = (79, "22D"), ["G41"] = (41, "20"), ["H35"] = (100, "22D"), ["H55"] = (55, "20"), ["J35"] = (128, "22D"), ["J61"] = (61, "20"),
    };
    // Spectrum capacitance table: code -> (pF printed, circuits offered). 120 and 122 do not follow the EIA rule.
    private static readonly Dictionary<string, (int pf, string circuits)> SpectrumCaps = new()
    {
        ["251"] = (250, "C"), ["501"] = (500, "C, Pi"), ["120"] = (1000, "Pi"), ["122"] = (1250, "C"), ["252"] = (2500, "C, Pi"),
        ["502"] = (5000, "C, Pi"), ["103"] = (10000, "C, Pi"), ["203"] = (20000, "Pi"), ["253"] = (25000, "C"), ["503"] = (50000, "Pi"),
    };
    // Termination view: PC tail diameter, solder cup ID (ref), recommended solder cup wire; PC tail length .150 +/- .030
    private static readonly Dictionary<string, string> SpectrumTerm = new()
    {
        ["22D"] = "PC tail dia .020 ±.002, solder cup .056 ref, 22-26 AWG", ["20"] = "PC tail dia .030 ±.002, solder cup .076 ref, 18-22 AWG",
        ["16"] = "PC tail dia .040 ±.002, solder cup .100 ref, 14-18 AWG", ["12"] = "PC tail dia .062 ±.002, solder cup .145 ref, 10-14 AWG",
    };

    private static DecodeResult DecodeSpectrumFc(string pn)
    {
        var m = SpectrumFcRx.Match(pn);
        var f = new List<DecodedField>();
        string style = m.Groups[1].Value, mat = m.Groups[2].Value, sl = m.Groups[3].Value, ins = m.Groups[4].Value,
               term = m.Groups[5].Value, key = m.Groups[6].Value, filt = m.Groups[7].Value, cap = m.Groups[8].Value, sfx = m.Groups[9].Value;
        f.Add(new("FC", "Series", "Spectrum Control filtered circular connector - intermateable with MIL-DTL-38999 Series III"));
        f.Add(new(style, "Shell Style", style == "0" ? "Wall mount receptacle" : "Jam nut mount receptacle"));
        var (matDesc, milCls) = mat switch
        {
            "A" => ("Aluminum, electroless nickel", "F"), "B" => ("Aluminum, olive drab cadmium", "W"),
            "C" => ("Stainless steel, electroless nickel", (string?)null), "D" => ("Stainless steel, electrodeposited nickel", null),
            "E" => ("Stainless steel, passivated", "K"), "F" => ("Composite, electroless nickel", "M"),
            "G" => ("Composite, olive drab cadmium", "J"), "H" => ("Aluminum, electroless nickel-PTFE", "T"), _ => ("Aluminum, black zinc-nickel", "Z"),
        };
        f.Add(new(mat, "Material / Finish", matDesc, milCls != null ? $"Closest D38999 class by description: {milCls}" : "No single D38999 class matches by description"));
        int shell = 9 + 2 * "ABCDEFGHJ".IndexOf(sl[0]);
        f.Add(new(sl, "Shell Size", $"Shell {shell} (D38999 shell letter {sl})"));
        var insKey = $"{sl}{int.Parse(ins)}";
        var hasIns = SpectrumInserts.TryGetValue(insKey, out var si);
        f.Add(new(ins, "Insert", $"Arrangement {shell}-{int.Parse(ins):00} (MIL-STD-1560 designation {insKey})" + (hasIns ? $": {si.n} x size {si.size}" : ""),
                  hasIns && SpectrumTerm.TryGetValue(si.size, out var tv) ? $"{tv}; PC tail length .150 ±.030" : null));
        f.Add(new(term, "Contacts / Termination", term switch
        {
            "PP" => "Pin, PCB tail", "PS" => "Pin, solder cup", "SP" => "Socket, PCB tail", _ => "Socket, solder cup"
        }));
        f.Add(new(key, "Polarization", key == "N" ? "Normal" : $"Alternate {key}"));
        f.Add(new(filt, "Filter Circuit", filt == "1" ? "Feedthrough capacitor (C)" : "Pi filter"));
        double eia = int.Parse(cap[..2]) * Math.Pow(10, cap[2] - '0');
        var listed = SpectrumCaps.TryGetValue(cap, out var sc);
        double pf = listed ? sc.pf : eia;
        string capTxt = pf >= 1e6 ? $"{pf / 1e6:0.###} µF" : pf >= 1000 ? $"{pf / 1000:0.###} nF" : $"{pf:0} pF";
        f.Add(new(cap, "Capacitance", $"{pf:N0} pF ({capTxt})" + (listed ? $" - Spectrum table, offered as {sc.circuits}" : " - not in Spectrum's table (custom value, read by the EIA rule)"),
                  listed && Math.Abs(eia - pf) > 0.5 ? $"Spectrum's table prints {cap} = {sc.pf:N0} pF, but by the EIA rule its own configurator uses (1000 pF = 102), {cap} = {eia:N0} pF" : "EIA code: first two digits x 10^third digit, in pF"));
        if (sfx != "") f.Add(new(sfx, "Suffix", "Shown as \"- 0\" on the configurator but not defined there - ask Spectrum Control"));

        var warn = new List<string>();
        if (!hasIns) warn.Add($"{insKey} is not one of the 18 arrangements on Spectrum's insert configuration page (custom insert?).");
        if (listed && !sc.circuits.Contains(filt == "1" ? "C" : "Pi")) warn.Add($"Spectrum's capacitance table lists {cap} for {sc.circuits} only, not {(filt == "1" ? "feedthrough C (1)" : "pi (4)")}.");
        if (cap is "120" or "122") warn.Add($"Capacitance code {cap}: Spectrum's table and the EIA rule disagree ({(cap == "120" ? "1000 pF vs 12 pF; the configurator itself writes 1000 pF as 102" : "1250 pF vs 1200 pF")}) - confirm with Spectrum.");
        var mateCt = term[0] == 'P' ? "S" : "P";
        string? mate = null;
        foreach (var cls in new[] { "W", "F", "Z", "T", "M", "J", "K" })
        {
            var cand = $"D38999/26{cls}{sl}{int.Parse(ins)}{mateCt}{key}";
            if (ConnectorLookup?.Invoke(cand) != null) { mate = cand; break; }
            cand = $"D38999/26{cls}{sl}{int.Parse(ins):00}{mateCt}{key}";
            if (ConnectorLookup?.Invoke(cand) != null) { mate = cand; break; }
        }
        if (mate != null)
            f.Add(new(mate, "MIL Mating Plug", "Example D38999/26 plug with the same arrangement and key and the opposite contacts", "Any class of D38999/26 with that insert, key and contact gender mates"));
        else warn.Add($"No D38999 Series III plug with arrangement {sl}{int.Parse(ins)} is in the database - check the arrangement against Spectrum's insert configuration table.");
        warn.Add("Spectrum's finish letters are their own: A = aluminum electroless nickel (D38999 class F), F = composite electroless nickel (D38999 class M). Do not read them as D38999 class letters.");
        warn.Add("Commercial part - PCB or solder cup terminated, so it is not a drop-in for a crimp D38999 receptacle. The configurator's insert and capacitance tables are separate documents.");
        return new DecodeResult(pn, "Spectrum Control", "Spectrum Control filtered circular (MIL-DTL-38999 Series III intermateable) - commercial part", f,
                                string.Join(" ", warn) + $" Source: {SpectrumSource}.");
    }

    // ── MIL-DTL-26500 (MS24264 / MS24265 / MS24266) ─────────────────────────────────────────────────
    // MIL-DTL-26500F 1.2 and 1.3 (PIN), MIL-STD-1554A w/Chg 2 (arrangements, polarization), Conesys AE101A (part number development).
    private static DecodeResult DecodeMS26500(string pn)
    {
        var f = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^MS2426([456])([RHEFGK])(\d{1,2})([BT])(\d{1,2})([PSCE])([N1-9Y])$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-26500", "MIL-DTL-26500 Miniature Circular", f,
                "Does not follow MS2426<sheet><class><shell><coupling><insert><contact><polarization>, e.g. MS24264R18B31P6 (MIL-DTL-26500F 1.3). N is written for normal.");
        string sheet = m.Groups[1].Value, cls = m.Groups[2].Value, coup = m.Groups[4].Value, ct = m.Groups[6].Value, key = m.Groups[7].Value;
        int shell = int.Parse(m.Groups[3].Value), ins = int.Parse(m.Groups[5].Value);
        f.Add(new($"MS2426{sheet}", "MS Sheet", sheet switch { "4" => "Receptacle, flange mount", "5" => "Receptacle, single hole (jam nut) mount", _ => "Plug, straight" }));
        f.Add(new(cls, "Class", cls switch
        {
            "R" => "Environment resisting (aluminum, anodic coating)", "H" => "Hermetic", "E" => "Stainless steel", "F" => "Fluid resisting",
            "G" => "Grounding", _ => "Firewall"
        }));
        f.Add(new(shell.ToString(), "Shell Size", $"Shell size {shell}"));
        f.Add(new(coup, "Coupling", coup == "B" ? "Bayonet" : "Threaded"));
        f.Add(new(ins.ToString(), "Insert Arrangement", $"Arrangement {shell}-{ins}", "MIL-STD-1554"));
        f.Add(new(ct, "Contacts", ct switch { "P" => "Pin", "S" => "Socket", "C" => "Pin, solder cup (hermetic)", _ => "Pin, solder eyelet (hermetic)" }));
        f.Add(new(key, "Polarization", key == "N" ? "Normal (N is written)" : "123456789".Contains(key) && key[0] <= '5' ? $"Insert position {key} (rotated, inactive for new design)" : $"Alternate shell key position {key}"));
        var warn = new List<string>();
        if (ct is "C" or "E" && cls != "H") warn.Add("Contact styles C and E are for hermetic (class H) only (MIL-DTL-26500F 1.2f).");
        if (shell % 2 == 1 || shell < 8 || shell > 24) warn.Add("MIL-DTL-26500 shell sizes are 8-24, even only.");
        if (shell == 8 && key == "Y") warn.Add("Position Y is not available in shell size 8 (MIL-STD-1554A figure 1).");
        if (shell == 8 && key is "1" or "2" or "3" or "4" or "5") warn.Add("Positions 1-5 are not available in shell size 8.");
        if (shell == 8 && coup == "B") warn.Add("MIL-STD-1554A shows the shell size 8 polarization for MIL-DTL-26500 threaded coupling only (Conesys nevertheless shows MS24264R8B3SN).");
        var cn = ConnectorLookup?.Invoke(pn);
        if (cn != null) f.Add(new($"{cn.ContactCount}", "Contacts (count / size)", $"{cn.ContactCount} contacts, size {cn.ContactSize}"));
        else warn.Add("Not in the database (only class R with the 21 MIL-STD-1554 arrangements Conesys lists is built).");
        return new DecodeResult(pn, "MIL-DTL-26500", "MIL-DTL-26500 Miniature Circular (bayonet / threaded)", f, warn.Count > 0 ? string.Join(" ", warn) : null);
    }

    private static DecodeResult DecodeAmphenolJt(string pn)
    {
        var f = new List<DecodedField>();
        var (mil, why, note) = CrossReference.FromAmphenolJt(pn);
        bool s1 = pn.StartsWith("LJT");
        f.Add(new(s1 ? "LJT" : "JT", "Series", s1 ? "Amphenol LJT - MIL-DTL-38999 Series I type" : "Amphenol JT - MIL-DTL-38999 Series II type"));
        string? warn;
        if (mil != null)
        {
            var cn = ConnectorLookup?.Invoke(mil);
            f.Add(new(mil, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database", CrossReference.AmphenolJtSource));
            warn = ((note ?? "") + (cn == null ? $"{mil} is not in the database - check the arrangement and class." : "")).Trim();
            if (warn == "") warn = null;
        }
        else warn = $"No MIL equivalent: {why}.";
        return new DecodeResult(pn, "Amphenol", $"Amphenol {(s1 ? "LJT" : "JT")} - commercial part", f, warn);
    }

    private static DecodeResult DecodeAe26500(string pn)
    {
        var f = new List<DecodedField>();
        var (mil, why) = CrossReference.FromAe26500(pn);
        f.Add(new(pn[..5], "Series / Shell Style", "Conesys Aero-Electric - MIL-DTL-26500"));
        string? warn = null;
        if (mil != null)
        {
            var cn = ConnectorLookup?.Invoke(mil);
            f.Add(new(mil, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database", CrossReference.ConesysSource));
            if (cn == null) warn = $"{mil} is not in the database.";
        }
        else warn = $"No MIL equivalent: {why}.";
        return new DecodeResult(pn, "Conesys", "Conesys Aero-Electric MIL-DTL-26500 - commercial part", f, warn);
    }

    public static Func<int, dynamic?>? BackshellLookup { get; set; }
    public static Func<int, string?>? BackshellFormatLookup { get; set; }
    public static Func<int, List<dynamic>>? BackshellMakerLookup { get; set; }
    public static Func<int, List<dynamic>>? BackshellQplLookup { get; set; }
    private const string M85049Title = "AS85049 (M85049) Backshell / Accessory";

    private static DecodeResult DecodeM85049(string pn)
    {
        var norm = System.Text.RegularExpressions.Regex.Replace(pn, @"^AS85049/", "M85049/").Replace(" ", "");
        var digits = System.Text.RegularExpressions.Regex.Match(norm, @"^M85049/(\d{1,3})").Groups[1].Value;
        dynamic? sheet = null; int sheetNo = 0;
        // Try the longest slash-number prefix first: M85049/1811N03 is /18, M85049/124S09W is /124.
        for (int len = digits.Length; len >= 1; len--)
        {
            int n = int.Parse(digits[..len]);
            var json = BackshellFormatLookup?.Invoke(n);
            if (json != null)
            {
                var r = DecodeM85049Full(pn, norm, n, json);
                if (r != null) return r;
            }
            if (sheet == null) { var sh = BackshellLookup?.Invoke(n); if (sh != null) { sheet = sh; sheetNo = n; } }
        }
        var f = new List<DecodedField>();
        if (sheet == null)
            return new DecodeResult(pn, "AS85049", M85049Title, f, $"Slash sheet /{digits} is not in the AS85049 index on file.");
        AddSheetFields(f, sheet, sheetNo);
        var rest = norm[($"M85049/{sheetNo}").Length..];
        var fmt = BackshellFormatLookup?.Invoke(sheetNo);
        string warn;
        if (fmt != null)
        {
            using var d = System.Text.Json.JsonDocument.Parse(fmt);
            warn = $"Does not match the AS85049/{sheetNo} part number format. Example: {d.RootElement.GetProperty("example").GetString()}";
        }
        else warn = "Sheet-level decode only; the dash numbers for this sheet are not decoded yet - confirm on the slash sheet.";
        if (rest != "") f.Add(new(rest.TrimStart('-'), "Size / Finish / Options", "Coded per the slash sheet"));
        return new DecodeResult(pn, "AS85049", M85049Title, f, warn);
    }

    private static void AddSheetFields(List<DecodedField> f, dynamic s, int n)
    {
        f.Add(new($"M85049/{n}", "Slash Sheet", (string)s.description, $"{s.as_number}" + (string.IsNullOrEmpty((string?)s.superseded) ? "" : $"; replaces {s.superseded}")));
        f.Add(new((string)s.interface_code is { Length: > 0 } c ? c : "-", "Fits", (string)s.fits));
        if (!string.IsNullOrEmpty((string?)s.glenair)) f.Add(new((string)s.glenair, "Glenair Equivalent", "Glenair series for this sheet", $"Glenair catalog {s.glenair_page}"));
        var qpl = BackshellQplLookup?.Invoke(n) ?? new();
        if (qpl.Count > 0)
            f.Add(new(string.Join(", ", qpl.Select(q => (string)q.supplier).Distinct()), "Qualified Sources", $"{qpl.Select(q => (string)q.supplier).Distinct().Count()} qualified manufacturer(s) for AS85049/{n}",
                      string.Join("; ", qpl.GroupBy(q => (string)q.supplier).Select(g => g.Key + ": " + string.Join(", ", g.Select(q => (string)q.mfr_designation).Where(x => x != "").Distinct()))) +
                      ". Source: QPL-85049-35 (27 Jan 2023)" + (qpl.Any(q => ((string)q.supplier).StartsWith("SPI")) ? " and the NAVAIR SPI-Connects letter of 20 Sep 2023" : "")));
        else f.Add(new("-", "Qualified Sources", $"No manufacturer listed for AS85049/{n} on QPL-85049-35 (27 Jan 2023)"));
        foreach (var a in BackshellMakerLookup?.Invoke(n) ?? new())
            f.Add(new((string)a.maker_series, "Amphenol PCD Equivalent", $"{a.family}, {a.material}, {a.angle}".Replace(", ,", ","), $"Finishes offered: {a.finishes}; Amphenol catalog {a.catalog_page}" + (string.IsNullOrEmpty((string?)a.note) ? "" : $". Note: {a.note}")));
    }

    private static DecodeResult? DecodeM85049Full(string pn, string norm, int n, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var spec = doc.RootElement;
        var m = System.Text.RegularExpressions.Regex.Match(norm, spec.GetProperty("pattern").GetString()!);
        if (!m.Success) return null;
        var f = new List<DecodedField>();
        var sheet = BackshellLookup?.Invoke(n);
        if (sheet != null) AddSheetFields(f, sheet, n);
        var warnings = new List<string>();
        string size = m.Groups["size"].Value;
        System.Text.Json.JsonElement sz = default;
        bool hasSize = spec.TryGetProperty("sizes", out var sizes) && sizes.TryGetProperty(size, out sz);
        foreach (var fld in spec.GetProperty("fields").EnumerateArray())
        {
            string g = fld[0].GetString()!, label = fld[1].GetString()!;
            string val = m.Groups[g].Value;
            if (g == "size")
            {
                if (!hasSize) { f.Add(new(val, label, "Not a valid size on this sheet")); continue; }
                string desc = sz.TryGetProperty("ref", out var rf) ? rf.GetString()! : val;
                var extra = new List<string>();
                if (sz.TryGetProperty("thread", out var th)) extra.Add($"thread {th.GetString()}");
                if (sz.TryGetProperty("cable", out var cb)) extra.Add($"cable entry {cb.GetString()}");
                if (sz.TryGetProperty("crimp_ring", out var cr)) extra.Add($"crimp ring {cr.GetString()}");
                f.Add(new(val, label, desc, string.Join("; ", extra)));
                continue;
            }
            string meaning = fld[2].ValueKind == System.Text.Json.JsonValueKind.Object && fld[2].TryGetProperty(val, out var mv) ? mv.GetString()! : "Not a listed code";
            if (g == "clamp" && spec.TryGetProperty("clamp_range", out var cr2) && cr2.TryGetProperty(size, out var rng))
            {
                int lo = int.Parse(rng[0].GetString()!), hi = int.Parse(rng[1].GetString()!), c = int.Parse(val);
                if (c < lo || c > hi) warnings.Insert(0, $"{label.Split(' ')[0]} size {val} is outside the {rng[0].GetString()}-{rng[1].GetString()} range for shell {size}.");
            }
            f.Add(new(val == "" ? "(none)" : val, label, meaning));
        }
        if (spec.TryGetProperty("rules", out var rules))
            foreach (var rule in rules.EnumerateArray())
            {
                bool all = true;
                foreach (var cond in rule.GetProperty("when").EnumerateObject())
                {
                    string v = m.Groups[cond.Name].Value; bool any = false;
                    foreach (var opt in cond.Value.EnumerateArray()) if (opt.GetString() == v) { any = true; break; }
                    if (!any) { all = false; break; }
                }
                if (all) warnings.Insert(0, (rule.TryGetProperty("prefix", out var pf) ? pf.GetString() : "NOT OFFERED") + ": " + rule.GetProperty("msg").GetString());
            }
        if (spec.TryGetProperty("new_design", out var nd)) warnings.Add($"Inactive for new design per the Glenair page - use {nd.GetString()}.");
        if (spec.TryGetProperty("note", out var note)) warnings.Add(note.GetString()!);
        warnings.Add($"Decoded from the Glenair catalog AS85049/{n} page ({spec.GetProperty("page").GetString()}); confirm on the AS85049 slash sheet.");
        return new DecodeResult(pn, "AS85049", M85049Title, f, string.Join(" ", warnings));
    }

    public static Func<string, dynamic?>? ToolLookup { get; set; }
    public static Func<string, List<dynamic>>? InsertionToolLookup { get; set; }
    private static DecodeResult DecodeM81969(string pn)
    {
        var norm = System.Text.RegularExpressions.Regex.Replace(pn, @"^AS81969/", "M81969/");
        var f = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(norm, @"^M81969/(\d+)-(\d+M?)$");
        if (!m.Success) return Unknown(pn, "M81969");
        string mil = $"M81969/{m.Groups[1].Value}-{m.Groups[2].Value}";
        var t = InsertionToolLookup?.Invoke(mil) ?? new();
        f.Add(new($"M81969/{m.Groups[1].Value}", "Specification Sheet", t.Count > 0 ? (string)t[0].sheet_title : "AS81969 contact installing / removal tool sheet"));
        if (t.Count == 0) return new DecodeResult(pn, "M81969", "M81969 Insertion / Removal Tool", f, $"{mil} is not on QPL-81969-16.");
        f.Add(new(mil, "Tool Type", (string)t[0].tool_type));
        foreach (var x in t) f.Add(new((string)x.maker_pn, "Qualified Source", (string)x.supplier, $"Test reference {x.test_ref}"));
        return new DecodeResult(pn, "M81969", "M81969 Insertion / Removal Tool", f, "From QPL-81969-16 (2 June 2026).");
    }
    private static DecodeResult DecodeM22520(string pn)
    {
        var norm = System.Text.RegularExpressions.Regex.Replace(pn, @"^AS22520/", "M22520/");
        var m = System.Text.RegularExpressions.Regex.Match(norm, @"^M22520/(\d+)-(\d+)$");
        if (!m.Success) return Unknown(pn, "M22520");
        string mil = $"M22520/{int.Parse(m.Groups[1].Value)}-{m.Groups[2].Value.PadLeft(2, '0')}";
        var t = ToolLookup?.Invoke(mil);
        var f = new List<DecodedField> { new($"M22520/{m.Groups[1].Value}", "Specification Sheet", "AS22520 (formerly MIL-DTL-22520) crimping tool sheet") };
        if (t == null) return new DecodeResult(pn, "M22520", "M22520 Crimp Tooling", f, $"{mil} is not in the DMC cross reference on file.");
        f.Add(new(mil, "Item", (string)t.description, string.IsNullOrEmpty((string?)t.nsn) ? null : $"NSN {t.nsn}"));
        f.Add(new((string)t.dmc_pn, "Daniels (DMC) Part Number", (string)t.kind));
        if (!string.IsNullOrEmpty((string?)t.gage_go)) f.Add(new($"{t.gage_go} / {t.gage_nogo}", "Gage GO / NO-GO", "Inches"));
        return new DecodeResult(pn, "M22520", "M22520 Crimp Tooling", f, (string?)t.note ?? "From the DMC AS22520 to DMC Cross Reference.");
    }

    private static readonly Dictionary<string, int> MsBackshellToAs85049 = new()
    {
        ["MS3189A"] = 6, ["MS3189B"] = 7, ["MS3189C"] = 23, ["MS3188A"] = 8, ["MS3188B"] = 9, ["MS3188C"] = 24,
        ["MS3437A"] = 10, ["MS3437B"] = 11, ["MS3437C"] = 25
    };

    /// <summary>MS3188 / MS3189 / MS3437 backshells, superseded by AS85049 sheets with the same dash numbers (Glenair catalog).</summary>
    private static DecodeResult DecodeMS318x(string pn)
    {
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^(MS3188|MS3189|MS3437)([ABC])-?(\d{1,3})([ACN]?)$");
        if (!m.Success) return Unknown(pn, m.Groups[1].Value);
        string basic = m.Groups[1].Value + m.Groups[2].Value, dash = m.Groups[3].Value, fin = m.Groups[4].Value;
        int n = MsBackshellToAs85049[basic];
        var json = BackshellFormatLookup?.Invoke(n);
        var eq = json == null ? null : DecodeM85049Full($"M85049/{n}-{dash}N", $"M85049/{n}-{dash}N", n, json);
        var f = new List<DecodedField> { new(basic, "Basic Part Number", "Superseded MS backshell", $"Now AS85049/{n} (same dash number)") };
        if (eq != null)
            foreach (var x in eq.Fields)
                if (x.FieldName != "Material / finish") f.Add(x);
        f.Add(new(fin == "" ? "(none)" : fin, "Metal and Finish (MS)", fin switch { "A" => "Aluminum, cadmium olive drab over nickel", "C" => "Aluminum, cadmium olive drab", "N" => "Aluminum, electroless nickel", _ => "Not given" }));
        f.Add(new($"M85049/{n}-{dash} + finish", "Current Equivalent", $"AS85049/{n}", "The AS85049 finish codes differ from the MS codes - pick the finish on the AS85049 sheet."));
        string warn = eq == null ? $"Dash {dash} is not in the AS85049/{n} table." : $"Superseded by AS85049/{n} per the Glenair catalog.";
        return new DecodeResult(pn, basic, $"{basic} Backshell (superseded)", f, warn);
    }

    private static DecodeResult DecodeMS3057(string pn)
    {
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^MS3057-(\d{1,2})([ABCD])([ACNDS]?)$");
        if (!m.Success) return Unknown(pn, "MS3057");
        string dash = m.Groups[1].Value, type = m.Groups[2].Value, fin = m.Groups[3].Value;
        var (sheet, desc) = type switch { "A" => (41, "Straight non-self-locking strain relief for the general duty \"A\" end bell"), "B" => (1, "Strain relief"), "C" => (2, "Strain relief with clamping bars"), _ => (42, "Straight non-self-locking strain relief for the general duty \"A\" end bell, with metal and finish letter") };
        var f = new List<DecodedField>
        {
            new("MS3057", "Basic Part Number", "Cable clamp / strain relief for MIL-DTL-5015 \"V\" thread connectors - superseded", $"Now AS85049/{sheet}"),
            new(dash, "Dash No.", "Size (accessory thread)"),
            new(type, "Type", desc)
        };
        if (type == "D")
            f.Add(new(fin == "" ? "(none)" : fin, "Metal and Finish", fin switch { "A" => "Aluminum, cadmium olive drab over electroless nickel", "C" => "Aluminum, cadmium olive drab", "N" => "Aluminum, electroless nickel", "D" => "300 series steel, cadmium black", "S" => "300 series steel, passivated", _ => "Not given" }));
        string eq = type == "D" ? $"M85049/{sheet}-{dash}D + finish (finish codes differ - see the AS85049/42 entry)" : $"M85049/{sheet}-{dash}{type}";
        f.Add(new(eq, "Current Equivalent", $"AS85049/{sheet}"));
        return new DecodeResult(pn, "MS3057", "MS3057 Strain Relief (superseded)", f, $"Superseded by AS85049/{sheet} per the Glenair catalog.");
    }

    private static DecodeResult Unknown(string pn, string spec) =>
        new(pn, spec, spec, new List<DecodedField>(),
            "Part number structure could not be fully decoded.");

    // ── Lookup tables ─────────────────────────────────────────────────────────

    private static string D38999ShellStyle(string code) => code switch
    {
        // series III: Amphenol Aerospace and Amphenol Socapex military pages; series IV: sheets built in this database
        "20" => "Wall mount (square flange) receptacle", "21" => "Hermetic box mount receptacle",
        "23" => "Hermetic jam nut receptacle", "24" => "Jam nut receptacle", "25" => "Hermetic solder mount receptacle",
        "26" => "Straight plug", "27" => "Hermetic weld mount receptacle",
        "29" => "Lanyard release plug, pin contacts", "30" => "Lanyard release plug, socket contacts",
        "31" => "Lanyard release plug for MIL-STD-1760",
        "40" => "Wall mount receptacle (series IV)", "42" => "Box mount receptacle (series IV)",
        "44" => "Jam nut receptacle (series IV)", "46" => "Straight plug, EMI grounding (series IV)", "49" => "In-line cable receptacle (series IV), mates with /46 and /47",
        "47" => "Straight plug (series IV)",
        _ => $"Slash sheet /{code} - not in the decoder; check the slash sheet"
    };

    private static string D38999Class(string cls) => cls switch
    {
        // MIL-DTL-38999N w/Amd 2, table II (V, AA, AB added in revision N)
        "C" => "C - aluminum, anodic (nonconductive), -65 to +200 C",
        "F" => "F - aluminum, electroless nickel, -65 to +200 C",
        "G" => "G - aluminum, electroless nickel, space grade, -65 to +200 C",
        "H" => "H - hermetic, corrosion resistant steel, passivated, space grade, -65 to +200 C",
        "J" => "J - composite, olive drab cadmium, -65 to +175 C",
        "K" => "K - corrosion resistant steel, passivated, firewall, -65 to +200 C",
        "L" => "L - corrosion resistant steel, electrodeposited nickel, -65 to +200 C",
        "M" => "M - composite, electroless or electrodeposited nickel, -65 to +200 C",
        "N" => "N - hermetic, corrosion resistant steel, electrodeposited nickel, -65 to +200 C",
        "R" => "R - aluminum, electroless nickel, higher corrosion requirement, -65 to +200 C",
        "S" => "S - corrosion resistant steel, electrodeposited nickel, firewall, -65 to +200 C",
        "T" => "T - aluminum, nickel fluorocarbon polymer, -65 to +175 C",
        "W" => "W - aluminum, olive drab cadmium, -65 to +175 C",
        "Y" => "Y - hermetic, corrosion resistant steel, passivated, -65 to +200 C",
        "Z" => "Z - aluminum, zinc-nickel, -65 to +175 C",
        "V" => "V - aluminum, tin-zinc, conductive, -65 to +175 C (added in revision N; not approved for NAVAIR)",
        "AA" => "AA - aluminum, tri-nickel alloy, conductive plating, -65 to +200 C (added in revision N; not approved for NAVAIR)",
        "AB" => "AB - aluminum, tin-zinc, higher performance variant of class V, -65 to +175 C (added in revision N; not approved for NAVAIR)",
        _ => $"Class {cls} - not a series III / IV class"
    };

    private static string D38999ShellLetter(string letter) => letter switch
    {
        "A" => "A — Shell size 09",
        "B" => "B — Shell size 11",
        "C" => "C — Shell size 13",
        "D" => "D — Shell size 15",
        "E" => "E — Shell size 17",
        "F" => "F — Shell size 19",
        "G" => "G — Shell size 21",
        "H" => "H — Shell size 23",
        "J" => "J — Shell size 25",
        _ => $"Shell letter {letter}"
    };

    private static string D38999LetterToNumeric(string letter) => letter switch
    {
        "A" => "09", "B" => "11", "C" => "13", "D" => "15",
        "E" => "17", "F" => "19", "G" => "21", "H" => "23", "J" => "25",
        _ => "?"
    };

    private static string D38999NumericToLetter(string sn) => sn.TrimStart('0') switch
    {
        "9"  => "A", "11" => "B", "13" => "C", "15" => "D",
        "17" => "E", "19" => "F", "21" => "G", "23" => "H", "25" => "J",
        _ => "?"
    };

    private static string D38999Keying(string key, bool s4 = false) => key switch
    {
        "N" => "N - normal position (the letter is required in the part number)",
        _ => $"Alternate polarization position {key}"
    };


    private static string MS26482PrefixInfo(string prefix) => prefix switch
    {
        // MIL-DTL-26482H Supplement 1 (14 Aug 2007) sheet titles
        "MS3110" => "Series 1 solder - wall mount receptacle",
        "MS3111" => "Series 1 solder - cable connecting (in-line) receptacle; classes E, F, J, P",
        "MS3112" => "Series 1 solder - box mount (flange) receptacle",
        "MS3113" => "Series 1 hermetic solder-mount receptacle; class H (MS3113J)",
        "MS3114" => "Series 1 solder - jam nut receptacle; classes E, F, H, P",
        "MS3119" => "Series 1 thru-bulkhead adapter; class E (MS3119E)",
        "MS3116" => "Series 1 solder - straight plug",
        "MS3120" => "Series 1 crimp - wall mount (flange, 4 holes) receptacle; classes E, F, P",
        "MS3121" => "Series 1 crimp - cable connecting (in-line) receptacle; classes E, F, P",
        "MS3122" => "Series 1 crimp - box mount (flange, 4 holes) receptacle",
        "MS3124" => "Series 1 crimp - jam nut receptacle (rear mounting); classes E, F, P",
        "MS3126" => "Series 1 crimp - straight plug",
        "MS3127" => "Series 1 crimp - box mount (flange, 4/6 holes) receptacle",
        "MS3128" => "Series 1 crimp - wall mount (4/6 holes) receptacle; classes E, F, P",
        "MS3470" => "Series 2 crimp - narrow flange (wall) mount receptacle; classes A, L, W",
        "MS3471" => "Series 2 crimp - cable connecting (in-line) receptacle; classes A, L, W",
        "MS3472" => "Series 2 crimp - wide flange mount receptacle; classes A, L, S, W",
        "MS3474" => "Series 2 crimp - jam nut receptacle (rear mounting); classes A, L, W",
        "MS3475" => "Series 2 crimp - straight plug, RFI shielded; classes L, W",
        "MS3476" => "Series 2 crimp - straight plug; classes A, L, S, W",
        _ => prefix
    };

    private static string MS26482Class(string cls) => cls switch
    {
        // MIL-DTL-26482H w/Amd 2, table I
        "A" => "A - grommet seal, nonconductive (series 2, 200 C)",
        "E" => "E - grommet seal, conductive (series 1; finish W, D, T or K)",
        "P" => "P - potted seal, conductive (series 1)",
        "H" => "H - hermetic seal, conductive",
        "J" => "J - insert seal with gland seal for jacketed cable, conductive (series 1 solder)",
        "L" => "L - fluid resistant, conductive electroless nickel (series 2, 200 C; space applications only; replaces class E for series 2)",
        "N" => "N - hermetic seal, crimp termination, conductive (series 2)",
        "F" => "F - grommet seal with strain relief clamp, conductive (series 1)",
        "W" => "W - cadmium plate, corrosion and fluid resistant, conductive (series 2, 175 C)",
        "K" => "K - zinc-nickel, corrosion and fluid resistant, conductive (series 2, 175 C)",
        "T" => "T - nickel fluorocarbon polymer, corrosion and fluid resistant, conductive (series 2, 175 C)",
        "D" => "D - pure electrodeposited aluminum, corrosion and fluid resistant, conductive (series 2, 175 C)",
        _ => $"Class {cls} - not a MIL-DTL-26482 class"
    };

    private static string MS26482Keying(string key) => key switch
    {
        // MIL-DTL-26482H 1.2.6 / MIL-STD-1669: normal position has no letter
        "W" or "X" or "Y" or "Z" => $"Alternate insert position {key} (MIL-STD-1669)",
        _ => $"{key} - not a MIL-DTL-26482 position letter (W, X, Y, Z; normal has no letter)"
    };

    private static string MS5015PrefixInfo(string prefix) => prefix switch
    {
        // shell styles per the Milnec 5015 catalogs' cross-reference tables (PM / TF / TM datasheets)
        "MS3100" => "Wall mount receptacle (solder)",
        "MS3101" => "Cable connecting (in-line) receptacle (solder)",
        "MS3102" => "Box mount receptacle (solder)",
        "MS3106" => "Straight plug (solder)",
        "MS3108" => "90 degree plug (solder)",
        "MS3400" => "Wall mount receptacle (crimp)",
        "MS3401" => "Cable connecting (in-line) receptacle (crimp)",
        "MS3402" => "Box mount receptacle (crimp)",
        "MS3404" => "Jam nut receptacle (crimp)",
        "MS3406" => "Straight plug (crimp)",
        "MS3408" => "Plug with 90 degree strain relief (crimp)",
        "MS3409" => "Plug with 45 degree strain relief (crimp)",
        "MS3450" => "Wall mount receptacle (crimp, rear release)",
        "MS3451" => "Cable connecting (in-line) receptacle (crimp, rear release)",
        "MS3452" => "Box mount receptacle (crimp, rear release)",
        "MS3454" => "Jam nut receptacle (crimp, rear release)",
        "MS3456" => "Straight plug (crimp, rear release)",
        "MS3459" => "Self-locking plug (crimp, rear release)",
        "MS3103" => "Receptacle for potted seal around wires (solder)",
        "MS3107" => "Quick disconnect plug (solder)",
        _ => prefix
    };

    private static string MS5015Class(string cls) => cls switch
    {
        // MIL-DTL-5015H 1.2.1 and table XIX
        "A" => "A - solid shell, solder contacts (aluminum, olive drab cadmium; limited environment resistance)",
        "B" => "B - split shell, solder contacts (aluminum, olive drab cadmium)",
        "C" => "C - pressurized, solder contacts for pressurized equipment",
        "D" => "D - high impact shock, crimp and solder contacts (wrought aluminum, olive drab cadmium)",
        "DJ" => "DJ - high impact shock, crimp contacts, with backshell connector assembly",
        "E" => "E - environment resistant, solder contacts (aluminum, olive drab cadmium)",
        "F" => "F - environment resistant, solder contacts, with clamp",
        "H" => "H - hermetic, solder contacts (ferrous alloy, electroless nickel)",
        "K" => "K - firewall, crimp and solder contacts (ferrous alloy)",
        "L" => "L - fluid resistant, crimp contacts (aluminum, electroless nickel, 200 C)",
        "P" => "P - environment resistant, potted, solder contacts",
        "R" => "R - crimp and solder contacts, grommet seal without clamp",
        "U" => "U - fluid resistant, crimp contacts (aluminum, electroless nickel, 200 C)",
        "W" => "W - general purpose, crimp contacts (aluminum, olive drab cadmium over nickel)",
        _ => $"Class {cls} - not a MIL-DTL-5015 class"
    };

    private static string M83513SlashSheet(string sheet) => int.TryParse(sheet, out var n) ? n switch
    {
        1 or 2 => "Solder cup, metal shell (Milnec MDS1 type)",
        3 or 4 => "Pre-wired, metal shell (Milnec MDH1 type)",
        >= 10 and <= 15 => "Condensed 90 degree PCB (Milnec MDP4 type)",
        >= 16 and <= 21 => "90 degree PCB (Milnec MDP3 type)",
        >= 22 and <= 27 => "PCB, straight (Milnec MDP1 type)",
        >= 28 and <= 33 => "Condensed PCB, straight (Milnec MDP2 type)",
        _ => $"Slash sheet /{sheet} - not in the Milnec cross-reference"
    } : sheet;

    private static string M83723SlashSheet(string sheet) => sheet switch
    {
        // pin / socket is set by the sheet (MIL-DTL-83723G; Milnec EV catalog Mil-Spec Conversion page)
        "71" => "Wall mount receptacle, socket contacts, bayonet", "72" => "Wall mount receptacle, pin contacts, bayonet",
        "73" => "Jam nut receptacle, socket contacts, bayonet", "74" => "Jam nut receptacle, pin contacts, bayonet",
        "75" => "Straight plug, socket contacts, bayonet", "76" => "Straight plug, pin contacts, bayonet",
        "77" => "Straight plug, RFI grounding, socket contacts, bayonet", "78" => "Straight plug, RFI grounding, pin contacts, bayonet",
        "82" => "Wall mount receptacle, socket contacts, threaded", "83" => "Wall mount receptacle, pin contacts, threaded",
        "84" => "Jam nut receptacle, socket contacts, threaded", "85" => "Jam nut receptacle, pin contacts, threaded",
        "86" => "Straight plug, socket contacts, threaded", "87" => "Straight plug, pin contacts, threaded",
        "91" => "Straight plug, RFI grounding, socket contacts, threaded", "92" => "Straight plug, RFI grounding, pin contacts, threaded",
        "95" => "Self-locking plug, socket contacts, threaded", "96" => "Self-locking plug, pin contacts, threaded",
        _ => $"Slash sheet /{sheet}"
    };


    private static string MS22992PrefixInfo(string prefix) => prefix switch
    {
        // MS90555G / MS90558G and the class L catalogs; MS90555 mates MS90556, MS90558 mates MS90557
        "MS90555" => "Wall mount receptacle (power source), socket contacts",
        "MS90556" => "Straight plug, pin contacts",
        "MS90557" => "Cable connecting receptacle, no coupling ring, socket contacts",
        "MS90558" => "Wall mount plug with coupling ring (equipment), pin contacts",
        "MS17344" => "Class C / J / R sheet (not on file)",
        _ => prefix
    };

    

    private static string AS95234SlashSheet(string sheet) => sheet switch
    {
        "1" => "In-line receptacle", "2" => "Box mount receptacle, front panel", "3" => "Box mount receptacle, rear panel",
        "4" => "Wall mount receptacle, front panel", "5" => "Wall mount receptacle, rear panel", "6" => "Straight plug",
        "7" => "Jam nut receptacle", "8" => "Jam nut receptacle with accessory threads", "9" => "Straight plug with grounding spring (EMI/RFI)",
        "13" => "Thru-bulkhead receptacle", _ => $"Slash sheet /{sheet}"
    };
}
