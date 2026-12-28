using ConnectorDB.Models;
using Dapper;
using Microsoft.Data.Sqlite;

namespace ConnectorDB.Services;

public class ConnectorService
{
    private readonly string _connectionString;
    private readonly string _correctionsConnectionString;

    public ConnectorService(IConfiguration config)
    {
        var path = config["DatabasePath"]
            ?? throw new InvalidOperationException("DatabasePath not configured.");
        _connectionString = $"Data Source={path};Mode=ReadOnly;Cache=Shared";

        var corrPath = config["CorrectionsPath"]
            ?? Path.Combine(Path.GetDirectoryName(path)!, "corrections.db");
        Directory.CreateDirectory(Path.GetDirectoryName(corrPath)!);
        _correctionsConnectionString = $"Data Source={corrPath};Mode=ReadWriteCreate";
        try
        {
            using var cdb = new SqliteConnection(_correctionsConnectionString);
            cdb.Execute("""
                CREATE TABLE IF NOT EXISTS corrections (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    connector_part_number TEXT, field_name TEXT,
                    old_value TEXT, corrected_value TEXT, correction_notes TEXT,
                    submitted_at TEXT DEFAULT (datetime('now')), status TEXT DEFAULT 'pending')
                """);
        }
        catch (Exception ex) { Console.WriteLine($"Corrections DB unavailable: {ex.Message}"); }
    }

    private SqliteConnection Open() => new(_connectionString);
    private SqliteConnection OpenCorrections() => new(_correctionsConnectionString);

    // ── Summary ────────────────────────────────────────────────────────────
    public Summary GetSummary()
    {
        using var db = Open();
        var total  = db.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM connectors WHERE spec NOT LIKE '%Cross Reference%'");
        var crossref = db.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM connectors WHERE spec LIKE '%Cross Reference%'");
        var specs  = db.ExecuteScalar<int>(
            "SELECT COUNT(DISTINCT spec) FROM connectors WHERE spec NOT LIKE '%Cross Reference%'");
        return new Summary { TotalConnectors = total, CrossReferences = crossref, Specs = specs };
    }

    // ── Specs for filter dropdowns ─────────────────────────────────────────
    public IEnumerable<SpecGroup> GetSpecs()
    {
        using var db = Open();
        return db.Query<SpecGroup>(
            "SELECT spec AS Spec, series AS Series, COUNT(*) AS Count " +
            "FROM connectors GROUP BY spec, series ORDER BY spec, series");
    }

    // ── Search ─────────────────────────────────────────────────────────────
    // ── Hidden part numbers (rows moved to connectors_unverified with a reason) ─────────────
    // The live database keeps them as hidden_parts + hidden_reasons (scripts/make_deploy_db.py); the master copy has the full table.
    public class HiddenPart { public string PartNumber { get; set; } = ""; public string? Prefix { get; set; } public string? Reason { get; set; } }
    public HiddenPart? GetHidden(string pn)
    {
        using var db = Open();
        try { return db.QueryFirstOrDefault<HiddenPart>("SELECT h.part_number AS PartNumber, h.prefix AS Prefix, r.reason AS Reason FROM hidden_parts h LEFT JOIN hidden_reasons r ON r.id = h.reason_id WHERE h.part_number = @pn", new { pn }); }
        catch { }
        try { return db.QueryFirstOrDefault<HiddenPart>("SELECT part_number AS PartNumber, prefix AS Prefix, hidden_reason AS Reason FROM connectors_unverified WHERE part_number = @pn", new { pn }); }
        catch { return null; }
    }

