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
            _ when pn.StartsWith("D38999/") => DecodeD38999(pn),
            _ when pn.Replace(" ", "").StartsWith("8D") => DecodeSouriau(pn.Replace(" ", "")),
            _ when pn.Replace(" ", "").StartsWith("BACC63") => DecodeBacc63(pn.Replace(" ", "")),
            _ when CrossReference.AmphenolTV.IsMatch(pn.Replace(" ", "")) => DecodeAmphenolTV(pn.Replace(" ", "")),
            _ when CrossReference.MilnecTX.IsMatch(pn.Replace(" ", "")) || CrossReference.MilnecDLDS.IsMatch(pn.Replace(" ", ""))
                   || CrossReference.MilnecEV.IsMatch(pn.Replace(" ", "")) || CrossReference.MilnecBM.IsMatch(pn.Replace(" ", "")) => DecodeMilnec(pn.Replace(" ", "")),
            _ when CrossReference.IttKJB.IsMatch(pn.Replace(" ", "")) || CrossReference.IttKJL.IsMatch(pn.Replace(" ", ""))
                   || CrossReference.IttKJ.IsMatch(pn.Replace(" ", "")) => DecodeItt(pn.Replace(" ", "")),
            _ when ContactLookup?.Invoke(pn) is { } mc => DecodeMakerContact(pn, mc),
            _ when MolexRx.IsMatch(pn) => DecodeMolex(pn),
            _ when SamtecRx.IsMatch(pn) => DecodeSamtec(pn),
            _ when pn.Length > 7 && MS38999Sheets.ContainsKey(pn[..7]) => DecodeMS274xx(pn, pn[..7]),
            _ when pn.StartsWith("MS3110")  => DecodeMS26482(pn, "MS3110"),
            _ when pn.StartsWith("MS3111")  => DecodeMS26482(pn, "MS3111"),
            _ when pn.StartsWith("MS3112")  => DecodeMS26482(pn, "MS3112"),
            _ when pn.StartsWith("MS3114")  => DecodeMS26482(pn, "MS3114"),
            _ when pn.StartsWith("MS3116")  => DecodeMS26482(pn, "MS3116"),
            _ when pn.StartsWith("MS3120")  => DecodeMS26482(pn, "MS3120"),
            _ when pn.StartsWith("MS3121")  => DecodeMS26482(pn, "MS3121"),
            _ when pn.StartsWith("MS3122")  => DecodeMS26482(pn, "MS3122"),
            _ when pn.StartsWith("MS3124")  => DecodeMS26482(pn, "MS3124"),
            _ when pn.StartsWith("MS3126")  => DecodeMS26482(pn, "MS3126"),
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
            _ when pn.StartsWith("M83513/") => DecodeM83513(pn),
            _ when pn.StartsWith("M83723/") => DecodeM83723(pn),
            _ when pn.StartsWith("M24308/") => DecodeM24308(pn),
            _ when pn.StartsWith("MS90555") => DecodeMS22992(pn, "MS90555"),
            _ when pn.StartsWith("MS90556") => DecodeMS22992(pn, "MS90556"),
            _ when pn.StartsWith("MS90557") => DecodeMS22992(pn, "MS90557"),
            _ when pn.StartsWith("MS90558") => DecodeMS22992(pn, "MS90558"),
            _ when pn.StartsWith("MS17344") => DecodeMS22992(pn, "MS17344"),
            _ when pn.StartsWith("AS95234/")=> DecodeAS95234(pn),
            _ => null
        };
    }

    // ── MIL-DTL-38999 Series III/IV (D38999/XX...) ───────────────────────────
    // Pattern: D38999 / SS  C  LL  NN  II  T  K
    //          prefix  dash class shell-letter shell-num insert contact-type keying
    private static DecodeResult DecodeD38999(string pn)
    {
        // e.g. D38999/26WJ35SN  or  D38999/20WA09N03P
        var fields = new List<DecodedField>();

        if (pn.Length < 10) return Unknown(pn, "MIL-DTL-38999");

        // Extract shell style code (2 digits after the slash)
        var afterSlash = pn[7..]; // everything after "D38999/"
        if (afterSlash.Length < 2) return Unknown(pn, "MIL-DTL-38999");

        var styleCode = afterSlash[..2];
        fields.Add(new DecodedField(
            $"D38999/{styleCode}",
            "Prefix / Shell Style",
            D38999ShellStyle(styleCode),
            "MIL-DTL-38999"
        ));

        var rest = afterSlash[2..];
        if (rest.Length == 0) return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 Series III/IV", fields);

        // Class (1 letter)
        var cls = rest[0].ToString();
        fields.Add(new DecodedField(cls, "Class", D38999Class(cls)));
        rest = rest[1..];

        // Shell size letter (1 letter A-J)
        if (rest.Length > 0 && char.IsLetter(rest[0]))
        {
            var sl = rest[0].ToString();
            var impliedNumeric = D38999LetterToNumeric(sl);
            fields.Add(new DecodedField(sl, "Shell Size",
                $"{D38999ShellLetter(sl)} (implies shell size {impliedNumeric})"));
            rest = rest[1..];
        }

        // Shell size numeric (2 digits)
        if (rest.Length >= 2 && char.IsDigit(rest[0]) && char.IsDigit(rest[1]))
        {
            var sn = rest[..2];
            fields.Add(new DecodedField(sn, "Shell Size (Numeric)", $"Shell size {int.Parse(sn)}"));
            rest = rest[2..];
        }

        // Insert arrangement (2 digits)
        if (rest.Length >= 2 && char.IsDigit(rest[0]))
        {
            var ins = rest[..2];
            fields.Add(new DecodedField(ins, "Insert Arrangement",
                $"Insert code {ins} — determines pin count and contact layout"));
            rest = rest[2..];
        }

        // Contact type (P or S)
        if (rest.Length >= 1 && (rest[0] == 'P' || rest[0] == 'S'))
        {
            var ct = rest[0].ToString();
            fields.Add(new DecodedField(ct, "Contact Type",
                ct == "P" ? "Pin contacts (male)" : "Socket contacts (female)"));
            rest = rest[1..];
        }

        // Keying (N, A-E)
        if (rest.Length >= 1)
        {
            var key = rest[0].ToString();
            fields.Add(new DecodedField(key, "Keying", D38999Keying(key)));
        }

        return new DecodeResult(pn, "MIL-DTL-38999", "MIL-DTL-38999 Series III / IV", fields);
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
                                      "DS" => "DS - MIL-DTL-38999 Series II type", "BM" => "BM - MIL-DTL-26482 Series 2 type", _ => "EV - MIL-DTL-83723 Series III type" };
        f.Add(new(pn[..(pn.StartsWith("EV") ? 4 : 4)], "Series / Shell Style", fam));
        var dash = pn.IndexOf("-R", StringComparison.Ordinal) > 0 || pn.Count(c => c == '-') > 1;
        if (dash) f.Add(new(pn[(pn.IndexOf('-', pn.IndexOf('-') + 1))..], "Kit Options", "Backshell / accessory kit suffix (not part of the connector equivalence)"));
        string? warn;
        if (tr.MilPn != null)
        {
            var cn = ConnectorLookup?.Invoke(tr.MilPn);
            f.Add(new(tr.MilPn, "MIL Equivalent", cn != null ? $"{cn.ShellStyle}, {cn.ContactCount} x size {cn.ContactSize}" : "Not in the database",
                      pn.StartsWith("EV") ? CrossReference.MilnecEvSource : CrossReference.MilnecSource));
            warn = cn == null ? $"{tr.MilPn} is not in the database - check the layout and class."
                 : pn.StartsWith("EV") ? null
                 : pn.StartsWith("BM") ? "Finish matched by the catalog's descriptions (N electroless nickel = class L, W cadmium = class W). Class L is for space applications only per MIL-DTL-26482H."
                 : "Finish matched by the catalog's descriptions" + (pn.StartsWith("TX") ? "." : "; the MS class (T, or E for box mount) is not in the Milnec number and is assumed.");
        }
        else warn = $"No MIL equivalent: {tr.WhyNot}.";
        return new DecodeResult(pn, "Milnec", $"Milnec {fam} - commercial part", f, warn);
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
    private static DecodeResult DecodeBacc63(string pn)
    {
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
        ["MS27477"] = ("Series II", "Jam nut receptacle, hermetic"),
        ["MS27478"] = ("Series II", "Solder mount receptacle, hermetic"),
    };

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
            _ => "Unknown finish"
        }));
        if ("ABCDEFNLRTUZ".IndexOf(fin) < 0) warn.Add($"finish {fin} is not a Series I/II finish");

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
        if (!s1 && ct is "H" or "J") warn.Add("1500-cycle contacts (H/J) are not listed for Series II in the catalogs on file");

        return new DecodeResult(pn, "MIL-DTL-38999", $"MIL-DTL-38999 {series}", fields,
            warn.Count > 0 ? "Check this part number: " + string.Join("; ", warn) + "." : null);
    }

    //          prefix class insert contact keying
    private static DecodeResult DecodeMS26482(string pn, string prefix)
    {
        // MIL-DTL-26482H 1.1.1: series 1  MS<sheet><class><shell>-<insert><contact>[position][finish]  e.g. MS3114E12-10PYT
        //                       series 2  MS<sheet><class><shell>-<insert><contact>[position]          e.g. MS3470L12-10PY
        var fields = new List<DecodedField> { new(prefix, "MS Sheet / Shell Style", MS26482PrefixInfo(prefix), "MIL-DTL-26482H Supplement 1") };
        bool s2 = prefix.StartsWith("MS347");
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..], s2 ? @"^([A-Z])(\d{1,2})-(\d{1,3})([PSABC])([WXYZ])?$"
                                                                                : @"^([A-Z])(\d{1,2})-(\d{1,3})([PSABC])([WXYZ])?([DTK])?$");
        if (!m.Success)
            return new DecodeResult(pn, "MIL-DTL-26482", "MIL-DTL-26482", fields,
                s2 ? "Does not follow the series 2 pattern MS<sheet> class shell-insert contact [W/X/Y/Z], e.g. MS3470L12-10PY."
                   : "Does not follow the series 1 pattern MS<sheet> class shell-insert contact [W/X/Y/Z] [D/T/K], e.g. MS3114E12-10PYT.");
        var warn = new List<string>();
        string cls = m.Groups[1].Value;
        fields.Add(new(cls, "Class", MS26482Class(cls)));
        var ok = s2 ? "ALWKTDSN" : "EPJFH";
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
                "" => "W - cadmium (default, no letter)", "D" => "D - pure electrodeposited aluminum",
                "T" => "T - nickel fluorocarbon polymer", _ => "K - zinc-nickel"
            }, "MIL-DTL-26482H 3.3.9.4"));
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
        var m = System.Text.RegularExpressions.Regex.Match(pn[prefix.Length..],
            @"^(DJ|[A-Z])([ST])?(\d{1,2}(?:SL|S)?)([-CY])(\d{1,3})([PSCDEAB])([WXYZ])?$");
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
        if (series.StartsWith("I ")) warn.Add("all series I (solder) classes are cancelled or inactive for new design (MIL-DTL-5015H 6.3k) - check the MS sheet");
        return new DecodeResult(pn, "MIL-DTL-5015", $"MIL-DTL-5015 Series {series}", fields,
            warn.Count > 0 ? "Check: " + string.Join("; ", warn) + "." : null);
    }

    // ── MIL-DTL-83513 Micro-D (M83513/XX-NNT) ────────────────────────────────
    // Pattern: M83513/03  -  9  P
    //          prefix     dash contacts type
    private static DecodeResult DecodeM83513(string pn)
    {
        var fields = new List<DecodedField>();

        var slashIdx = pn.IndexOf('-');
        if (slashIdx < 0) return Unknown(pn, "MIL-DTL-83513");

        var prefix = pn[..slashIdx];
        var rest   = pn[(slashIdx + 1)..];

        fields.Add(new DecodedField(prefix, "Prefix / Slash Sheet",
            M83513SlashSheet(prefix), "MIL-DTL-83513 Micro-D"));

        // Contact count (digits)
        var cntMatch = System.Text.RegularExpressions.Regex.Match(rest, @"^(\d+)");
        if (cntMatch.Success)
        {
            var cnt = cntMatch.Value;
            fields.Add(new DecodedField(cnt, "Contact Count", $"{cnt} contacts"));
            rest = rest[cnt.Length..];
        }

        // Contact type
        if (rest.Length > 0 && (rest[0] == 'P' || rest[0] == 'S'))
        {
            var ct = rest[0].ToString();
            fields.Add(new DecodedField(ct, "Contact Type",
                ct == "P" ? "Pin contacts (male)" : "Socket contacts (female)"));
        }

        return new DecodeResult(pn, "MIL-DTL-83513", "MIL-DTL-83513 Micro-D", fields);
    }

    // ── MIL-DTL-83723 (M83723/71...) ─────────────────────────────────────────
    // Pattern: M83723/71  W  10  3  P  N
    //          prefix    class shell insert type keying
    private static DecodeResult DecodeM83723(string pn)
    {
        var fields = new List<DecodedField>();

        // Find prefix (up through /XX)
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^(M83723/\d+)(.*)");
        if (!m.Success) return Unknown(pn, "MIL-DTL-83723");

        var prefix = m.Groups[1].Value;
        var rest   = m.Groups[2].Value;

        fields.Add(new DecodedField(prefix, "Prefix / Slash Sheet",
            M83723SlashSheet(prefix), "MIL-DTL-83723 Series III"));

        // Class
        if (rest.Length > 0 && char.IsLetter(rest[0]))
        {
            var cls = rest[0].ToString();
            fields.Add(new DecodedField(cls, "Class", D38999Class(cls)));
            rest = rest[1..];
        }

        // Shell + insert (digits e.g. 103 = shell 10, insert 3)
        var snm = System.Text.RegularExpressions.Regex.Match(rest, @"^(\d{2,3})");
        if (snm.Success)
        {
            var digits = snm.Value;
            if (digits.Length >= 3)
            {
                var shell  = digits[..^1];
                var insert = digits[^1..];
                fields.Add(new DecodedField(shell, "Shell Size", $"Shell size {shell}"));
                fields.Add(new DecodedField(insert, "Insert Arrangement", $"Insert code {insert}"));
            }
            else
            {
                fields.Add(new DecodedField(digits, "Shell / Insert", digits));
            }
            rest = rest[digits.Length..];
        }

        // Contact type
        if (rest.Length > 0 && (rest[0] == 'P' || rest[0] == 'S'))
        {
            var ct = rest[0].ToString();
            fields.Add(new DecodedField(ct, "Contact Type",
                ct == "P" ? "Pin contacts (male)" : "Socket contacts (female)"));
            rest = rest[1..];
        }

        // Keying
        if (rest.Length > 0)
        {
            var key = rest[0].ToString();
            fields.Add(new DecodedField(key, "Keying", D38999Keying(key)));
        }

        return new DecodeResult(pn, "MIL-DTL-83723", "MIL-DTL-83723 Series III", fields);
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
        [24] = ("G", "Plug, pin contacts, PCB tails (straight or right angle)", false),
        [25] = ("-", "Male screw lock (hardware)", false),
        [26] = ("-", "Female screw lock (hardware)", false),
        [27] = ("G", "Receptacle, socket contacts, IDC", false),
        [28] = ("G", "Plug, pin contacts, IDC", false),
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
        var fields = new List<DecodedField>();
        fields.Add(new DecodedField(prefix, "Prefix / Shell Style", MS22992PrefixInfo(prefix), "MIL-DTL-22992"));

        var rest = pn[prefix.Length..];

        if (rest.Length > 0 && char.IsLetter(rest[0]))
        {
            var cls = rest[0].ToString();
            fields.Add(new DecodedField(cls, "Class", MS22992Class(cls)));
            rest = rest[1..];
        }

        var insMatch = System.Text.RegularExpressions.Regex.Match(rest, @"^(\d+-\d+|\d+)");
        if (insMatch.Success)
        {
            var ins = insMatch.Value;
            var parts = ins.Split('-');
            fields.Add(new DecodedField(parts[0], "Shell Size", $"Shell size {parts[0]}"));
            if (parts.Length > 1)
                fields.Add(new DecodedField(parts[1], "Insert Arrangement", $"Insert code {parts[1]}"));
            rest = rest[ins.Length..];
        }

        if (rest.Length > 0 && (rest[0] == 'P' || rest[0] == 'S'))
        {
            var ct = rest[0].ToString();
            fields.Add(new DecodedField(ct, "Contact Type",
                ct == "P" ? "Pin contacts (male)" : "Socket contacts (female)"));
        }

        return new DecodeResult(pn, "MIL-DTL-22992", "MIL-DTL-22992", fields);
    }

    // ── AS95234 Reverse Bayonet ───────────────────────────────────────────────
    private static DecodeResult DecodeAS95234(string pn)
    {
        var fields = new List<DecodedField>();
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^(AS95234/\d+)-(\d+)-(\d+)([PS])$");
        if (!m.Success) return Unknown(pn, "AS95234");

        var prefix = m.Groups[1].Value;
        var shell  = m.Groups[2].Value;
        var insert = m.Groups[3].Value;
        var ct     = m.Groups[4].Value;

        fields.Add(new DecodedField(prefix, "Prefix / Shell Style", AS95234SlashSheet(prefix), "AS95234 Reverse Bayonet"));
        fields.Add(new DecodedField(shell,  "Shell Size", $"Shell size {shell}"));
        fields.Add(new DecodedField(insert, "Insert Arrangement", $"Insert code {insert}"));
        fields.Add(new DecodedField(ct,     "Contact Type",
            ct == "P" ? "Pin contacts (male)" : "Socket contacts (female)"));

        return new DecodeResult(pn, "AS95234", "AS95234 Reverse Bayonet", fields);
    }

    private static DecodeResult Unknown(string pn, string spec) =>
        new(pn, spec, spec, new List<DecodedField>(),
            "Part number structure could not be fully decoded.");

    // ── Lookup tables ─────────────────────────────────────────────────────────

    private static string D38999ShellStyle(string code) => code switch
    {
        "20" => "Wall Mount Receptacle",
        "21" => "Hermetic Box Mount Receptacle",
        "23" => "Hermetic Jam Nut Receptacle",
        "24" => "Jam Nut Receptacle",
        "25" => "Hermetic Straight Plug",
        "26" => "Straight Plug",
        "27" => "Hermetic Right Angle Plug",
        "46" => "Series IV Wall Mount Receptacle",
        "47" => "Series IV Straight Plug",
        _ => $"Shell style code {code}"
    };

    private static string D38999Class(string cls) => cls switch
    {
        "W" => "W — Aluminum alloy / Olive drab cadmium",
        "G" => "G — Aluminum alloy / Electroless nickel",
        "T" => "T — Titanium alloy",
        "Z" => "Z — Aluminum alloy / Zinc-nickel",
        "J" => "J — Aluminum alloy / Nickel-PTFE",
        "K" => "K — Aluminum alloy / Electroless nickel + PTFE",
        "M" => "M — Aluminum alloy / Black zinc-cobalt",
        "P" => "P — Aluminum alloy / Passivate",
        "R" => "R — Aluminum alloy / Bright dip",
        "Y" => "Y — Stainless steel",
        "H" => "H — Aluminum alloy / Electroless nickel (Hermetic)",
        "N" => "N — Aluminum alloy / Olive drab cadmium (Hermetic)",
        _ => $"Class {cls}"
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

    private static string D38999Keying(string key) => key switch
    {
        "N" => "N — No keying (universal mating)",
        "A" => "A — Keying position A",
        "B" => "B — Keying position B",
        "C" => "C — Keying position C",
        "D" => "D — Keying position D",
        "E" => "E — Keying position E",
        _ => $"Keying {key}"
    };


    private static string MS26482PrefixInfo(string prefix) => prefix switch
    {
        // MIL-DTL-26482H Supplement 1 (14 Aug 2007) sheet titles
        "MS3110" => "Series 1 solder - wall mount receptacle",
        "MS3111" => "Series 1 solder - cable connecting (in-line) receptacle; classes E, F, J, P",
        "MS3112" => "Series 1 solder - box mount (flange) receptacle",
        "MS3114" => "Series 1 solder - jam nut receptacle; classes E, F, H, P",
        "MS3116" => "Series 1 solder - straight plug",
        "MS3120" => "Series 1 crimp - wall mount (flange, 4 holes) receptacle; classes E, F, P",
        "MS3121" => "Series 1 crimp - cable connecting (in-line) receptacle; classes E, F, P",
        "MS3122" => "Series 1 crimp - box mount (flange, 4 holes) receptacle",
        "MS3124" => "Series 1 crimp - jam nut receptacle (rear mounting); classes E, F, P",
        "MS3126" => "Series 1 crimp - straight plug",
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

    private static string M83513SlashSheet(string prefix) => prefix switch
    {
        "M83513/01" => "/01 — PCB Right Angle Receptacle",
        "M83513/02" => "/02 — PCB Vertical Receptacle",
        "M83513/03" => "/03 — Panel Mount Receptacle (solder cup)",
        "M83513/04" => "/04 — Cable Plug (solder cup)",
        _ => $"Slash sheet {prefix}"
    };

    private static string M83723SlashSheet(string prefix) => prefix switch
    {
        "M83723/71" => "/71 — Box Mount Receptacle (Series III)",
        "M83723/75" => "/75 — Straight Plug (Series III)",
        "M83723/82" => "/82 — Jam Nut Receptacle (Series III)",
        _ => $"Slash sheet {prefix}"
    };


    private static string MS22992PrefixInfo(string prefix) => prefix switch
    {
        "MS90555" => "Box Mount Receptacle",
        "MS90556" => "Cable Receptacle",
        "MS90557" => "Straight Plug",
        "MS90558" => "Angle Plug",
        "MS17344" => "Jam Nut Receptacle",
        _ => prefix
    };

    private static string MS22992Class(string cls) => cls switch
    {
        "L" => "L — Aluminum alloy",
        "Q" => "Q — Stainless steel",
        _ => $"Class {cls}"
    };

    private static string AS95234SlashSheet(string prefix) => prefix switch
    {
        "AS95234/1" => "/1 — Receptacle (Reverse Bayonet coupling)",
        "AS95234/2" => "/2 — Straight Plug (Reverse Bayonet coupling)",
        "AS95234/3" => "/3 — Jam Nut Receptacle (Reverse Bayonet coupling)",
        _ => $"Slash sheet {prefix}"
    };
}