    // ── Sheet pages: one page per MIL/AS slash or MS sheet with 20+ parts ───────────────────────
    public class SheetInfo { public string Prefix { get; set; } = ""; public string Spec { get; set; } = ""; public string? Series { get; set; } public string? ShellStyle { get; set; } public int Parts { get; set; } public int Qualified { get; set; } }
    private static List<SheetInfo>? _sheets;
    public List<SheetInfo> GetSheets()
    {
        if (_sheets != null) return _sheets;
        using var db = Open();
        try
        {   // precomputed by scripts/make_deploy_db.py on the live database
            _sheets = db.Query<SheetInfo>("SELECT prefix AS Prefix, spec AS Spec, series AS Series, shell_style AS ShellStyle, parts AS Parts, qualified AS Qualified FROM sheet_index ORDER BY spec, prefix").ToList();
            return _sheets;
        }
        catch { }
        _sheets = db.Query<SheetInfo>(@"SELECT prefix AS Prefix, MIN(spec) AS Spec, MIN(series) AS Series, MIN(shell_style) AS ShellStyle,
                COUNT(*) AS Parts, COALESCE(SUM(qpl_status = 'qualified'), 0) AS Qualified
            FROM connectors WHERE prefix IS NOT NULL AND spec NOT LIKE 'Molex%' GROUP BY prefix HAVING COUNT(*) >= 20 ORDER BY MIN(spec), prefix").ToList();
        return _sheets;
    }
    public class SheetArr { public string Shell { get; set; } = ""; public string? Ins { get; set; } public int? Contacts { get; set; } public string? Size { get; set; } public int Parts { get; set; } public int Qualified { get; set; } public string? PinEx { get; set; } public string? SockEx { get; set; } }
    public class SheetSource { public string Supplier { get; set; } = ""; public string? Designation { get; set; } }
    public record SheetDetail(SheetInfo Info, List<(string Label, string Values)> Facts, List<SheetArr> Arrangements, List<string> MateSheets,
                              List<SheetSource> QplSources, string? QplName, List<(string Reason, int Count)> Hidden, List<string> Sources);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<SheetDetail>> _sheetCache = new();
    public SheetDetail? GetSheet(string prefix)
    {
        var info = GetSheets().FirstOrDefault(s => s.Prefix.Equals(prefix, StringComparison.OrdinalIgnoreCase));
        if (info == null) return null;
        // the data is read-only between deploys, so each sheet page is built once
        return _sheetCache.GetOrAdd(info.Prefix, _ => new Lazy<SheetDetail>(() => BuildSheet(info))).Value;
    }
    private SheetDetail BuildSheet(SheetInfo info)
    {
        using var db = Open();
        var p = new { p = info.Prefix };
        string Distinct(string col) => string.Join(", ", db.Query<string>($"SELECT {col} FROM connectors WHERE prefix = @p AND {col} IS NOT NULL AND {col} <> '' GROUP BY {col} ORDER BY COUNT(*) DESC LIMIT 12", p));
        var facts = new List<(string, string)>
        {
            ("Specification", info.Spec), ("Series", Distinct("series")), ("Connector type", Distinct("connector_type")),
            ("Shell style", Distinct("shell_style")), ("Mounting", Distinct("mounting_type")), ("Termination", Distinct("termination_type")),
            ("Environment", Distinct("environment_type")),
            ("Classes", string.Join(", ", db.Query<(string c, int n)>("SELECT class, COUNT(*) FROM connectors WHERE prefix = @p AND class IS NOT NULL GROUP BY class ORDER BY class", p).Select(x => $"{x.c} ({x.n:N0})"))),
            ("Finishes / plating", Distinct("shell_plating")), ("Contact sizes", Distinct("contact_size")),
        };
        facts = facts.Where(f => !string.IsNullOrEmpty(f.Item2)).ToList();
        // one example pin and socket part per shell/insert: qualified first, then the normal-position P/S part, then the shortest
        var rowsA = db.Query<(string? num, string? let, string? ins, long? n, string? sz, string? ct, string? q, string pn)>(
            "SELECT shell_size_numeric, shell_size_letter, insert_arrangement, contact_count, contact_size, contact_type, qpl_status, part_number FROM connectors WHERE prefix = @p", p).ToList();
        string Shell((string? num, string? let, string? ins, long? n, string? sz, string? ct, string? q, string pn) r) =>
            r.num != null && r.let != null ? $"{r.num} ({r.let})" : r.num ?? r.let ?? "";
        string? Pick(IEnumerable<(string? num, string? let, string? ins, long? n, string? sz, string? ct, string? q, string pn)> g, string ct) =>
            g.Where(r => r.ct == ct).OrderBy(r => r.q == "qualified" ? 0 : 1).ThenBy(r => r.pn.EndsWith(ct) || r.pn.EndsWith(ct + "N") ? 0 : 1)
             .ThenBy(r => r.pn.Length).ThenBy(r => r.pn, StringComparer.Ordinal).Select(r => r.pn).FirstOrDefault();
        // "06" and "6" are the same MIL-STD-1560 arrangement (both spellings are in the data and in DLA FLIS records)
        static string? Ins0(string? s) => s != null && s.Length > 1 && s[0] == '0' && s.All(char.IsDigit) ? s.TrimStart('0') : s;
        var arr = rowsA.GroupBy(r => (Shell(r), Ins0(r.ins))).Select(g => new SheetArr {
            Shell = g.Key.Item1, Ins = g.Key.Item2, Contacts = (int?)g.Max(r => r.n), Size = g.Select(r => r.sz).FirstOrDefault(x => x != null),
            Parts = g.Count(), Qualified = g.Count(r => r.q == "qualified"), PinEx = Pick(g, "P"), SockEx = Pick(g, "S") }).ToList();
        static (int, string) ShellKey(string s) { var m = System.Text.RegularExpressions.Regex.Match(s, @"^\d+"); return m.Success ? (int.Parse(m.Value), s) : (s.Length == 1 ? s[0] - 'A' : 999, s); }
        static int InsKey(string? s) { var m = System.Text.RegularExpressions.Regex.Match(s ?? "", @"\d+$"); return m.Success ? int.Parse(m.Value) : 9999; }
        arr = arr.OrderBy(a => ShellKey(a.Shell)).ThenBy(a => InsKey(a.Ins)).ThenBy(a => a.Ins).ToList();
        // mating sheets: prefixes of the parts named in mating_connectors on a sample of rows
        var matePns = db.Query<string>("SELECT mating_connectors FROM connectors WHERE prefix = @p AND mating_connectors IS NOT NULL LIMIT 400", p)
            .SelectMany(m => m.Split(';').Select(x => x.Trim())).Where(x => x != "").Distinct().Take(2000).ToList();
        var mates = matePns.Count == 0 ? new List<string>() : db.Query<string>("SELECT DISTINCT prefix FROM connectors WHERE part_number IN @m", new { m = matePns }).OrderBy(x => x).ToList();
        var qpl = QplForSheet(db, info.Prefix, out var qplName);
        List<(string, int)> hidden;
        try { hidden = db.Query<(string, int)>("SELECT r.reason, COUNT(*) FROM hidden_parts h JOIN hidden_reasons r ON r.id = h.reason_id WHERE h.prefix = @p GROUP BY r.reason ORDER BY 2 DESC LIMIT 8", p).ToList(); }
        catch { try { hidden = db.Query<(string, int)>("SELECT hidden_reason, COUNT(*) FROM connectors_unverified WHERE prefix = @p GROUP BY 1 ORDER BY 2 DESC LIMIT 8", p).ToList(); } catch { hidden = new(); } }
        var sources = db.Query<string>("SELECT verified_source FROM connectors WHERE prefix = @p AND verified_source IS NOT NULL GROUP BY 1 ORDER BY COUNT(*) DESC LIMIT 4", p).ToList();
        return new SheetDetail(info, facts, arr, mates, qpl, qplName, hidden, sources);
    }
    private List<SheetSource> QplForSheet(System.Data.IDbConnection db, string prefix, out string? name)
    {
        name = null;
        try
        {
            var a = db.Query<SheetSource>("SELECT supplier AS Supplier, mfr_designation AS Designation FROM qpl_listings WHERE gov_sheet = @p GROUP BY supplier, mfr_designation ORDER BY supplier", new { p = prefix }).ToList();
            if (a.Count > 0) { name = "QPL-38999"; return a; }
            a = db.Query<SheetSource>("SELECT supplier AS Supplier, mfr_designation AS Designation FROM qpl_sis WHERE gov_sheet = @p GROUP BY supplier, mfr_designation ORDER BY supplier", new { p = prefix }).ToList();
            if (a.Count > 0) { name = prefix.StartsWith("M83723") ? "QPL-83723" : "QPL-26482"; return a; }
            a = db.Query<SheetSource>("SELECT supplier AS Supplier, NULL AS Designation FROM qpl_50151 WHERE sheets_json LIKE @p GROUP BY supplier ORDER BY supplier", new { p = $"%\"{prefix}\"%" }).ToList();
            if (a.Count > 0) { name = "QPL-50151"; return a; }
        }
        catch { }
        return new();
    }

    // Distinct prefixes, read once: the "prefix contains the text" test runs in memory and becomes an indexed IN lookup
    private static string[]? _prefixes;
    private static readonly object _prefixLock = new();
    private static string[] Prefixes(System.Data.IDbConnection db)
    {
        if (_prefixes != null) return _prefixes;
        lock (_prefixLock) return _prefixes ??= db.Query<string>("SELECT DISTINCT prefix FROM connectors WHERE prefix IS NOT NULL").ToArray();
    }

    // Search. With a text query and no filters, the matching part numbers come from narrow index-only queries
    // (part number LIKE scans the primary-key index, not the full rows) joined with UNION ALL so the LIMIT stops
    // them early; only the matched rows are then read. SQLite's LIKE is already case-insensitive for ASCII.
    public IEnumerable<Connector> Search(
        string? q, string? spec, string? series, string? type, int limit, string? qpl = null)
    {
        using var db = Open();
        var where = new List<string>();
        var parms = new DynamicParameters();
        const string cols = @"part_number AS PartNumber, spec AS Spec, series AS Series,
                   prefix AS Prefix, connector_type AS ConnectorType,
                   shell_style AS ShellStyle, insert_arrangement AS InsertArrangement,
                   contact_count AS ContactCount, contact_size AS ContactSize,
                   contact_type AS ContactType, qpl_status AS QplStatus";

        if (!string.IsNullOrWhiteSpace(spec))   { where.Add("spec = @spec");             parms.Add("spec", spec); }
        if (!string.IsNullOrWhiteSpace(series))  { where.Add("series = @series");         parms.Add("series", series); }
        if (!string.IsNullOrWhiteSpace(type))    { where.Add("connector_type = @type");   parms.Add("type", type); }
        // qpl_status is set by scripts/qpl_status.py from the DLA QPL supplemental sheets (38999, 26482, 5015, 83723 only)
        if (qpl == "yes") where.Add("qpl_status = 'qualified'");
        else if (qpl == "no") where.Add("qpl_status IN ('not qualified', 'sheet not on QPL')");

        if (!string.IsNullOrWhiteSpace(q))
        {
            var raw = q.Trim();
            var uq = raw.ToUpperInvariant();
            parms.Add("q", $"%{uq}%");
            parms.Add("exact", uq);
            parms.Add("raw", raw);
            var pfx = Prefixes(db).Where(p => p.Contains(uq, StringComparison.OrdinalIgnoreCase)).Take(2000).ToList();
            parms.Add("pfx", pfx);
            // Molex numbers are often written without dashes and with leading zeros (39-01-2020 = 39012020 = 0039012020)
            var digits = System.Text.RegularExpressions.Regex.IsMatch(uq, @"^\d{8,10}$") ? uq.TrimStart('0') : null;
            if (digits != null) parms.Add("digits", $"%{digits}");
            // Souriau 8D / Amphenol TV numbers: also find the MIL-DTL-38999 equivalent
            var mil = CrossReference.ToMil(uq).MilPn;
            if (mil != null) parms.Add("mil", mil);

            var molex = "spec IN ('Molex Mini-Fit Jr.','Molex MLX') AND REPLACE(part_number,'-','') LIKE @digits";
            var b = new List<string> {
                "SELECT part_number FROM connectors WHERE part_number LIKE @q",
                "SELECT part_number FROM connectors WHERE insert_arrangement IN (@exact, @raw) AND part_number NOT LIKE @q" };
            if (pfx.Count > 0) b.Add("SELECT part_number FROM connectors WHERE prefix IN @pfx AND part_number NOT LIKE @q");
            if (digits != null) b.Add("SELECT part_number FROM connectors WHERE " + molex);
            if (mil != null) b.Add("SELECT part_number FROM connectors WHERE part_number = @mil");
            if (where.Count > 0)
            {
                // With filters: count the text matches (capped). None -> nothing to read. Up to 50,000 -> read only
                // those rows and apply the filters to them. More than that -> the filtered table scan below.
                var union = string.Join(" UNION ALL ", b);
                var n = db.ExecuteScalar<int>($"SELECT COUNT(*) FROM (SELECT 1 FROM ({union}) LIMIT 50001)", parms);
                if (n == 0) return Enumerable.Empty<Connector>();
                if (n <= 50000)
                    return db.Query<Connector>($@"SELECT {cols} FROM connectors
                        WHERE part_number IN (SELECT part_number FROM ({union})) AND {string.Join(" AND ", where)}
                        LIMIT {limit}", parms);
            }
            else
            {
                var fast = $@"SELECT {cols} FROM connectors
                    WHERE part_number IN (SELECT part_number FROM ({string.Join(" UNION ALL ", b)}) LIMIT {limit * 2})
                    LIMIT {limit}";
                return db.Query<Connector>(fast, parms);
            }
            where.Add("(part_number LIKE @q OR insert_arrangement IN (@exact, @raw)" + (pfx.Count > 0 ? " OR prefix IN @pfx" : "") +
                      (digits != null ? " OR (" + molex + ")" : "") + (mil != null ? " OR part_number = @mil" : "") + ")");
        }

        var sql = $@"
            SELECT {cols}
            FROM connectors
            {(where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "")}
            LIMIT {limit}";

        return db.Query<Connector>(sql, parms);
    }

    // ── Single connector detail ────────────────────────────────────────────
    public Connector? GetConnector(string partNumber)
    {
        using var db = Open();

        var row = db.QueryFirstOrDefault<Connector>(@"
            SELECT part_number AS PartNumber, spec AS Spec, series AS Series,
                   prefix AS Prefix, connector_type AS ConnectorType,
                   shell_style AS ShellStyle, mounting_type AS MountingType,
                   insert_arrangement AS InsertArrangement,
                   contact_size AS ContactSize, contact_type AS ContactType,
                   contact_count AS ContactCount, shell_size_letter AS ShellSizeLetter,
                   shell_size_numeric AS ShellSizeNumeric, keying AS Keying,
                   class AS Class, shell_material AS ShellMaterial,
                   shell_plating AS ShellPlating, termination_type AS TerminationType,
                   environment_type AS EnvironmentType, shielding AS Shielding,
                   mating_connectors AS MatingConnectors,
                   compatible_contact_sizes AS CompatibleContactSizes,
                   notes AS Notes
            FROM connectors WHERE part_number = @pn", new { pn = partNumber });

        if (row is null) return null;

        // Mating connectors — split on ; or ,
        if (!string.IsNullOrWhiteSpace(row.MatingConnectors))
        {
            var matePNs = row.MatingConnectors
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => s.Length > 0);

            foreach (var mpn in matePNs)
            {
                var mate = db.QueryFirstOrDefault<Connector>(@"
                    SELECT part_number AS PartNumber, spec AS Spec,
                           connector_type AS ConnectorType, shell_style AS ShellStyle,
                           contact_count AS ContactCount
                    FROM connectors WHERE part_number = @mpn", new { mpn });

                row.MatingConnectorDetails.Add(
                    mate ?? new Connector { PartNumber = mpn, Notes = "not_found" });
            }
        }

        // Fixtures
        row.Fixtures = db.Query<InventoryItem>(@"
            SELECT assembly_connector AS AssemblyConnector, fixture_id AS FixtureId,
                   mating_connector AS MatingConnector, box_number AS BoxNumber,
                   box_section AS BoxSection, slot_position AS SlotPosition,
                   fixture_status AS FixtureStatus, last_verified_date AS LastVerifiedDate
            FROM fixtures WHERE assembly_connector = @pn OR mating_connector = @pn",
            new { pn = partNumber }).ToList();

        // Contact tooling by family (see ContactOptionsFor)
        row.ContactOptions = ContactOptionsFor(db, row.PartNumber, row.Spec, row.TerminationType, row.ContactSize, row.ContactType, row.CompatibleContactSizes);
        row.ContactTooling = row.ContactOptions.FirstOrDefault();
        row.ContactFamily = ContactFamilyFor(row.PartNumber, row.Spec)?.label;

        row.CommercialEquivalents = CrossReference.Equivalents(row.PartNumber)
            .Select(e => new CommercialEquivalent { PartNumber = e.Pn, Maker = e.Maker, Source = e.Source }).ToList();
            row.SeriesEquivalents = GetSeriesEquivalents(row.PartNumber);
        return row;
    }

    // Lightweight lookup (no mates/fixtures/tooling) - used by the part number decoder
    public Connector? GetConnectorBasic(string partNumber)
    {
        using var db = Open();
        return db.QueryFirstOrDefault<Connector>(@"
            SELECT part_number AS PartNumber, spec AS Spec, series AS Series, connector_type AS ConnectorType,
                   shell_style AS ShellStyle, insert_arrangement AS InsertArrangement, contact_size AS ContactSize,
                   contact_type AS ContactType, contact_count AS ContactCount, shell_size_numeric AS ShellSizeNumeric,
                   class AS Class
            FROM connectors WHERE part_number = @pn", new { pn = partNumber });
    }

    // M24308 dash-number tables for the D-sub guide: one row per PIN (class G/N shown once, with the F suffix stripped)
    public IEnumerable<dynamic> GetM24308DashTable()
    {
        using var db = Open();
        return db.Query(@"
            SELECT prefix, part_number AS pn, class AS cls, shell_size_numeric AS shell,
                   insert_arrangement AS arr, contact_count AS cnt, contact_size AS size,
                   shell_style AS style, notes
            FROM connectors
            WHERE spec = 'MIL-DTL-24308'
              AND (class IN ('D','M','H','K') OR part_number LIKE '%F')
            ORDER BY CAST(substr(prefix, 8) AS INTEGER),
                     CAST(substr(part_number, instr(part_number, '-') + 1) AS INTEGER), class").ToList();
    }

    // All rows of one spec (small commercial families) for guide pages
    public record MolexRow(string pn, string spec, string series, string? prefix, long ckts, string? mates);
    public List<MolexRow> GetMolexRows()
    {
        using var db = Open();
        return db.Query<MolexRow>(@"SELECT part_number AS pn, spec, series, prefix, contact_count AS ckts, mating_connectors AS mates
                                    FROM connectors WHERE spec IN ('Molex Mini-Fit Jr.', 'Molex MLX') ORDER BY spec, series, contact_count, part_number").ToList();
    }

    public List<dynamic> GetSpecRows(string spec)
    {
        using var db = Open();
        return db.Query(@"SELECT part_number AS pn, series, prefix, connector_type AS type, contact_count AS ckts,
                                 shell_material AS material, notes
                          FROM connectors WHERE spec = @spec ORDER BY series, contact_count, part_number",
                        new { spec }).ToList();
    }

    // ── Reference data ───────────────────────────────────────────────────────────
    public IEnumerable<dynamic> GetMilSpecs()
    {
        using var db = Open();
        return db.Query(@"SELECT spec AS spec, common_name AS commonName,
            supersedes AS supersedes, superseded_by AS supersededBy,
            description AS description, connector_types AS connectorTypes,
            contact_sizes AS contactSizes, shell_styles AS shellStyles,
            environment AS environment, typical_use AS typicalUse, notes AS notes, source AS source
            FROM milspec_reference ORDER BY spec");
    }

    public IEnumerable<dynamic> GetCrimpingTools()
    {
        using var db = Open();
        return db.Query(@"SELECT part_number AS partNumber, slash_sheet AS slashSheet,
            tool_family AS toolFamily, description AS description,
            manufacturer AS manufacturer, contact_sizes AS contactSizes,
            compatible_contacts AS compatibleContacts,
            positioner_series AS positionerSeries,
            calibration_interval AS calibrationInterval, notes AS notes
            FROM crimping_tools ORDER BY tool_family, part_number");
    }

    public IEnumerable<dynamic> GetPositioners()
    {
        using var db = Open();
        return db.Query(@"SELECT part_number AS partNumber, tool_family AS toolFamily,
            for_crimper AS forCrimper, contact_size AS contactSize,
            contact_type AS contactType, contact_pn AS contactPn,
            locator AS locator, notes AS notes
            FROM positioners ORDER BY contact_size, contact_type, part_number");
    }

    public IEnumerable<dynamic> GetInsertionTools()
    {
        using var db = Open();
        return db.Query(@"SELECT part_number AS partNumber, tool_type AS toolType,
            contact_size AS contactSize, connector_specs AS connectorSpecs,
            description AS description, notes AS notes
            FROM insertion_tools ORDER BY tool_type, contact_size, part_number");
    }

    public IEnumerable<dynamic> GetWireReference()
    {
        using var db = Open();
        return db.Query(@"SELECT spec AS spec, spec_dash AS specDash, awg AS awg, stranding AS stranding, cond_dia_min_in AS condMin, cond_dia_max_in AS condMax, resistance_ohm_per_kft AS resKft, finished_dia_in AS finDia, finished_dia_tol_in AS finTol, finished_dia_min_in AS finMin, finished_dia_max_in AS finMax, part_number AS partNumber, weight_lb_per_kft AS weightKft, temp_rating AS tempRating, insulation AS insulation, notes AS notes, source AS source FROM wire_reference ORDER BY CAST(substr(spec_dash,2) AS INTEGER), awg_sort DESC");
    }

    public IEnumerable<dynamic> GetTorqueSpecs()
    {
        using var db = Open();
        return db.Query(@"SELECT spec AS spec, shell_size AS shellSize, shell_class AS shellClass, coupling_type AS couplingType, torque_min_inlb AS torqueMinInlb, torque_max_inlb AS torqueMaxInlb, torque_min_nm AS torqueMinNm, torque_max_nm AS torqueMaxNm, notes AS notes, source AS source FROM torque_specs ORDER BY spec, id");
    }

    // ── Extended reference data ───────────────────────────────────────────────────
    public IEnumerable<dynamic> GetGlossary()
    {
        using var db = Open();
        return db.Query("SELECT term AS term, category AS category, definition AS definition, related_terms AS relatedTerms, notes AS notes FROM glossary ORDER BY term");
    }

    public IEnumerable<dynamic> GetWireContactChart()
    {
        using var db = Open();
        return db.Query("SELECT contact_size AS contactSize, awg_range AS awgRange, crimper AS crimper, positioner AS positioner, locator AS locator, contact_pin AS contactPin, contact_socket AS contactSocket, notes AS notes FROM wire_contact_chart ORDER BY awg_min");
    }

    public IEnumerable<dynamic> GetFinishCodes()
    {
        using var db = Open();
        return db.Query("SELECT spec AS spec, code AS code, applies_to AS appliesTo, material AS material, finish AS finish, temp_rating AS tempRating, environment AS environment, notes AS notes, source AS source FROM finish_codes ORDER BY spec, id");
    }

    public IEnumerable<dynamic> GetBackshells()
    {
        using var db = Open();
        return db.Query("SELECT part_number AS partNumber, slash_sheet AS slashSheet, style AS style, angle AS angle, connector_spec AS connectorSpec, shell_size AS shellSize, material AS material, plating AS plating, shielding AS shielding, notes AS notes FROM backshells ORDER BY slash_sheet");
    }

    public IEnumerable<dynamic> GetWireColors()
    {
        using var db = Open();
        return db.Query("SELECT category AS category, color AS color, color_code AS colorCode, hex_display AS hexDisplay, typical_use AS typicalUse, notes AS notes, source AS source FROM wire_colors ORDER BY sort");
    }

    public IEnumerable<dynamic> GetHeatShrink()
    {
        using var db = Open();
        return db.Query("SELECT part_number AS partNumber, sleeving_class AS sleevingClass, supplied_id_min_in AS suppliedMin, recovered_id_max_in AS recoveredMax, wall_in AS wall, wall_tol_in AS wallTol, notes AS notes, source AS source FROM heat_shrink ORDER BY id");
    }

    public IEnumerable<dynamic> GetCrimpInspection()
    {
        using var db = Open();
        return db.Query("SELECT category AS category, item AS item, requirement AS requirement, classes AS classes, clause AS clause, source AS source FROM crimp_inspection ORDER BY id");
    }

    public IEnumerable<dynamic> GetSolderStandards()
    {
        using var db = Open();
        return db.Query("SELECT category AS category, item AS item, requirement AS requirement, classes AS classes, clause AS clause, source AS source FROM solder_standards ORDER BY id");
    }

    public IEnumerable<dynamic> GetEsdReference()
    {
        using var db = Open();
        return db.Query("SELECT category AS category, item AS item, requirement AS requirement, classes AS classes, clause AS clause, source AS source FROM esd_reference ORDER BY id");
    }

    public IEnumerable<dynamic> GetHarnessStandards()
    {
        using var db = Open();
        return db.Query("SELECT category AS category, item AS item, requirement AS requirement, classes AS classes, clause AS clause, source AS source FROM harness_standards ORDER BY id");
    }

    // ── Sitemap helpers ───────────────────────────────────────────────────────────
    public int GetConnectorCount()
    {
        using var db = Open();
        return db.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM connectors WHERE spec NOT LIKE '%Cross Reference%'");
    }

    // ── QPL-38999 qualified sources (DLA Supplemental Information Sheet, 29 Oct 2026) ───────────────
    public record QualifiedSource(string Supplier, string MfrDesignation, string TestRef, string? Note);
    public const string QplSource = "DLA QPL-38999 Supplemental Information Sheet, 29 Oct 2026";
    private static List<string> Tok(string? s) => (s ?? "").Split(',', ';').Select(t => t.Trim()).Where(t => t != "").ToList();
    private static string Bare(string t) => System.Text.RegularExpressions.Regex.Replace(t, @"[\*#].*$", "").Trim();
    private static string? Mark(List<string> list, string code, string what)
    {
        var t = list.FirstOrDefault(x => Bare(x) == code);
        if (t == null) return null;
        return t.Contains("**") ? $"{what} {code}: inactive for new design for Air Force" : t.Contains('*') ? $"{what} {code}: inactive for new design" : "";
    }
    public const string Qpl50151Source = "DLA QPL-50151-29 Supplemental Information Sheet, 6 Mar 2025";
    // Class DJ PINs put a shell code and a sealing-range letter where other classes have the dash: MS3400DJ13A4P = shell 12S, insert 4
    // (MIL-DTL-5015H 6.6.3: 10S, 12S, 14S, 16S become 10, 13, 15, 17 and 10SL becomes 11)
    public static readonly System.Text.RegularExpressions.Regex Qpl50151DjPn = new(@"^(MS340\d|MS3412)(DJS?)(\d{1,2})([A-Z])(\d{1,3})([PS])([WXYZ])?$");
    private static readonly Dictionary<string, string> DjShell = new() { ["10"] = "10S", ["11"] = "10SL", ["13"] = "12S", ["15"] = "14S", ["17"] = "16S" };
    public static readonly System.Text.RegularExpressions.Regex Qpl50151Pn = new(@"^(MS310[0-8]|MS34[05]\d|MS3436|MS3507|MS25183)([A-Z]{1,3})?(\d{1,2}[A-Z]{0,2}-\d+)([PS])([WXYZ])?$");
    public const string Qpl26482Source = "DLA QPL-26482 Supplemental Information Sheet, 29 Oct 2026";
    public const string Qpl83723Source = "DLA QPL-83723 Supplemental Information Sheet, 13 Oct 2026";
    // MS3110F12-3PW (26482 Series 1 / Series 2 MS347x, MS344x) and M83723/72W0808N (83723 Series III)
    public static readonly System.Text.RegularExpressions.Regex Qpl26482Pn = new(@"^(MS31[12]\d|MS34[47]\d)([A-Z])(\d{1,2})-(\d{1,3})([PS])([WXYZ])?[A-Z]?$");
    public static readonly System.Text.RegularExpressions.Regex Qpl26482HermPn = new(@"^(MS3(?:11[34]|44[0239]|47[379]))([HN])(\d{1,2})([A-DY])(\d{1,3})([PSC])([WXYZ])?$");
    // MS3119E10-6: the thru-bulkhead adapter PIN has no contact style letter
    public static readonly System.Text.RegularExpressions.Regex Qpl26482AdapterPn = new(@"^(MS3119)([A-Z])(\d{1,2})-(\d{1,3})([WXYZ])?[A-Z]?$");
    public static readonly System.Text.RegularExpressions.Regex Qpl83723Pn = new(@"^(M83723/\d{2})([A-Z])(\d{1,2})(\d{2})([A-Z0-9])$");
    // D38999/20WB05PN is the same connector as D38999/20WB5PN: MIL-STD-1560C writes the arrangement 11-5, but both
    // spellings appear on DLA FLIS records, so both stay searchable and the padded page names the other as canonical
    public static readonly System.Text.RegularExpressions.Regex D38999Padded = new(@"^(D38999/\d\d(?:AA-|AB-|[A-Z]))([A-HJ])0(\d)([A-Z]{2})$");
    public static string? UnpaddedTwin(string pn) { var m = D38999Padded.Match(pn); return m.Success ? m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value + m.Groups[4].Value : null; }

    public static (string Name, string Source)? QplFor(string pn) =>
        System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(MS27\d{3}|D38999/|M38999/(9|10)-)") ? ("QPL-38999", QplSource) :
        Qpl50151Pn.IsMatch(pn) || Qpl50151DjPn.IsMatch(pn) ? ("QPL-50151 (AS50151 / MIL-DTL-5015)", Qpl50151Source) :
        Qpl26482Pn.IsMatch(pn) || Qpl26482HermPn.IsMatch(pn) || Qpl26482AdapterPn.IsMatch(pn) ? ("QPL-26482", Qpl26482Source) :
        Qpl83723Pn.IsMatch(pn) && (int.Parse(pn.Substring(7, 2)) >= 65 || pn.Substring(7, 2) == "37") ? ("QPL-83723", Qpl83723Source) :
        pn.StartsWith("M24308/") ? ("QPL-24308", Qpl24308Source) : null;
    public const string Qpl24308Source = "DLA QPD, QPL-24308 (published 17 Oct 2026, MIL-DTL-24308K(1)), report pulled 22 Dec 2026";

    private List<QualifiedSource> GetQualifiedSourcesSis(string sheet, string cls, string shell, string ins, string? style)
    {
        List<dynamic> rows;
        try { using var db = Open(); rows = db.Query("SELECT * FROM qpl_sis WHERE gov_sheet = @sheet ORDER BY supplier", new { sheet }).ToList(); }
        catch { return new(); }
        var res = new List<QualifiedSource>();
        foreach (var r in rows)
        {
            var classes = Tok((string?)r.classes); var styles = Tok((string?)r.styles);
            if (classes.Count > 0 && !classes.Any(c => Bare(c) == cls)) continue;
            if (style != null && styles.Count > 0 && !styles.Any(c => Bare(c) == style)) continue;
            var shells = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, List<string>>>((string)r.shells_json) ?? new();
            if (shells.Count > 0)
            {
                if (!shells.TryGetValue(shell.TrimStart('0'), out var list)) continue;
                if (!list.Any(x => int.TryParse(Bare(x), out var v) && v == int.Parse(ins))) continue;
            }
            var note = (string?)r.note;
            res.Add(new((string)r.supplier, (string)r.mfr_designation, (string)r.test_ref, string.IsNullOrEmpty(note) ? null : note));
        }
        return res;
    }

    private List<QualifiedSource> GetQualifiedSources50151(string pn)
    {
        var m = Qpl50151Pn.Match(pn);
        string sheet, cls, ins;
        if (m.Success) { sheet = m.Groups[1].Value; cls = m.Groups[2].Value; ins = m.Groups[3].Value; }
        else
        {
            m = Qpl50151DjPn.Match(pn);
            if (!m.Success) return new();
            sheet = m.Groups[1].Value; cls = m.Groups[2].Value;
            ins = (DjShell.TryGetValue(m.Groups[3].Value, out var sh) ? sh : m.Groups[3].Value) + "-" + m.Groups[5].Value;
        }
        List<dynamic> rows;
        try { using var db = Open(); rows = db.Query("SELECT * FROM qpl_50151 WHERE sheets_json LIKE @p ORDER BY supplier", new { p = $"%\"{sheet}\"%" }).ToList(); }
        catch { return new(); }
        var res = new List<QualifiedSource>();
        var seen = new HashSet<string>();
        foreach (var r in rows)
        {
            var classes = System.Text.Json.JsonSerializer.Deserialize<List<string>>((string)r.classes_json) ?? new();
            var inserts = System.Text.Json.JsonSerializer.Deserialize<List<string>>((string)r.inserts_json) ?? new();
            var mfr = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>((string)r.mfr_json) ?? new();
            var notes = System.Text.Json.JsonSerializer.Deserialize<List<string>>((string)r.notes_json) ?? new();
            if (classes.Count > 0 && !classes.Contains(cls == "" ? "-" : cls)) continue;
            var hit = inserts.FirstOrDefault(x => x.TrimEnd('*') == ins);
            if (hit == null) continue;
            var nl = new List<string>();
            int stars = hit.Length - hit.TrimEnd('*').Length;
            if (stars > 0)
            {
                var fn = notes.FirstOrDefault(n => n.StartsWith(new string('*', stars)) && !n.StartsWith(new string('*', stars + 1)));
                nl.Add(fn != null ? fn.TrimStart('*').Trim() : $"Insert {ins} is footnoted ({new string('*', stars)}) on the QPL");
            }
            nl.AddRange(notes.Where(n => n.StartsWith("(") && System.Text.RegularExpressions.Regex.IsMatch(n, $@"(?<![\d-]){System.Text.RegularExpressions.Regex.Escape(ins)}(?![\d])")).Select(n => "Test reference limited to certain inserts " + n));
            string desig = mfr.TryGetValue(sheet, out var d) ? d + "( )" : "";
            string key = (string)r.supplier + desig;
            if (!seen.Add(key)) continue;
            res.Add(new((string)r.supplier, desig, (string)r.test_refs, nl.Count > 0 ? string.Join("; ", nl) : null));
        }
        return res;
    }

    /// <summary>The SIS prints one manufacturer designation per class, e.g. "TVP00RW (Class W), TVPS00RF (Class F)".
    /// Keep only the designation(s) for the page's class; if the class has none printed, keep them all and say so.</summary>
    private static string DesignationForClass(string desig, string cls, List<string> notes)
    {
        var parts = System.Text.RegularExpressions.Regex.Split(desig ?? "", @",\s*(?![^()]*\))").Select(p => p.Trim()).Where(p => p != "").ToList();
        var tagged = parts.Select(p => (p, m: System.Text.RegularExpressions.Regex.Match(p, @"\(Class(?:es)?\s+([^)]*)\)"))).ToList();
        if (!tagged.Any(t => t.m.Success)) return desig ?? "";
        var hit = tagged.Where(t => t.m.Success && System.Text.RegularExpressions.Regex.Split(t.m.Groups[1].Value, @"[,\s]+(?:and\s+)?").Any(c => c.Trim() == cls)).Select(t => t.p).ToList();
        hit.AddRange(tagged.Where(t => !t.m.Success).Select(t => t.p)); // untagged designations apply to every class
        if (hit.Count > 0 && hit.Count < parts.Count) return string.Join(", ", hit);
        if (hit.Count == 0) notes.Add($"No designation is printed for class {cls}; the designations for this supplier's other classes are shown");
        return desig ?? "";
    }

    public List<QualifiedSource> GetQualifiedSources(string pn)
    {
        if (Qpl50151Pn.IsMatch(pn) || Qpl50151DjPn.IsMatch(pn)) return GetQualifiedSources50151(pn);
        if (pn.StartsWith("M24308/"))
        {
            try
            {
                using var db = Open();
                return db.Query("SELECT supplier, cage, mfr_pn FROM qpl_24308 WHERE gov_pn = @pn ORDER BY supplier", new { pn })
                         .Select(r => new QualifiedSource((string)r.supplier, (string)r.mfr_pn, $"CAGE {r.cage}", null)).ToList();
            }
            catch { return new(); }
        }
        var hm = Qpl26482HermPn.Match(pn);
        if (hm.Success)
        {
            // QPL-26482 hermetic listings: classes "H Terminal Type: A, B, C"; shells keyed "8" or with the termination letter ("8C")
            string hs = hm.Groups[1].Value, hc = hm.Groups[2].Value, hsh = hm.Groups[3].Value, ht = hm.Groups[4].Value, hi = hm.Groups[5].Value, hst = hm.Groups[6].Value;
            var outH = new List<QualifiedSource>();
            try
            {
                using var db = Open();
                foreach (var r in db.Query("SELECT * FROM qpl_sis WHERE gov_sheet = @hs ORDER BY supplier", new { hs }))
                {
                    var cl = (string?)r.classes ?? "";
                    var parts = cl.Split(':');
                    if (parts[0].Trim().Split(' ')[0] != hc) continue;
                    var terms = parts.Length > 1 ? parts[1].Split(',').Select(x => x.Trim()).ToList() : new List<string>();
                    var styles = Tok((string?)r.styles);
                    if (styles.Count > 0 && !styles.Any(x => Bare(x) == hst)) continue;
                    var shells = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, List<string>>>((string)r.shells_json) ?? new();
                    List<string>? lst = null;
                    if (shells.TryGetValue(hsh.TrimStart('0') + ht, out var l1)) lst = l1;
                    else if (shells.TryGetValue(hsh.TrimStart('0'), out var l2) && (terms.Count == 0 || terms.Contains(ht))) lst = l2;
                    if (lst == null || !lst.Any(x => int.TryParse(Bare(x), out var v) && v == int.Parse(hi))) continue;
                    var note = (string?)r.note;
                    outH.Add(new((string)r.supplier, (string)r.mfr_designation, (string)r.test_ref, string.IsNullOrEmpty(note) ? null : note));
                }
            }
            catch { }
            return outH;
        }
        // M38999/9 and /10 dummy stowage receptacles: the QPL lists finishes only (no shell sizes)
        var md = System.Text.RegularExpressions.Regex.Match(pn, @"^[MD]38999/(9|10)-?\d{1,2}([A-Z])$");
        if (md.Success)
        {
            var outD = new List<QualifiedSource>();
            try
            {
                using var db = Open();
                foreach (var r in db.Query("SELECT * FROM qpl_listings WHERE gov_sheet = @s ORDER BY supplier", new { s = "M38999/" + md.Groups[1].Value }))
                {
                    var fins = Tok((string?)r.finishes);
                    var x = fins.Count == 0 ? "" : Mark(fins, md.Groups[2].Value, "Finish");
                    if (x == null) continue;
                    outD.Add(new((string)r.supplier, (string)r.mfr_designation, (string)r.test_ref, x == "" ? null : x));
                }
            }
            catch { }
            return outD;
        }
        var mq = Qpl26482Pn.Match(pn);
        if (mq.Success) return GetQualifiedSourcesSis(mq.Groups[1].Value, mq.Groups[2].Value, mq.Groups[3].Value, mq.Groups[4].Value, mq.Groups[5].Value);
        mq = Qpl26482AdapterPn.Match(pn);
        if (mq.Success) return GetQualifiedSourcesSis(mq.Groups[1].Value, mq.Groups[2].Value, mq.Groups[3].Value, mq.Groups[4].Value, null);
        mq = Qpl83723Pn.Match(pn);
        if (mq.Success) return GetQualifiedSourcesSis(mq.Groups[1].Value, mq.Groups[2].Value, mq.Groups[3].Value, mq.Groups[4].Value, null);
        string sheet, cls, shellKey, ins, ct; string? fin = null;
        var m = System.Text.RegularExpressions.Regex.Match(pn, @"^(MS27\d{3})([A-Z])(\d{1,2})([A-Z])(\d{1,3})([A-Z])[A-D]?$");
        if (m.Success) { sheet = m.Groups[1].Value; cls = m.Groups[2].Value; shellKey = m.Groups[3].Value; fin = m.Groups[4].Value; ins = m.Groups[5].Value; ct = m.Groups[6].Value; }
        else
        {
            // MIL-DTL-38999N 1.3b: two-letter classes AA and AB take a trailing hyphen, e.g. D38999/20AA-J35PN
            m = System.Text.RegularExpressions.Regex.Match(pn, @"^(D38999/\d{2})(AA-|AB-|[A-Z])([A-HJ])(\d{1,3})([A-Z])[A-Z]$");
            if (!m.Success) return new();
            sheet = m.Groups[1].Value; cls = m.Groups[2].Value.TrimEnd('-'); shellKey = m.Groups[3].Value; ins = m.Groups[4].Value; ct = m.Groups[5].Value;
        }
        List<dynamic> rows;
        try { using var db = Open(); rows = db.Query("SELECT * FROM qpl_listings WHERE gov_sheet = @sheet ORDER BY supplier", new { sheet }).ToList(); }
        catch { return new(); }
        var res = new List<QualifiedSource>();
        foreach (var r in rows)
        {
            var notes = new List<string>();
            var classes = Tok((string?)r.classes); var fins = Tok((string?)r.finishes); var styles = Tok((string?)r.styles);
            if (classes.Count > 0) { var x = Mark(classes, cls, "Class"); if (x == null) continue; if (x != "") notes.Add(x); }
            if (fin != null && fins.Count > 0) { var x = Mark(fins, fin, "Finish"); if (x == null) continue; if (x != "") notes.Add(x); }
            if (styles.Count > 0) { var x = Mark(styles, ct, "Contact style"); if (x == null) continue; if (x != "") notes.Add(x); }
            var insMap = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, List<string>>>((string)r.inserts_json) ?? new();
            if (insMap.Count > 0)
            {
                if (!insMap.TryGetValue(shellKey, out var list)) continue;
                var t = list.FirstOrDefault(x => int.TryParse(Bare(x).Split(' ')[0], out var v) && v == int.Parse(ins));
                if (t == null) continue;
                if (t.Contains("Not valid")) notes.Add(t[(t.IndexOf('(') + 1)..].TrimEnd(')'));
                else if (t.Contains('*')) notes.Add($"Insert {ins}: inactive for new design");
            }
            if (!string.IsNullOrEmpty((string?)r.note)) notes.Add((string)r.note);
            res.Add(new((string)r.supplier, DesignationForClass((string)r.mfr_designation, cls, notes), (string)r.test_ref, notes.Count > 0 ? string.Join("; ", notes) : null));
        }
        return res;
    }

    public List<dynamic> GetM85049Sheets()
    {
        try { using var db = Open(); return db.Query("SELECT * FROM m85049_sheets ORDER BY slash").ToList(); } catch { return new(); }
    }

    /// <summary>Backshell slash sheets that fit a connector, by Glenair's connector designator (A, C, D, F, H) or a fixed list.</summary>
    public List<dynamic> GetBackshellsFor(string pn, string? spec, string? series)
    {
        string? code = null; int[]? list = null;
        if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^D38999/[24]\d")) code = "H";
        else if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS27(46[6-8]|47[2-4]|484|49[6-9]|50[058]|513|656)")) code = "F";
        else if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(MS34[5-7]\d|M83723/)")) code = "A";
        else if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS31[12]\d")) code = "D";
        else if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(MS9055[5-8]|MS1734)")) code = "C";
        else if (System.Text.RegularExpressions.Regex.IsMatch(pn, @"^MS310[0-8]")) list = new[] { 1, 2, 41, 42 };
        else if (pn.StartsWith("M24308/")) list = new[] { 48, 50 };
        if (code == null && list == null) return new();
        try
        {
            using var db = Open();
            return code != null ? db.Query("SELECT * FROM m85049_sheets WHERE interface_code = @code ORDER BY slash", new { code }).ToList()
                                : db.Query("SELECT * FROM m85049_sheets WHERE slash IN @list ORDER BY slash", new { list }).ToList();
        }
        catch { return new(); }
    }

    private static Dictionary<string, dynamic>? _m22520ByDmc;
    public List<dynamic> GetM22520Tools()
    {
        try { using var db = Open(); return db.Query("SELECT * FROM m22520_tools").ToList(); } catch { return new(); }
    }
    // ── Connector prefix guide (Connector Microtooling Systems, 2004) - suggestions for unrecognised / obsolete part numbers ──
    public const string PrefixGuideSource = "Connector Microtooling Systems, \"Connector Reference Guide by Part Number Prefix\" (2004)";
    public record PrefixGuideRow(long id, string prefix, string spec, string series, string source, long page, string regex, long literal_len, string? note);
    private static List<(PrefixGuideRow Row, System.Text.RegularExpressions.Regex[] Rx)>? _prefixGuide;
    public class SourceStats
    {
        public long Transcribed { get; set; } public long RuleBuilt { get; set; } public long CrossRef { get; set; } public long Commercial { get; set; }
        public long Contacts { get; set; } public long Superseded { get; set; } public long MakerEquivalents { get; set; } public long NsnParts { get; set; } public long QplRows { get; set; }
    }
    private static SourceStats? _sourceStats;
    /// <summary>Record counts by kind of evidence, for the /sources page. Cached: the database only changes on deploy.</summary>
    public SourceStats GetSourceStats()
    {
        if (_sourceStats != null) return _sourceStats;
        using var db = Open();
        long Q(string sql) { try { return db.ExecuteScalar<long>(sql); } catch { return 0; } }
        var st = new SourceStats
        {
            RuleBuilt = Q("SELECT COUNT(*) FROM connectors WHERE verified_source LIKE 'Rule-built%'"),
            CrossRef = Q("SELECT COUNT(*) FROM connectors WHERE verified_source LIKE 'Airborn%'"),
            Commercial = Q("SELECT COUNT(*) FROM connectors WHERE verified_source LIKE '%commercial%' AND verified_source NOT LIKE 'Rule-built%'"),
            Contacts = Q("SELECT COUNT(*) FROM contacts"),
            Superseded = Q("SELECT COUNT(*) FROM contact_equivalents WHERE maker = 'Superseded number'"),
            MakerEquivalents = Q("SELECT COUNT(*) FROM contact_equivalents WHERE maker <> 'Superseded number'"),
            NsnParts = Q("SELECT COUNT(DISTINCT pn) FROM flis_pn_nsn"),
            QplRows = Q("SELECT (SELECT COUNT(*) FROM qpd_listings) + (SELECT COUNT(*) FROM qpl_sis) + (SELECT COUNT(*) FROM qpl_24308)"),
        };
        st.Transcribed = Q("SELECT COUNT(*) FROM connectors") - st.RuleBuilt - st.CrossRef - st.Commercial;
        return _sourceStats = st;
    }

    public List<PrefixGuideRow> GetPrefixGuide()
    {
        try { using var db = Open(); return db.Query<PrefixGuideRow>("SELECT * FROM prefix_guide ORDER BY id").ToList(); } catch { return new(); }
    }
    /// <summary>Guide rows whose prefix matches the start of a part number, longest prefix first. Single-character prefixes only when nothing longer matches.</summary>
    public List<PrefixGuideRow> MatchPrefixGuide(string pn)
    {
        _prefixGuide ??= GetPrefixGuide().Select(r => (r, System.Text.Json.JsonSerializer.Deserialize<string[]>(r.regex)!
                              .Select(x => new System.Text.RegularExpressions.Regex(x, System.Text.RegularExpressions.RegexOptions.Compiled)).ToArray())).ToList();
        var u = System.Text.RegularExpressions.Regex.Replace(pn.Trim().ToUpperInvariant(), @"\s+", "");
        if (u.Length < 2) return new();
        var hits = _prefixGuide.Where(g => g.Rx.Any(x => x.IsMatch(u))).Select(g => g.Row).OrderByDescending(r => r.literal_len).ToList();
        if (hits.Count == 0) return hits;
        var best = hits[0].literal_len;
        return hits.Where(r => r.literal_len >= Math.Min(best, 3)).Take(12).ToList();
    }

    public const string FlisSource = "DLA PUB LOG FLIS data (FOIA Electronic Reading Room), November 2026";
    public class NsnRow { public string Nsn { get; set; } = ""; public string Item { get; set; } = ""; }
    public class NsnRef { public string Ref { get; set; } = ""; public string Cage { get; set; } = ""; public string? Name { get; set; } }
    /// <summary>NSNs DLA FLIS files against an exact military part number (connectors, contacts, backshells, D-sub hardware, M22520/M81969 tools).</summary>
    public List<NsnRow> GetNsns(string pn)
    {
        try
        {
            using var db = Open();
            var a = db.Query<NsnRow>("SELECT nsn AS Nsn, CAST(MIN(item_name) AS TEXT) AS Item FROM flis_pn_nsn WHERE pn = @pn OR pn_key = @key GROUP BY nsn ORDER BY MIN(id)", new { pn, key = System.Text.RegularExpressions.Regex.IsMatch(pn, @"^(MS\d|D38999/|M83723/)") ? System.Text.RegularExpressions.Regex.Replace(pn.ToUpperInvariant(), "[^A-Z0-9/]", "") : "~" }).ToList();
            if (a.Count == 0) a = db.Query<NsnRow>("SELECT nsn AS Nsn, CAST(MIN(item_name) AS TEXT) AS Item FROM flis_nsn WHERE mil_pn = @pn GROUP BY nsn ORDER BY MIN(id)", new { pn }).ToList();
            return a;
        }
        catch (Exception ex) { Console.Error.WriteLine("GetNsns failed: " + ex.Message); return new(); }
    }
    public List<NsnRef> GetNsnRefs(string nsn)
    {
        try
        {
            using var db = Open();
            return db.Query<NsnRef>(@"SELECT r.ref AS Ref, r.cage AS Cage, n.name AS Name FROM flis_contact_refs r LEFT JOIN cage_names n ON n.cage = r.cage
                                      WHERE r.nsn = @nsn ORDER BY r.id", new { nsn }).ToList();
        }
        catch { return new(); }
    }

    public List<dynamic> GetFlisNsn()
    {
        try { using var db = Open(); return db.Query("SELECT * FROM flis_nsn ORDER BY id").ToList(); } catch { return new(); }
    }
    public List<dynamic> GetFlisDocNsn()
    {
        try { using var db = Open(); return db.Query("SELECT * FROM flis_doc_nsn ORDER BY doc, id").ToList(); } catch { return new(); }
    }

    public List<dynamic> GetAstroTools()
    {
        try { using var db = Open(); return db.Query("SELECT * FROM astro_tools ORDER BY mil_pn, astro_pn").ToList(); } catch { return new(); }
    }
    public List<dynamic> GetM81969Tools(string? milPn = null)
    {
        try
        {
            using var db = Open();
            return milPn == null ? db.Query("SELECT * FROM m81969_tools ORDER BY id").ToList()
                                 : db.Query("SELECT * FROM m81969_tools WHERE mil_pn = @milPn ORDER BY id", new { milPn }).ToList();
        }
        catch { return new(); }
    }
    public dynamic? GetM22520Tool(string milPn)
    {
        try { using var db = Open(); return db.QueryFirstOrDefault("SELECT * FROM m22520_tools WHERE mil_pn = @milPn", new { milPn }); } catch { return null; }
    }
    /// <summary>DMC part number (TH1A, K13-1 ...) -> M22520 row, cached.</summary>
    public Dictionary<string, dynamic> M22520ByDmc()
    {
        if (_m22520ByDmc != null) return _m22520ByDmc;
        var d = new Dictionary<string, dynamic>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in GetM22520Tools()) d.TryAdd((string)t.dmc_pn, t);
        return _m22520ByDmc = d;
    }

    public List<dynamic> GetM85049Makers(int? slash = null)
    {
        try
        {
            using var db = Open();
            return slash == null ? db.Query("SELECT * FROM m85049_makers ORDER BY slash").ToList()
                                 : db.Query("SELECT * FROM m85049_makers WHERE slash = @slash", new { slash }).ToList();
        }
        catch { return new(); }
    }

    public List<dynamic> GetQpl85049(int? sheet = null)
    {
        try
        {
            using var db = Open();
            return sheet == null ? db.Query("SELECT * FROM qpl_85049 ORDER BY sheet, supplier").ToList()
                                 : db.Query("SELECT * FROM qpl_85049 WHERE sheet = @sheet ORDER BY supplier", new { sheet }).ToList();
        }
        catch { return new(); }
    }

    public string? GetM85049Format(int slash)
    {
        try { using var db = Open(); return db.QueryFirstOrDefault<string>("SELECT spec_json FROM m85049_formats WHERE slash = @slash", new { slash }); } catch { return null; }
    }

    public dynamic? GetM85049Sheet(int slash)
    {
        try { using var db = Open(); return db.QueryFirstOrDefault("SELECT * FROM m85049_sheets WHERE slash = @slash", new { slash }); } catch { return null; }
    }

    public IEnumerable<string> GetContactPartNumbers()
    {
        using var db = Open();
        return db.Query<string>("SELECT part_number FROM contacts ORDER BY part_number").ToList();
    }

    public int CountConnectorsForContact(string size, string type)
    {
        using var db = Open();
        return db.ExecuteScalar<int>("SELECT COUNT(*) FROM connectors WHERE contact_size = @size AND contact_type = @type", new { size, type });
    }

    public IEnumerable<string> GetPartNumbersForSitemap(int offset, int limit)
    {
        using var db = Open();
        return db.Query<string>(
            "SELECT part_number FROM connectors WHERE spec NOT LIKE '%Cross Reference%' ORDER BY part_number LIMIT @limit OFFSET @offset",
            new { limit, offset });
    }

    // ── Server-rendered connector page ───────────────────────────────────────────
    public dynamic? GetConnectorDetail(string partNumber)
    {
        using var db = Open();
        var connector = db.QueryFirstOrDefault(@"
            SELECT part_number AS partNumber, spec AS spec, series AS series,
                   prefix AS prefix, connector_type AS connectorType,
                   shell_style AS shellStyle, mounting_type AS mountingType,
                   insert_arrangement AS insertArrangement,
                   contact_size AS contactSize, contact_type AS contactType,
                   contact_count AS contactCount,
                   shell_size_letter AS shellSizeLetter,
                   shell_size_numeric AS shellSizeNumeric,
                   keying AS keying, class AS shellClass, verified_source AS source,
                   shell_material AS shellMaterial, shell_plating AS shellPlating,
                   termination_type AS terminationType,
                   environment_type AS environmentType,
                   shielding AS shielding,
                   mating_connectors AS matingConnectors,
                   compatible_contact_sizes AS compatibleContactSizes,
                   notes AS notes
            FROM connectors
            WHERE UPPER(part_number) = UPPER(@pn)",
            new { pn = partNumber });

        if (connector is null) return null;

        // Get mating connectors
        var matingPNs = ((string?)connector.matingConnectors ?? "")
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .Take(10)
            .ToList();

        List<dynamic> mates;
        if (matingPNs.Count > 0)
        {
            var inClause = string.Join(",", matingPNs.Select((_, i) => $"@p{i}"));
            var parms = new System.Dynamic.ExpandoObject() as IDictionary<string, object>;
            for (int i = 0; i < matingPNs.Count; i++)
                parms[$"p{i}"] = matingPNs[i].ToUpper();
            mates = db.Query<dynamic>($@"SELECT part_number AS partNumber, spec AS spec,
                         connector_type AS connectorType, shell_style AS shellStyle
                         FROM connectors
                         WHERE UPPER(part_number) IN ({inClause})
                         LIMIT 10", parms).ToList();
        }
        else
        {
            mates = new List<dynamic>();
        }

        // Contact tooling by family (see ContactOptionsFor)
        var toolingOptions = ContactOptionsFor(db, (string)connector.partNumber, (string?)connector.spec, (string?)connector.terminationType,
            (string?)connector.contactSize, (string?)connector.contactType, (string?)connector.compatibleContactSizes);
        dynamic? tooling = toolingOptions.FirstOrDefault();
        var toolingFamily = ContactFamilyFor((string)connector.partNumber, (string?)connector.spec)?.label;

        var equivalents = CrossReference.Equivalents((string)connector.partNumber);
        var seriesEquivalents = GetSeriesEquivalents((string)connector.partNumber);
        return new { connector, mates, tooling, toolingOptions, toolingFamily, equivalents, seriesEquivalents };
    }

    // ── Contacts ─────────────────────────────────────────────────────────────────
    // Contacts and tooling by connector family. Each family takes the contacts its own specification names
    // (e.g. MIL-DTL-5015H 3.4.1.2: front release AS39029/44 and /45, rear release /29 and /30); the size|type
    // defaults in contacts_tools are MIL-DTL-38999 contacts and are used for 38999 only.
    public static (string label, string[] sheets)? ContactFamilyFor(string pn, string? spec)
    {
        bool M(string rx) => System.Text.RegularExpressions.Regex.IsMatch(pn, rx);
        if (M(@"^MS340\d")) return ("MIL-DTL-5015 series II front release: SAE-AS39029/44 pins, /45 sockets (MIL-DTL-5015H 3.4.1.2)", new[] { "/44", "/45" });
        if (M(@"^MS345\d")) return ("MIL-DTL-5015 series III rear release: SAE-AS39029/29 pins, /30 sockets (MIL-DTL-5015H 3.4.1.2)", new[] { "/29", "/30" });
        if (M(@"^MS347\d")) return ("MIL-DTL-26482 series 2: SAE-AS39029/4 pins, /5 sockets; shielded /7, /8; thermocouple /9, /10; shielded solder size 12 /74, /73 (MIL-DTL-83723H 2.2.1 sheet titles)", new[] { "/4", "/5", "/7", "/8", "/9", "/10", "/73", "/74" });
        if (M(@"^MS312\d")) return ("MIL-DTL-26482 series 1 crimp: SAE-AS39029/31 and /32", new[] { "/31", "/32" });
        if (M(@"^M83723/(17|18|19|20|21|22|23|24|52|53)")) return ("MIL-DTL-83723 series II: SAE-AS39029/29 pins, /30 sockets (MIL-DTL-83723H 2.2.1)", new[] { "/29", "/30" });
        if (M(@"^M83723/")) return ("MIL-DTL-83723 series III: SAE-AS39029/4 pins, /5 sockets; shielded /7, /8; thermocouple /9, /10; shielded solder size 12 /74, /73 (MIL-DTL-83723H 3.4.5)", new[] { "/4", "/5", "/7", "/8", "/9", "/10", "/73", "/74" });
        if (spec == "AS95234") return ("SAE-AS95234: SAE-AS39029/123 and /124", new[] { "/123", "/124" });
        if (spec == "MIL-DTL-22992") return ("MIL-DTL-22992: SAE-AS39029/48 and /49", new[] { "/48", "/49" });
        if (spec == "MIL-DTL-26500") return ("MIL-DTL-26500: SAE-AS39029/31 and /32", new[] { "/31", "/32" });
        if (spec == "MIL-DTL-38999") return ("MIL-DTL-38999: SAE-AS39029/56, /57, /58 (MIL-DTL-38999N table XXI); size 8 twinax or coax by arrangement: /90-/91, /113-/114, /59-/60 (table IV note 3/)", Array.Empty<string>());
        return null;
    }

    public static List<ContactTooling> ContactOptionsFor(SqliteConnection db, string pn, string? spec, string? termination,
                                                       string? contactSize, string? contactType, string? compat)
    {
        var list = new List<ContactTooling>();
        if (!(termination ?? "").Contains("Crimp", StringComparison.OrdinalIgnoreCase)) return list;
        const string cols = @"part_number AS ContactPartNumber, contact_size AS ContactSize, gender AS ContactType,
                   wire_gauge_range AS WireGaugeRange, strip_length_min AS StripLengthMin, strip_length_max AS StripLengthMax,
                   default_strip_length AS DefaultStripLength, crimper_tool AS CrimperTool, positioner AS Positioner, locator AS Locator,
                   inserter_tool AS InserterTool, extractor_tool AS ExtractorTool, tool_family AS ToolFamily, notes AS Notes";
        if ((compat ?? "").StartsWith("M39029/"))
        {
            var one = db.QueryFirstOrDefault<ContactTooling>($"SELECT {cols} FROM contacts WHERE part_number = @pn", new { pn = compat });
            if (one != null) { list.Add(one); return list; }
        }
        if (string.IsNullOrWhiteSpace(contactSize) || string.IsNullOrWhiteSpace(contactType)) return list;
        var sizes = contactSize.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        var gender = contactType == "P" ? "Pin" : contactType == "S" ? "Socket" : null;
        var fam = ContactFamilyFor(pn, spec);
        if (fam == null || gender == null) return list;
        if (fam.Value.sheets.Length == 0)
        {
            foreach (var sz in sizes)
            {
                if (sz == "8")
                {
                    // MIL-DTL-38999N w/Amd 2 table IV note 3/: the size 8 contact depends on the insert arrangement
                    var ar = db.QueryFirstOrDefault<(string? shell, string? arr)>("SELECT shell_size_numeric, insert_arrangement FROM connectors WHERE part_number = @pn", new { pn });
                    string key8 = $"{ar.shell}-{(ar.arr ?? "").TrimStart('0')}";
                    string? sheet8 = key8 switch
                    {
                        "17-2" or "19-18" or "21-75" or "25-7" or "25-8" or "25-20" or "25-90" => contactType == "P" ? "/90" : "/91",
                        "17-3" or "19-19" or "21-76" or "25-9" or "25-10" or "25-21" or "25-91" => contactType == "P" ? "/113" : "/114",
                        "25-46" or "25-47" => contactType == "P" ? "/60" : "/59",
                        _ => null
                    };
                    if (sheet8 != null)
                    {
                        var c8 = db.Query<ContactTooling>($"SELECT {cols} FROM contacts WHERE slash_sheet = @s AND contact_size = '8' ORDER BY part_number", new { s = sheet8 }).ToList();
                        foreach (var c in c8)
                        {
                            c.Notes = $"Size 8 {(sheet8 is "/59" or "/60" ? "coax" : "twinax")} contact for arrangement {key8} (MIL-DTL-38999N table IV note 3/)"
                                      + (string.IsNullOrEmpty(c.Notes) ? "" : "; " + c.Notes);
                            list.Add(c);
                        }
                    }
                    continue;
                }
                if (sz == "22")
                {
                    // plain size 22 (inactive arrangements such as 25-2): power contacts per table XXI, /58 pins and /56 sockets
                    list.AddRange(db.Query<ContactTooling>($"SELECT {cols} FROM contacts WHERE slash_sheet = @s AND contact_size = '22' ORDER BY part_number", new { s = contactType == "P" ? "/58" : "/56" }));
                    continue;
                }
                var t = db.QueryFirstOrDefault<ContactTooling>(@"SELECT mapping_key AS MappingKey, contact_part_number AS ContactPartNumber,
                       contact_size AS ContactSize, contact_type AS ContactType, wire_gauge_range AS WireGaugeRange,
                       strip_length_min AS StripLengthMin, strip_length_max AS StripLengthMax, default_strip_length AS DefaultStripLength,
                       crimper_tool AS CrimperTool, positioner AS Positioner, locator AS Locator, inserter_tool AS InserterTool,
                       extractor_tool AS ExtractorTool, tool_family AS ToolFamily, notes AS Notes
                       FROM contacts_tools WHERE mapping_key = @key AND contact_part_number IS NOT NULL", new { key = $"{sz}|{contactType}" });
                if (t != null) list.Add(t);
            }
            return list;
        }
        var rows = db.Query<ContactTooling>($@"SELECT {cols} FROM contacts WHERE gender = @g AND contact_size IN @sizes AND slash_sheet IN @sheets
                   ORDER BY CASE contact_size WHEN '0' THEN 0 WHEN '4' THEN 1 WHEN '8' THEN 2 WHEN '10' THEN 3 WHEN '12' THEN 4 WHEN '16' THEN 5 WHEN '20' THEN 6 ELSE 7 END, part_number",
                   new { g = gender, sizes, sheets = fam.Value.sheets }).ToList();
        // one row per size / wire range / tool set; variant part numbers that share the tooling are listed together
        string Kind(string p) { var m = System.Text.RegularExpressions.Regex.Match(p ?? "", @"/(\d+)-"); return m.Success ? m.Groups[1].Value switch { "7" or "8" => "Shielded", "9" or "10" => "Thermocouple", "73" or "74" => "Shielded, solder", _ => "" } : ""; }
        list = rows.GroupBy(r => (Kind(r.ContactPartNumber), r.ContactSize, r.WireGaugeRange, r.CrimperTool, r.Positioner, r.InserterTool, r.ExtractorTool))
                   .Select(g => { var f = g.First(); f.ContactPartNumber = string.Join(", ", g.Select(x => x.ContactPartNumber)); var k = g.Key.Item1; if (k != "") f.Notes = k + " contact" + (string.IsNullOrEmpty(f.Notes) ? "" : "; " + f.Notes); return f; })
                   .OrderBy(x => Kind(x.ContactPartNumber) == "" ? 0 : 1).ToList();
        return list;
    }

    public IEnumerable<dynamic> GetAllContacts()
    {
        using var db = Open();
        return db.Query(@"
            SELECT c.*,
                   (SELECT COUNT(*) FROM connectors cn
                    WHERE cn.contact_size = c.contact_size
                    AND cn.contact_type = c.contact_type) AS connector_count,
                   (SELECT group_concat(e.maker_pn, ' ') FROM contact_equivalents e WHERE e.mil_pn = c.part_number) AS alt_pns
            FROM contacts c
            ORDER BY c.contact_size, c.gender");
    }

    public class ContactHit
    {
        public string PartNumber { get; set; } = ""; public string? Size { get; set; } public string? Gender { get; set; }
        public string? WireRange { get; set; } public string? Crimper { get; set; } public string? MatchedVia { get; set; } public string? Maker { get; set; }
        public string Url => ConnectorDB.Pages.ContactPageModel.Url(PartNumber);
    }
    /// <summary>Contacts whose part number, superseded number or maker equivalent contains the query (homepage search).</summary>
    public List<ContactHit> SearchContacts(string q)
    {
        var k = new string((q ?? "").ToUpperInvariant().Where(ch => !char.IsWhiteSpace(ch)).ToArray());
        if (k.Length < 3 || !k.Any(char.IsLetter) && k.Length < 5) return new();
        using var db = Open();
        var direct = db.Query<ContactHit>(@"SELECT part_number AS PartNumber, contact_size AS Size, gender AS Gender, wire_gauge_range AS WireRange, crimper_tool AS Crimper
            FROM contacts WHERE UPPER(REPLACE(part_number,' ','')) LIKE '%' || @k || '%' ORDER BY part_number LIMIT 60", new { k }).ToList();
        var via = db.Query<ContactHit>(@"SELECT c.part_number AS PartNumber, c.contact_size AS Size, c.gender AS Gender, c.wire_gauge_range AS WireRange, c.crimper_tool AS Crimper,
                   e.maker_pn AS MatchedVia, e.maker AS Maker
            FROM contact_equivalents e JOIN contacts c ON c.part_number = e.mil_pn
            WHERE UPPER(REPLACE(e.maker_pn,' ','')) LIKE '%' || @k || '%' ORDER BY e.maker = 'Superseded number' DESC, e.maker_pn LIMIT 60", new { k }).ToList();
        var seen = new HashSet<string>(direct.Select(d => d.PartNumber));
        // an exact match on the typed number goes first
        var all = direct.Concat(via.Where(v => seen.Add(v.PartNumber))).ToList();
        return all.OrderByDescending(h => string.Equals(h.PartNumber.Replace(" ", ""), k, StringComparison.OrdinalIgnoreCase)
                                       || string.Equals((h.MatchedVia ?? "").Replace(" ", ""), k, StringComparison.OrdinalIgnoreCase)).Take(60).ToList();
    }

    public IEnumerable<dynamic> GetContactsForSpec(string specFragment)
    {
        using var db = Open();
        return db.Query(@"
            SELECT * FROM contacts
            WHERE compatible_specs LIKE '%' || @spec || '%'
            ORDER BY CASE contact_size WHEN '8' THEN 1 WHEN '10' THEN 2 WHEN '12' THEN 3
                     WHEN '16' THEN 4 WHEN '20' THEN 5 ELSE 6 END,
                     contact_size, gender, part_number",
            new { spec = specFragment }).ToList();
    }

    public (string Mil, string Maker, string Source)? FindContactByMakerPn(string pn)
    {
        try
        {
            using var db = Open();
            var u = pn.Trim().ToUpperInvariant();
            // TE DEUTSCH: a trailing L = localized gold; the same contact with full plating drops the L
            var r = db.QueryFirstOrDefault("SELECT mil_pn, maker, source FROM contact_equivalents WHERE UPPER(maker_pn) IN (@a, @b, @c) ORDER BY UPPER(maker_pn) = @a DESC",
                                           new { a = u, b = u + "L", c = u.EndsWith("L") ? u[..^1] : u });
            if (r != null) return ((string)r.mil_pn, (string)r.maker, (string)r.source);
            // QPL-39029 manufacturer part numbers (matched ignoring spaces, dashes and dots)
            var key = System.Text.RegularExpressions.Regex.Replace(u, "[^A-Z0-9]", "");
            if (key.Length < 5) return null;
            var q = db.QueryFirstOrDefault(@"SELECT q.mil_pn, q.supplier FROM qpl_39029_pns q JOIN contacts c ON c.part_number = q.mil_pn
                                             WHERE q.maker_key IN (@k, @kl, @kn) ORDER BY q.maker_key = @k DESC",
                                           new { k = key, kl = key + "L", kn = key.EndsWith("L") ? key[..^1] : key });
            return q == null ? null : ((string)q.mil_pn, (string)q.supplier, Qpl39029Source);
        }
        catch { return null; }
    }

    public const string Qpl39029Source = "QPL-39029-41 Supplemental Information Sheet, 15 May 2024";
    public const string QpdSource = "DLA QPD report \"QPL to Manufacturer Designation\", pulled 22 Dec 2026";
    /// <summary>Rows from the QPD 'QPL to Manufacturer Designation' report (QPL-AS22520, QPL-AS81969, QPL-AS39029).</summary>
    public List<dynamic> GetQpdListings(string qpl, string? gov = null)
    {
        try
        {
            using var db = Open();
            return gov == null ? db.Query("SELECT * FROM qpd_listings WHERE qpl = @qpl ORDER BY gov_pn, supplier, mfr_pn", new { qpl }).ToList()
                               : db.Query("SELECT * FROM qpd_listings WHERE qpl = @qpl AND gov_pn = @gov ORDER BY supplier, mfr_pn", new { qpl, gov }).ToList();
        }
        catch { return new(); }
    }
    public static string QpdMaker(dynamic r) => string.IsNullOrEmpty((string?)r.supplier) ? $"CAGE {r.cage}" : $"{r.supplier}";
    /// <summary>Maker part number key: letters and digits only, leading zeros dropped from each segment (21-033651-011 = 21-33651-11).</summary>
    public static string PnKey(string? s) => string.Concat(System.Text.RegularExpressions.Regex.Split((s ?? "").ToUpperInvariant(), "[^A-Z0-9]+").Select(t => t.TrimStart('0')));
    public record ContactQplSource(string Supplier, List<string> PartNumbers, string TestRef, string? Note);
    public List<ContactQplSource> GetContactQplSources(string milPn)
    {
        try
        {
            using var db = Open();
            var pdf = db.Query("SELECT * FROM qpl_39029_pns WHERE mil_pn = @milPn ORDER BY supplier, id", new { milPn })
                     .GroupBy(r => ((string)r.supplier, (string)r.test_ref))
                     .Select(g => new ContactQplSource(g.Key.Item1, g.Select(r => (string)r.maker_pn).ToList(), g.Key.Item2,
                                  string.Join(" ", g.Select(r => (string?)r.note).Where(n => !string.IsNullOrEmpty(n)).Distinct()) is { Length: > 0 } n ? n : null))
                     .ToList();
            // Cross-check against the current QPD listing (complete for all QPL-AS39029 makers as of 22 Dec 2026)
            bool haveQpd;
            try { haveQpd = db.ExecuteScalar<int>("SELECT COUNT(*) FROM qpd_listings WHERE qpl = 'QPL-AS39029'") > 0; } catch { haveQpd = false; }
            if (!haveQpd) return pdf;
            var qpd = GetQpdListings("QPL-AS39029", milPn);
            var qkeys = qpd.Select(r => PnKey((string)r.mfr_pn)).ToHashSet();
            var pkeys = pdf.SelectMany(p => p.PartNumbers).Select(PnKey).ToHashSet();
            var res = pdf.Select(p => p.PartNumbers.Any(x => qkeys.Contains(PnKey(x))) ? p
                         : p with { Note = (p.Note == null ? "" : p.Note + " ") + "Not in the current QPD listing (22 Dec 2026)." }).ToList();
            res.AddRange(qpd.Where(r => !pkeys.Contains(PnKey((string)r.mfr_pn)))
                            .GroupBy(r => (string)QpdMaker(r))
                            .Select(g => new ContactQplSource(g.Key, g.Select(r => (string)r.mfr_pn).ToList(), "QPD",
                                         "In the QPD (22 Dec 2026); not on QPL-39029-41 (May 2024).")));
            return res;
        }
        catch { return new(); }
    }
    public bool IsQpl39029NoSource(string milPn)
    {
        var m = System.Text.RegularExpressions.Regex.Match(milPn, @"^M39029/(\d+)-");
        if (!m.Success) return false;
        try { using var db = Open(); return db.ExecuteScalar<int>("SELECT COUNT(*) FROM qpl_39029_noqs WHERE sheet = @s", new { s = int.Parse(m.Groups[1].Value) }) > 0; }
        catch { return false; }
    }

    public List<dynamic> GetContactEquivalents(string milPn)
    {
        try
        {
            using var db = Open();
            return db.Query("SELECT maker AS Maker, maker_pn AS PartNumber, source AS Source FROM contact_equivalents WHERE mil_pn = @pn ORDER BY maker",
                            new { pn = milPn }).ToList();
        }
        catch { return new(); }
    }

    /// <summary>Same connector TYPE from other makers (shell style level), from series_equivalents.</summary>
    public List<SeriesEquivalent> GetSeriesEquivalents(string pn)
    {
        try
        {
            using var db = Open();
            return db.Query<SeriesEquivalent>(@"SELECT maker AS Maker, group_concat(maker_series, ', ') AS Series, max(source) AS Source
                FROM series_equivalents WHERE @pn LIKE mil_prefix || '%' GROUP BY maker ORDER BY maker = 'Milnec', maker", new { pn }).ToList();
        }
        catch { return new(); }
    }

    public List<dynamic> GetContactToolingRefs(string milPn)
    {
        try
        {
            using var db = Open();
            return db.Query("SELECT * FROM contact_tooling_refs WHERE mil_pn = @pn ORDER BY source, section", new { pn = milPn }).ToList();
        }
        catch { return new(); }
    }

    public dynamic? GetContact(string partNumber)
    {
        using var db = Open();
        var contact = db.QueryFirstOrDefault(@"
            SELECT * FROM contacts WHERE part_number = @pn",
            new { pn = partNumber });
        object? fromMaker = null;
        if (contact is null)
        {
            var u = partNumber.Trim().ToUpperInvariant();
            if (u.StartsWith("AS39029/")) u = "M" + u[2..];
            var mk = FindContactByMakerPn(u);
            if (mk != null) fromMaker = new { maker_pn = partNumber.Trim(), maker = mk.Value.Maker, source = mk.Value.Source };
            contact = db.QueryFirstOrDefault("SELECT * FROM contacts WHERE part_number = @pn", new { pn = mk?.Mil ?? u });
        }
        if (contact is null) return null;

        // Find all connectors that use this contact
        var connectors = db.Query(@"
            SELECT part_number AS PartNumber, spec AS Spec, series AS Series,
                   connector_type AS ConnectorType, shell_style AS ShellStyle,
                   contact_count AS ContactCount, insert_arrangement AS InsertArrangement
            FROM connectors
            WHERE contact_size = @size AND contact_type = @type
            ORDER BY spec, series, part_number
            LIMIT 100",
            new { size = (string)contact.contact_size, type = (string)contact.contact_type });

        return new { contact, connectors, equivalents = GetContactEquivalents((string)contact.part_number), fromMaker,
                     toolingRefs = GetContactToolingRefs((string)contact.part_number) };
    }

    // ── Corrections ───────────────────────────────────────────────────────────
    public void SubmitCorrection(string partNumber, string fieldName, string? oldValue, string correctedValue, string? notes)
    {
        using var db = OpenCorrections();
        db.Execute("""
            INSERT INTO corrections (connector_part_number, field_name, old_value, corrected_value, correction_notes)
            VALUES (@pn, @field, @old, @corrected, @notes)
            """,
            new { pn = partNumber, field = fieldName, old = oldValue, corrected = correctedValue, notes });
    }

    public IEnumerable<dynamic> GetCorrections(string? status = null)
    {
        using var db = OpenCorrections();
        var sql = status != null
            ? "SELECT * FROM corrections WHERE status = @status ORDER BY submitted_at DESC"
            : "SELECT * FROM corrections ORDER BY submitted_at DESC";
        return db.Query(sql, new { status });
    }
}