using System.Text.RegularExpressions;
using Autodesk.Revit.DB;

namespace NMK.Commands.Select;

/// <summary>
/// Thuộc tính lọc từng tham số Revit.
/// Key: "level", "thickness", "height", "mark", "diameter", "system", "length",
///      "base_offset", "top_offset", "top_elevation", "sill_height", "head_height",
///      "width", "elevation", "start_elevation", "end_elevation"
/// </summary>
public class AttributeFilter
{
  public string Key { get; set; } = "";
  public string TextValue { get; set; } = "";
  /// <summary>Giá trị số (mm). Null nếu không phải số.</summary>
  public double? NumericMm { get; set; }
  /// <summary>Dung sai mm khi so sánh số (mặc định ±15mm).</summary>
  public double ToleranceMm { get; set; } = 15;
}

/// <summary>
/// Phân tích văn bản để xác định category và filter criteria.
/// 
/// VÍ DỤ SỬ DỤNG:
/// 
/// SELECT theo category:
/// - "SELECT cột" → chọn tất cả cột
/// - "SELECT tường" → chọn tất cả tường
/// - "SELECT sàn" → chọn tất cả sàn
/// - "SELECT dầm" → chọn tất cả dầm
/// - "SELECT cửa" → chọn tất cả cửa
/// - "SELECT cửa sổ" → chọn tất cả cửa sổ
/// 
/// SELECT theo kích thước tròn:
/// - "SELECT cột tròn Ø500" → cột tròn đường kính 500
/// - "SELECT cột tròn D600" → cột tròn đường kính 600
/// - "SELECT cột phi 1000" → cột đường kính 1000
/// - "SELECT cột circular 400" → cột tròn 400
/// 
/// SELECT theo kích thước vuông/chữ nhật:
/// - "SELECT cột vuông 200x500" → cột vuông 200x500
/// - "SELECT cột 300x400" → cột 300x400
/// - "SELECT dầm 200*600" → dầm 200x600
/// - "SELECT tường 200" → tường dày 200
/// 
/// SELECT theo tên type/family:
/// - "SELECT cột tên 'C30x50'" → cột có tên type hoặc family chứa C30x50
/// - "SELECT tường name 'Concrete 200'" → tường có tên chứa Concrete 200
/// - "SELECT sàn type: 'Concrete Slab 150'" → sàn có tên type chứa Concrete Slab 150
/// - "SELECT dầm family: 'Steel W12x26'" → dầm có family chứa Steel W12x26
/// 
/// COMBO:
/// - "SELECT cột tròn Ø1000 tên 'Steel'" → cột tròn Ø1000 có tên chứa Steel
/// - "SELECT cột vuông 200x500 type: RC" → cột vuông 200x500 type có RC
/// - "SELECT tường 200 name: Exterior" → tường 200 có tên Exterior
/// </summary>
public class NMKSelectionParser
{
  public BuiltInCategory? Category { get; set; }
  public string? TypeFilter { get; set; }
  public string? FamilyFilter { get; set; }
  public string? SizeFilter { get; set; }
  /// <summary>Các bộ lọc thuộc tính mở rộng theo từng category.</summary>
  public List<AttributeFilter> Attributes { get; set; } = new();

  public bool HasFilters => !string.IsNullOrEmpty(TypeFilter) ||
                            !string.IsNullOrEmpty(FamilyFilter) ||
                            !string.IsNullOrEmpty(SizeFilter) ||
                            Attributes.Count > 0;

  internal static readonly Dictionary<string, BuiltInCategory> CategoryKeywords = new()
  {
    // Cột - Columns
    { "cột", BuiltInCategory.OST_StructuralColumns },
    { "cot", BuiltInCategory.OST_StructuralColumns },
    { "col", BuiltInCategory.OST_StructuralColumns },
    { "column", BuiltInCategory.OST_StructuralColumns },
    { "columns", BuiltInCategory.OST_StructuralColumns },
    
    // Tường - Walls
    { "tường", BuiltInCategory.OST_Walls },
    { "tuong", BuiltInCategory.OST_Walls },
    { "wal", BuiltInCategory.OST_Walls },
    { "wall", BuiltInCategory.OST_Walls },
    { "walls", BuiltInCategory.OST_Walls },
    
    // Sàn - Floors
    { "sàn", BuiltInCategory.OST_Floors },
    { "san", BuiltInCategory.OST_Floors },
    { "flo", BuiltInCategory.OST_Floors },
    { "floor", BuiltInCategory.OST_Floors },
    { "floors", BuiltInCategory.OST_Floors },
    { "slab", BuiltInCategory.OST_Floors },
    
    // Dầm - Beams/Framing
    { "dầm", BuiltInCategory.OST_StructuralFraming },
    { "dam", BuiltInCategory.OST_StructuralFraming },
    { "bea", BuiltInCategory.OST_StructuralFraming },
    { "beam", BuiltInCategory.OST_StructuralFraming },
    { "beams", BuiltInCategory.OST_StructuralFraming },
    { "framing", BuiltInCategory.OST_StructuralFraming },
    { "fra", BuiltInCategory.OST_StructuralFraming },
    
    // Móng - Foundations
    { "móng", BuiltInCategory.OST_StructuralFoundation },
    { "mong", BuiltInCategory.OST_StructuralFoundation },
    { "fou", BuiltInCategory.OST_StructuralFoundation },
    { "foundation", BuiltInCategory.OST_StructuralFoundation },
    { "footing", BuiltInCategory.OST_StructuralFoundation },
    { "foot", BuiltInCategory.OST_StructuralFoundation },
    
    // Cửa - Doors
    { "cửa", BuiltInCategory.OST_Doors },
    { "cua", BuiltInCategory.OST_Doors },
    { "dor", BuiltInCategory.OST_Doors },
    { "door", BuiltInCategory.OST_Doors },
    { "doors", BuiltInCategory.OST_Doors },
    
    // Cửa sổ - Windows
    { "cửa sổ", BuiltInCategory.OST_Windows },
    { "cua so", BuiltInCategory.OST_Windows },
    { "win", BuiltInCategory.OST_Windows },
    { "window", BuiltInCategory.OST_Windows },
    { "windows", BuiltInCategory.OST_Windows },
    
    // Mái - Roofs
    { "mái", BuiltInCategory.OST_Roofs },
    { "mai", BuiltInCategory.OST_Roofs },
    { "roo", BuiltInCategory.OST_Roofs },
    { "roof", BuiltInCategory.OST_Roofs },
    { "roofs", BuiltInCategory.OST_Roofs },
    
    // Trần - Ceilings
    { "trần", BuiltInCategory.OST_Ceilings },
    { "tran", BuiltInCategory.OST_Ceilings },
    { "cei", BuiltInCategory.OST_Ceilings },
    { "ceiling", BuiltInCategory.OST_Ceilings },
    { "ceilings", BuiltInCategory.OST_Ceilings },
    
    // Cầu thang - Stairs
    { "cầu thang", BuiltInCategory.OST_Stairs },
    { "cau thang", BuiltInCategory.OST_Stairs },
    { "sta", BuiltInCategory.OST_Stairs },
    { "stair", BuiltInCategory.OST_Stairs },
    { "stairs", BuiltInCategory.OST_Stairs },
    
    // Lan can - Railings
    { "lan can", BuiltInCategory.OST_Railings },
    { "rai", BuiltInCategory.OST_Railings },
    { "railing", BuiltInCategory.OST_Railings },
    { "railings", BuiltInCategory.OST_Railings },
    { "handrail", BuiltInCategory.OST_Railings },
    
    // Ống nước - Pipes
    { "ống", BuiltInCategory.OST_PipeCurves },
    { "ong", BuiltInCategory.OST_PipeCurves },
    { "ống nước", BuiltInCategory.OST_PipeCurves },
    { "pip", BuiltInCategory.OST_PipeCurves },
    { "pipe", BuiltInCategory.OST_PipeCurves },
    { "pipes", BuiltInCategory.OST_PipeCurves },
    
    // Ống gió - Ducts
    { "duc", BuiltInCategory.OST_DuctCurves },
    { "duct", BuiltInCategory.OST_DuctCurves },
    { "ducts", BuiltInCategory.OST_DuctCurves },
    { "gió", BuiltInCategory.OST_DuctCurves },
    { "gio", BuiltInCategory.OST_DuctCurves },
    { "ống gió", BuiltInCategory.OST_DuctCurves },
    
    // Dây điện - Conduits
    { "dây điện", BuiltInCategory.OST_Conduit },
    { "day dien", BuiltInCategory.OST_Conduit },
    { "conduit", BuiltInCategory.OST_Conduit },
    
    // Cable Tray
    { "cable tray", BuiltInCategory.OST_CableTray },
    { "tray", BuiltInCategory.OST_CableTray },
    
    // Thiết bị điện - Electrical Fixtures
    { "thiết bị điện", BuiltInCategory.OST_ElectricalFixtures },
    { "thiet bi dien", BuiltInCategory.OST_ElectricalFixtures },
    { "electrical", BuiltInCategory.OST_ElectricalFixtures },
    
    // Đèn - Lighting
    { "đèn", BuiltInCategory.OST_LightingFixtures },
    { "den", BuiltInCategory.OST_LightingFixtures },
    { "light", BuiltInCategory.OST_LightingFixtures },
    { "lighting", BuiltInCategory.OST_LightingFixtures },
    
    // Thiết bị vệ sinh - Plumbing
    { "thiết bị vệ sinh", BuiltInCategory.OST_PlumbingFixtures },
    { "thiet bi ve sinh", BuiltInCategory.OST_PlumbingFixtures },
    { "plumbing", BuiltInCategory.OST_PlumbingFixtures },
    { "fixture", BuiltInCategory.OST_PlumbingFixtures },
    
    // Nội thất - Furniture
    { "nội thất", BuiltInCategory.OST_Furniture },
    { "noi that", BuiltInCategory.OST_Furniture },
    { "furniture", BuiltInCategory.OST_Furniture },
    
    // Generic Model
    { "model", BuiltInCategory.OST_GenericModel },
    { "generic", BuiltInCategory.OST_GenericModel },
    
    // Parking
    { "parking", BuiltInCategory.OST_Parking },
    
    // Site
    { "site", BuiltInCategory.OST_Site },
    { "địa hình", BuiltInCategory.OST_Site },
    { "dia hinh", BuiltInCategory.OST_Site },
    
    // Roads
    { "road", BuiltInCategory.OST_Roads },
    { "đường", BuiltInCategory.OST_Roads },
    { "duong", BuiltInCategory.OST_Roads },
  };

  public static NMKSelectionParser Parse(string content)
  {
    var parser = new NMKSelectionParser();
    string lowerContent = content.ToLowerInvariant();

    // Tìm category - ưu tiên từ khóa dài trước (cửa sổ, cầu thang)
    var sortedKeywords = CategoryKeywords.OrderByDescending(k => k.Key.Length);
    foreach (var kvp in sortedKeywords)
    {
      if (lowerContent.Contains(kvp.Key))
      {
        parser.Category = kvp.Value;
        break;
      }
    }

    // Tìm kích thước patterns - nhiều pattern khác nhau
    
    // 1. Circular patterns: Ø500, D500, Dia500, phi500, đường kính 500
    var circularPatterns = new[]
    {
      new Regex(@"[øØ]\s*(\d{2,4})", RegexOptions.IgnoreCase),
      new Regex(@"[Dd]\s*(\d{2,4})", RegexOptions.IgnoreCase),
      new Regex(@"(?:dia|diameter|phi|đường\s*kính|duong\s*kinh)\s*[:=]?\s*(\d{2,4})", RegexOptions.IgnoreCase),
    };
    
    foreach (var pattern in circularPatterns)
    {
      var match = pattern.Match(content);
      if (match.Success)
      {
        parser.SizeFilter = "Ø" + match.Groups[1].Value;
        break;
      }
    }

    // 2. Rectangular patterns: 200x500, 200X500, 200*500, 200×500, b200xh500
    var rectangularPatterns = new[]
    {
      new Regex(@"(\d{2,4})\s*[xX*×]\s*(\d{2,4})", RegexOptions.IgnoreCase),
      new Regex(@"[Bb]\s*(\d{2,4})\s*[xX*×]?\s*[Hh]\s*(\d{2,4})", RegexOptions.IgnoreCase),
      new Regex(@"(?:rộng|rong|width)\s*[:=]?\s*(\d{2,4})\s*(?:cao|height)\s*[:=]?\s*(\d{2,4})", RegexOptions.IgnoreCase),
    };
    
    foreach (var pattern in rectangularPatterns)
    {
      var match = pattern.Match(content);
      if (match.Success)
      {
        parser.SizeFilter = $"{match.Groups[1].Value}x{match.Groups[2].Value}";
        break;
      }
    }

    // 3. Steel section patterns: W12x26, UB305x165x40, C200, L100x100x10
    var steelPatterns = new[]
    {
      new Regex(@"\b([WUCL]|UB|UC|IPE|HEB|HEA)\s*(\d+(?:x\d+)*)", RegexOptions.IgnoreCase),
    };
    
    if (string.IsNullOrEmpty(parser.SizeFilter))
    {
      foreach (var pattern in steelPatterns)
      {
        var match = pattern.Match(content);
        if (match.Success)
        {
          parser.SizeFilter = match.Groups[0].Value;
          break;
        }
      }
    }

    // 4. Single dimension: 200, T200, thickness 200, dày 200
    if (string.IsNullOrEmpty(parser.SizeFilter))
    {
      var singleDimPatterns = new[]
      {
        new Regex(@"[Tt]\s*(\d{2,4})\b", RegexOptions.IgnoreCase),
        new Regex(@"(?:thickness|dày|day)\s*[:=]?\s*(\d{2,4})", RegexOptions.IgnoreCase),
        new Regex(@"\b(\d{2,4})\s*(?:mm|cm)\b", RegexOptions.IgnoreCase),
      };
      
      foreach (var pattern in singleDimPatterns)
      {
        var match = pattern.Match(content);
        if (match.Success)
        {
          parser.SizeFilter = match.Groups[1].Value;
          break;
        }
      }
    }

    // Tìm từ khóa hình dạng
    var shapeKeywords = new Dictionary<string, string>
    {
      // Circular - Tròn
      { "tròn", "circular" },
      { "tron", "circular" },
      { "circular", "circular" },
      { "cir", "circular" },
      { "round", "circular" },
      { "rou", "circular" },
      { "dia", "circular" },
      { "diameter", "circular" },
      
      // Rectangular - Vuông
      { "vuông", "rectangular" },
      { "vuong", "rectangular" },
      { "rectangular", "rectangular" },
      { "rec", "rectangular" },
      { "rect", "rectangular" },
      { "square", "rectangular" },
      { "squ", "rectangular" },
      { "chữ nhật", "rectangular" },
      { "chu nhat", "rectangular" },
    };

    foreach (var kvp in shapeKeywords)
    {
      if (lowerContent.Contains(kvp.Key))
      {
        if (string.IsNullOrEmpty(parser.SizeFilter))
          parser.SizeFilter = kvp.Value;
        else if (!parser.SizeFilter.Contains(kvp.Value))
          parser.SizeFilter = kvp.Value + "_" + parser.SizeFilter;
        break;
      }
    }

    // Tìm tên type hoặc family (nhiều pattern)
    var namePatterns = new[]
    {
      new Regex(@"(?:tên|ten|name|type|family)\s*[:=]\s*['""]?([^'"":\n]+)['""]?", RegexOptions.IgnoreCase),
      new Regex(@"['""]([^'""]+)['""]", RegexOptions.IgnoreCase),
    };
    
    foreach (var pattern in namePatterns)
    {
      var match = pattern.Match(content);
      if (match.Success)
      {
        parser.TypeFilter = match.Groups[1].Value.Trim();
        break;
      }
    }

    // ── Phân tích thuộc tính mở rộng theo category ──────────────────────────────
    ParseGeneralAttributes(parser, lowerContent);

    if (parser.Category.HasValue)
    {
      switch (parser.Category.Value)
      {
        case BuiltInCategory.OST_StructuralColumns:
          ParseColumnAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Walls:
          ParseWallAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Floors:
          ParseFloorAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_StructuralFraming:
          ParseBeamAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_StructuralFoundation:
          ParseFoundationAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Doors:
          ParseDoorAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Windows:
          ParseWindowAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Roofs:
          ParseRoofAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Ceilings:
          ParseCeilingAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Stairs:
          ParseStairAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_PipeCurves:
          ParsePipeAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_DuctCurves:
          ParseDuctAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Conduit:
        case BuiltInCategory.OST_CableTray:
          ParseConduitAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_LightingFixtures:
        case BuiltInCategory.OST_ElectricalFixtures:
          ParseElectricalAttributes(parser, lowerContent); break;
        case BuiltInCategory.OST_Furniture:
          ParseFurnitureAttributes(parser, lowerContent); break;
      }
    }

    return parser;
  }

  // ════════════════════════════════════════════════════════════════════════════
  // HELPER: thêm AttributeFilter số mm
  // ════════════════════════════════════════════════════════════════════════════
  private static void AddNumeric(NMKSelectionParser p, string key, double mm, double tol = 15)
    => p.Attributes.Add(new AttributeFilter { Key = key, TextValue = mm.ToString("0"), NumericMm = mm, ToleranceMm = tol });

  private static void AddText(NMKSelectionParser p, string key, string val)
    => p.Attributes.Add(new AttributeFilter { Key = key, TextValue = val });

  /// <summary>Trích số mm từ regex match group 1 (giá trị đã viết thường).</summary>
  private static double? ExtractMm(Regex rx, string lower)
  {
    var m = rx.Match(lower);
    if (!m.Success) return null;
    return double.TryParse(m.Groups[1].Value, out var v) ? v : null;
  }

  // ════════════════════════════════════════════════════════════════════════════
  // GENERAL — dùng cho tất cả category
  // - level / tầng: "tầng 1", "tầng 2", "level 3", "T1", "L01"
  // - mark  / ký hiệu: "ký hiệu C1", "mark C1"
  // - phase / giai đoạn: "giai đoạn 1", "phase 2"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseGeneralAttributes(NMKSelectionParser p, string s)
  {
    // Tầng / Level — "tầng 1", "tầng B2", "level 1", "tang 3", "T1", "L02"
    var levelRx = new Regex(@"(?:tầng|tang|level|t|l)\s*([b]?\d+[a-z]?)", RegexOptions.IgnoreCase);
    var lm = levelRx.Match(s);
    if (lm.Success)
      AddText(p, "level", lm.Groups[1].Value.Trim());

    // Mark / Ký hiệu — "ký hiệu C1", "ký hiệu: C1", "mark C1"
    var markRx = new Regex(@"(?:ký hiệu|ki hieu|mark)\s*:?\s*(\S+)", RegexOptions.IgnoreCase);
    var mm = markRx.Match(s);
    if (mm.Success)
      AddText(p, "mark", mm.Groups[1].Value);

    // Phase / Giai đoạn — "giai đoạn 1", "phase 2"
    var phaseRx = new Regex(@"(?:giai đoạn|giai doan|phase)\s*:?\s*(\d+)", RegexOptions.IgnoreCase);
    var pm = phaseRx.Match(s);
    if (pm.Success)
      AddText(p, "phase", pm.Groups[1].Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // CỘT — BuiltInParameter: FAMILY_BASE_LEVEL_PARAM, FAMILY_TOP_LEVEL_PARAM,
  //        FAMILY_BASE_LEVEL_OFFSET_PARAM, FAMILY_TOP_LEVEL_OFFSET_PARAM,
  //        FAMILY_HEIGHT_PARAM (unconnected height)
  // Ví dụ: "SELECT cột cao 3000", "SELECT cột offset gốc -300",
  //         "SELECT cột tầng đỉnh 2", "SELECT cột unconnected 2800"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseColumnAttributes(NMKSelectionParser p, string s)
  {
    // Chiều cao cột (unconnected height)
    var hwRx = new Regex(@"(?:chiều cao|chieu cao|cao|height|unconnected|h)\s*:?\s*(\d{2,5})", RegexOptions.IgnoreCase);
    var hv = ExtractMm(hwRx, s);
    if (hv.HasValue) AddNumeric(p, "height", hv.Value);

    // Base offset (offset gốc) — có thể âm
    var boRx = new Regex(@"(?:offset gốc|offset goc|base offset|bo)\s*:?\s*([+-]?\d{1,4})", RegexOptions.IgnoreCase);
    var bom = boRx.Match(s);
    if (bom.Success && double.TryParse(bom.Groups[1].Value, out var bov))
      AddNumeric(p, "base_offset", bov);

    // Top offset (offset đỉnh)
    var toRx = new Regex(@"(?:offset đỉnh|offset dinh|top offset|to)\s*:?\s*([+-]?\d{1,4})", RegexOptions.IgnoreCase);
    var tom = toRx.Match(s);
    if (tom.Success && double.TryParse(tom.Groups[1].Value, out var tov))
      AddNumeric(p, "top_offset", tov);

    // Tầng đỉnh (top level) — "tầng đỉnh 2", "top level 2"
    var tlRx = new Regex(@"(?:tầng đỉnh|tang dinh|top level|top tang)\s*:?\s*([b]?\d+[a-z]?)", RegexOptions.IgnoreCase);
    var tlm = tlRx.Match(s);
    if (tlm.Success)
      AddText(p, "top_level", tlm.Groups[1].Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // TƯỜNG — BuiltInParameter (type): WALL_ATTR_WIDTH_PARAM (thickness)
  //          (instance): WALL_USER_HEIGHT_PARAM (unconnected height),
  //          WALL_BASE_OFFSET, WALL_TOP_OFFSET, WALL_KEY_REF_PARAM (location line)
  // Ví dụ: "SELECT tường dày 200", "SELECT tường cao 3000", "SELECT tường kết cấu",
  //         "SELECT tường dày 200 tầng 1", "SELECT tường base offset -300"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseWallAttributes(NMKSelectionParser p, string s)
  {
    // Chiều dày — "dày 200", "thickness 200", "t200", "rộng 200", "width 200"
    var thkRx = new Regex(@"(?:dày|day|thickness|rộng|rong|width)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var thv = ExtractMm(thkRx, s);
    if (thv.HasValue) AddNumeric(p, "thickness", thv.Value);

    // Chiều cao — "cao 3000", "height 3000", "h3000", "unconnected 3000"
    var hRx = new Regex(@"(?:chiều cao|chieu cao|unconnected|cao|height)\s*:?\s*(\d{2,5})", RegexOptions.IgnoreCase);
    var hv = ExtractMm(hRx, s);
    if (hv.HasValue) AddNumeric(p, "height", hv.Value);

    // Base offset
    var boRx = new Regex(@"(?:offset gốc|offset goc|base offset)\s*:?\s*([+-]?\d{1,4})", RegexOptions.IgnoreCase);
    var bom = boRx.Match(s);
    if (bom.Success && double.TryParse(bom.Groups[1].Value, out var bov))
      AddNumeric(p, "base_offset", bov);

    // Top offset
    var toRx = new Regex(@"(?:offset đỉnh|offset dinh|top offset)\s*:?\s*([+-]?\d{1,4})", RegexOptions.IgnoreCase);
    var tom = toRx.Match(s);
    if (tom.Success && double.TryParse(tom.Groups[1].Value, out var tov))
      AddNumeric(p, "top_offset", tov);

    // Kết cấu (structural) — "kết cấu", "structural", "bearing"
    if (s.Contains("kết cấu") || s.Contains("ket cau") || s.Contains("structural") || s.Contains("bearing"))
      AddText(p, "structural", "true");

    // Location line — "tim giữa", "centerline", "face exterior", "core face"
    if (s.Contains("tim") || s.Contains("centerline") || s.Contains("trục"))
      AddText(p, "location_line", "centerline");
    else if (s.Contains("core face exterior") || s.Contains("mat loi ngoai"))
      AddText(p, "location_line", "core_face_exterior");
    else if (s.Contains("core face interior") || s.Contains("mat loi trong"))
      AddText(p, "location_line", "core_face_interior");
    else if (s.Contains("face exterior") || s.Contains("mat ngoai"))
      AddText(p, "location_line", "finish_face_exterior");
    else if (s.Contains("face interior") || s.Contains("mat trong"))
      AddText(p, "location_line", "finish_face_interior");
  }

  // ════════════════════════════════════════════════════════════════════════════
  // SÀN — BuiltInParameter (type): FLOOR_ATTR_THICKNESS_PARAM (total thickness)
  //        (instance): LEVEL_PARAM, FLOOR_HEIGHTABOVELEVEL_PARAM (height offset)
  // Ví dụ: "SELECT sàn dày 200", "SELECT sàn tầng 2 cao độ đỉnh +3500",
  //         "SELECT sàn offset +100", "SELECT sàn cao độ -50"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseFloorAttributes(NMKSelectionParser p, string s)
  {
    // Chiều dày sàn — "dày 200", "thickness 200", "t200"
    var thkRx = new Regex(@"(?:dày|day|thickness)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var thv = ExtractMm(thkRx, s);
    if (thv.HasValue) AddNumeric(p, "thickness", thv.Value);

    // Cao độ đỉnh / Top elevation / Height Offset From Level
    // "cao độ đỉnh +3500", "top elevation 3500", "FFL 3500", "hoàn thiện +3500", "offset +100"
    var topRx = new Regex(
      @"(?:cao độ đỉnh|cao do dinh|top elevation|top elev|ffl|hoàn thiện|hoan thien|height offset|offset)\s*:?\s*([+-]?\d{2,5})",
      RegexOptions.IgnoreCase);
    var tm = topRx.Match(s);
    if (tm.Success && double.TryParse(tm.Groups[1].Value, out var tv))
      AddNumeric(p, "top_elevation", tv, 20);

    // Cao độ đáy / Bottom elevation
    var botRx = new Regex(
      @"(?:cao độ đáy|cao do day|bottom elevation|bot elev)\s*:?\s*([+-]?\d{2,5})",
      RegexOptions.IgnoreCase);
    var bm = botRx.Match(s);
    if (bm.Success && double.TryParse(bm.Groups[1].Value, out var bv))
      AddNumeric(p, "bottom_elevation", bv, 20);

    // Độ dốc — "dốc 2%", "slope 5%", "dốc 0.02"
    var slopeRx = new Regex(@"(?:dốc|doc|slope)\s*:?\s*(\d+(?:[.,]\d+)?)\s*%?", RegexOptions.IgnoreCase);
    var sm = slopeRx.Match(s);
    if (sm.Success) AddText(p, "slope", sm.Groups[1].Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // DẦM — BuiltInParameter: INSTANCE_REFERENCE_LEVEL_PARAM (reference level),
  //        STRUCTURAL_BEAM_END0_ELEVATION, STRUCTURAL_BEAM_END1_ELEVATION,
  //        CURVE_ELEM_LENGTH (chiều dài)
  // Ví dụ: "SELECT dầm tầng 1", "SELECT dầm dài 5000", "SELECT dầm cao độ +3200",
  //         "SELECT dầm 200x500 cao độ gốc +3000"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseBeamAttributes(NMKSelectionParser p, string s)
  {
    // Chiều dài — "dài 5000", "length 5000", "l 5000"
    var lenRx = new Regex(@"(?:dài|dai|length|len)\s*:?\s*(\d{3,6})", RegexOptions.IgnoreCase);
    var lv = ExtractMm(lenRx, s);
    if (lv.HasValue) AddNumeric(p, "length", lv.Value, 50);

    // Cao độ gốc (start elevation)
    var seRx = new Regex(
      @"(?:cao độ gốc|cao do goc|start elevation|start elev|z gốc)\s*:?\s*([+-]?\d{2,5})",
      RegexOptions.IgnoreCase);
    var sem = seRx.Match(s);
    if (sem.Success && double.TryParse(sem.Groups[1].Value, out var sev))
      AddNumeric(p, "start_elevation", sev, 20);

    // Cao độ đầu (end elevation)
    var eeRx = new Regex(
      @"(?:cao độ đầu|cao do dau|end elevation|end elev|z đầu)\s*:?\s*([+-]?\d{2,5})",
      RegexOptions.IgnoreCase);
    var eem = eeRx.Match(s);
    if (eem.Success && double.TryParse(eem.Groups[1].Value, out var eev))
      AddNumeric(p, "end_elevation", eev, 20);

    // Cao độ chung — "cao độ +3200" (dùng cho start khi chỉ nêu 1 giá trị)
    if (!sem.Success)
    {
      var zRx = new Regex(@"(?:cao độ|cao do|elevation|elev)\s*:?\s*([+-]?\d{2,5})", RegexOptions.IgnoreCase);
      var zm = zRx.Match(s);
      if (zm.Success && double.TryParse(zm.Groups[1].Value, out var zv))
        AddNumeric(p, "start_elevation", zv, 20);
    }
  }

  // ════════════════════════════════════════════════════════════════════════════
  // MÓNG — BuiltInParameter: FAMILY_LEVEL_PARAM, FAMILY_TOP_LEVEL_OFFSET_PARAM
  //         (Foundation Elevation)
  // Ví dụ: "SELECT móng tầng B1", "SELECT móng cao độ -1500",
  //         "SELECT móng chiều dày 500"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseFoundationAttributes(NMKSelectionParser p, string s)
  {
    // Chiều dày móng (từ type) — "dày 500", "thickness 500"
    var thkRx = new Regex(@"(?:dày|day|thickness)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var thv = ExtractMm(thkRx, s);
    if (thv.HasValue) AddNumeric(p, "thickness", thv.Value);

    // Cao độ đỉnh/đáy móng — "cao độ -1500", "elevation -1500"
    var elRx = new Regex(
      @"(?:cao độ|cao do|elevation|elev)\s*:?\s*([+-]?\d{2,5})",
      RegexOptions.IgnoreCase);
    var em = elRx.Match(s);
    if (em.Success && double.TryParse(em.Groups[1].Value, out var ev))
      AddNumeric(p, "elevation", ev, 25);

    // Chiều dài x rộng móng bè — "dài 3000 rộng 2000"
    var lenRx = new Regex(@"(?:dài|dai|chiều dài)\s*:?\s*(\d{3,5})", RegexOptions.IgnoreCase);
    var lv = ExtractMm(lenRx, s);
    if (lv.HasValue) AddNumeric(p, "length", lv.Value, 50);

    var widRx = new Regex(@"(?:rộng|rong|chiều rộng|width)\s*:?\s*(\d{3,5})", RegexOptions.IgnoreCase);
    var wv = ExtractMm(widRx, s);
    if (wv.HasValue) AddNumeric(p, "width", wv.Value, 50);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // CỬA — BuiltInParameter: INSTANCE_HEAD_HEIGHT_PARAM (chiều cao đỉnh cửa tính từ tầng)
  //        Kích thước cửa thường lấy từ Type name (đã xử lý qua SizeFilter)
  // Ví dụ: "SELECT cửa tầng 1", "SELECT cửa đỉnh 2100", "SELECT cửa head 2100"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseDoorAttributes(NMKSelectionParser p, string s)
  {
    // Chiều cao đỉnh cửa — "đỉnh cửa 2100", "head height 2100", "head 2100"
    var hhRx = new Regex(
      @"(?:đỉnh cửa|dinh cua|head height|head elev|head)\s*:?\s*(\d{3,5})",
      RegexOptions.IgnoreCase);
    var hhv = ExtractMm(hhRx, s);
    if (hhv.HasValue) AddNumeric(p, "head_height", hhv.Value);

    // Chiều rộng / cao cửa (qua Type name — thường "900x2100")
    // Đã được SizeFilter xử lý ở trên, không cần thêm ở đây
  }

  // ════════════════════════════════════════════════════════════════════════════
  // CỬA SỔ — BuiltInParameter: INSTANCE_HEAD_HEIGHT_PARAM (chiều cao đỉnh),
  //           INSTANCE_SILL_HEIGHT_PARAM (chiều cao bệ)
  // Ví dụ: "SELECT cửa sổ tầng 2", "SELECT cửa sổ bệ 900", "SELECT cửa sổ đỉnh 2400"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseWindowAttributes(NMKSelectionParser p, string s)
  {
    // Chiều cao bệ cửa sổ — "bệ 900", "bệ cửa sổ 900", "sill 900", "sill height 900"
    var sillRx = new Regex(
      @"(?:bệ cửa sổ|be cua so|bệ|be|sill height|sill)\s*:?\s*(\d{2,4})",
      RegexOptions.IgnoreCase);
    var sv = ExtractMm(sillRx, s);
    if (sv.HasValue) AddNumeric(p, "sill_height", sv.Value);

    // Chiều cao đỉnh — "đỉnh 2400", "head height 2400", "head 2400"
    var headRx = new Regex(
      @"(?:đỉnh cửa sổ|dinh cua so|head height|head)\s*:?\s*(\d{3,5})",
      RegexOptions.IgnoreCase);
    var hv = ExtractMm(headRx, s);
    if (hv.HasValue) AddNumeric(p, "head_height", hv.Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // MÁI — BuiltInParameter khác nhau theo loại mái (Basic/Slope Arrow/...)
  //        Tham số phổ biến: độ dốc, base level
  // Ví dụ: "SELECT mái dốc 30°", "SELECT mái tầng mái"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseRoofAttributes(NMKSelectionParser p, string s)
  {
    // Độ dốc — "dốc 30°", "dốc 30", "slope 30%", "pitch 5"
    var slopeRx = new Regex(@"(?:dốc|doc|slope|pitch)\s*:?\s*(\d+(?:[.,]\d+)?)\s*[°%]?", RegexOptions.IgnoreCase);
    var sm = slopeRx.Match(s);
    if (sm.Success) AddText(p, "slope", sm.Groups[1].Value.Replace(',', '.'));

    // Offset từ tầng mái
    var offRx = new Regex(@"(?:offset|cao độ|cao do)\s*:?\s*([+-]?\d{2,5})", RegexOptions.IgnoreCase);
    var om = offRx.Match(s);
    if (om.Success && double.TryParse(om.Groups[1].Value, out var ov))
      AddNumeric(p, "base_offset", ov, 25);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // TRẦN — BuiltInParameter: CEILING_HEIGHTABOVELEVEL_PARAM (height offset)
  // Ví dụ: "SELECT trần cao 2800", "SELECT trần offset 2800", "SELECT trần tầng 1"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseCeilingAttributes(NMKSelectionParser p, string s)
  {
    // Cao độ trần (Height Offset From Level)
    var hRx = new Regex(
      @"(?:chiều cao|chieu cao|cao độ|cao do|height offset|offset|cao)\s*:?\s*(\d{3,5})",
      RegexOptions.IgnoreCase);
    var hv = ExtractMm(hRx, s);
    if (hv.HasValue) AddNumeric(p, "top_elevation", hv.Value);

    // Chiều dày trần (type) — "dày 150", "thickness 150"
    var thkRx = new Regex(@"(?:dày|day|thickness)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var thv = ExtractMm(thkRx, s);
    if (thv.HasValue) AddNumeric(p, "thickness", thv.Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // CẦU THANG — BuiltInParameter: STAIRS_ATTR_TREAD_DEPTH (chiều sâu bậc),
  //              STAIRS_ATTR_RISE_HEIGHT (chiều cao bậc), STAIRS_NUMBER_OF_RISERS
  // Ví dụ: "SELECT cầu thang bậc 170", "SELECT cầu thang số bậc 18"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseStairAttributes(NMKSelectionParser p, string s)
  {
    // Chiều cao bậc (riser height) — "bậc 170", "riser 170", "chiều cao bậc 170"
    var riserRx = new Regex(
      @"(?:chiều cao bậc|chieu cao bac|riser height|riser|bậc|bac)\s*:?\s*(\d{2,4})",
      RegexOptions.IgnoreCase);
    var rv = ExtractMm(riserRx, s);
    if (rv.HasValue) AddNumeric(p, "riser_height", rv.Value, 5);

    // Chiều sâu bậc (tread depth) — "sâu 250", "tread 250"
    var treadRx = new Regex(@"(?:chiều sâu bậc|sau bac|tread depth|tread)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var tv = ExtractMm(treadRx, s);
    if (tv.HasValue) AddNumeric(p, "tread_depth", tv.Value, 5);

    // Số bậc — "số bậc 18", "num risers 18", "so bac 18"
    var numRx = new Regex(@"(?:số bậc|so bac|number of risers|num risers)\s*:?\s*(\d{1,3})", RegexOptions.IgnoreCase);
    var nm = numRx.Match(s);
    if (nm.Success) AddText(p, "num_risers", nm.Groups[1].Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // ỐNG NƯỚC — BuiltInParameter: RBS_PIPE_DIAMETER_PARAM (outer diam mm),
  //             RBS_PIPE_INNER_DIAM_PARAM, RBS_SYSTEM_NAME_PARAM (system),
  //             CURVE_ELEM_LENGTH (chiều dài)
  // Ví dụ: "SELECT ống DN100", "SELECT ống Ø150", "SELECT ống nước sạch",
  //         "SELECT ống dài 5000", "SELECT ống nước thải tầng 1"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParsePipeAttributes(NMKSelectionParser p, string s)
  {
    // Đường kính — "DN100", "dn50", "ø150", "phi100", "đường kính 100"
    var diaRx = new Regex(
      @"(?:dn|đường kính|duong kinh|diameter|phi|diam)\s*:?\s*(\d{1,4})|[øØ]\s*(\d{1,4})",
      RegexOptions.IgnoreCase);
    var dm = diaRx.Match(s);
    if (dm.Success)
    {
      var raw = dm.Groups[1].Value.Length > 0 ? dm.Groups[1].Value : dm.Groups[2].Value;
      if (double.TryParse(raw, out var dv)) AddNumeric(p, "diameter", dv, 5);
    }

    // Hệ thống — "nước sạch", "nước thải", "chữa cháy", "system hot", ...
    // Trích text sau "hệ thống" hoặc nhận diện các từ tắt phổ biến
    var sysRx = new Regex(@"(?:hệ thống|he thong|system)\s*:?\s*(\S+.*?)(?:\s+(?:tầng|tang|level|dài|dai|length)|$)", RegexOptions.IgnoreCase);
    var sysm = sysRx.Match(s);
    if (sysm.Success) AddText(p, "system", sysm.Groups[1].Value.Trim());

    // Chiều dài — "dài 5000"
    var lenRx = new Regex(@"(?:dài|dai|length)\s*:?\s*(\d{3,6})", RegexOptions.IgnoreCase);
    var lv = ExtractMm(lenRx, s);
    if (lv.HasValue) AddNumeric(p, "length", lv.Value, 100);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // ỐNG GIÓ (DUCT) — BuiltInParameter: RBS_CURVE_WIDTH_PARAM, RBS_CURVE_HEIGHT_PARAM,
  //                   RBS_CURVE_DIAMETER_PARAM (tròn), RBS_SYSTEM_NAME_PARAM,
  //                   CURVE_ELEM_LENGTH
  // Ví dụ: "SELECT ống gió 400x300", "SELECT ống gió tròn Ø500",
  //         "SELECT ống gió cấp gió tươi", "SELECT duct 600x400"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseDuctAttributes(NMKSelectionParser p, string s)
  {
    // Đường kính (ống gió tròn) — "Ø500", "DN500", "phi 500"
    var diaRx = new Regex(@"(?:dn|phi|đường kính|duong kinh)\s*:?\s*(\d{2,5})|[øØ]\s*(\d{2,5})", RegexOptions.IgnoreCase);
    var dm = diaRx.Match(s);
    if (dm.Success)
    {
      var raw = dm.Groups[1].Value.Length > 0 ? dm.Groups[1].Value : dm.Groups[2].Value;
      if (double.TryParse(raw, out var dv)) AddNumeric(p, "diameter", dv, 5);
    }

    // Chiều rộng ống chữ nhật — "rộng 400", "width 400", "w400"
    // (nếu chưa được bắt bởi SizeFilter 400x300)
    var widRx = new Regex(@"(?:chiều rộng|chieu rong|rộng|rong|width|w)\s*:?\s*(\d{2,5})", RegexOptions.IgnoreCase);
    var wv = ExtractMm(widRx, s);
    if (wv.HasValue) AddNumeric(p, "width", wv.Value, 10);

    // Chiều cao ống — "cao 300", "height 300", "h300"
    var hRx = new Regex(@"(?:chiều cao|chieu cao|height|h)\s*:?\s*(\d{2,5})", RegexOptions.IgnoreCase);
    var hv = ExtractMm(hRx, s);
    if (hv.HasValue) AddNumeric(p, "duct_height", hv.Value, 10);

    // Hệ thống — "cấp gió tươi", "hút gió", "hồi gió", "system supply"
    var sysRx = new Regex(@"(?:hệ thống|he thong|system)\s*:?\s*(\S+.*?)(?:\s+(?:tầng|tang|dài|dai)|$)", RegexOptions.IgnoreCase);
    var sm = sysRx.Match(s);
    if (sm.Success) AddText(p, "system", sm.Groups[1].Value.Trim());

    // Chiều dài
    var lenRx = new Regex(@"(?:dài|dai|length)\s*:?\s*(\d{3,6})", RegexOptions.IgnoreCase);
    var lv = ExtractMm(lenRx, s);
    if (lv.HasValue) AddNumeric(p, "length", lv.Value, 100);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // CONDUIT / CABLE TRAY — RBS_CONDUIT_OUTER_DIAM_PARAM, RBS_CABLETRAY_WIDTH_PARAM
  // Ví dụ: "SELECT conduit Ø25", "SELECT cable tray rộng 200"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseConduitAttributes(NMKSelectionParser p, string s)
  {
    var diaRx = new Regex(@"(?:đường kính|duong kinh|diameter|phi)\s*:?\s*(\d{1,4})|[øØ]\s*(\d{1,4})", RegexOptions.IgnoreCase);
    var dm = diaRx.Match(s);
    if (dm.Success)
    {
      var raw = dm.Groups[1].Value.Length > 0 ? dm.Groups[1].Value : dm.Groups[2].Value;
      if (double.TryParse(raw, out var dv)) AddNumeric(p, "diameter", dv, 3);
    }

    var widRx = new Regex(@"(?:rộng|rong|width)\s*:?\s*(\d{2,4})", RegexOptions.IgnoreCase);
    var wv = ExtractMm(widRx, s);
    if (wv.HasValue) AddNumeric(p, "width", wv.Value, 5);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // ĐÈN / THIẾT BỊ ĐIỆN — Thường lọc theo circuit, system, tầng
  // Ví dụ: "SELECT đèn circuit 1", "SELECT đèn hệ thống chiếu sáng"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseElectricalAttributes(NMKSelectionParser p, string s)
  {
    // Circuit / mạch điện
    var cktRx = new Regex(@"(?:circuit|mạch điện|mach dien|ckt)\s*:?\s*(\S+)", RegexOptions.IgnoreCase);
    var cm = cktRx.Match(s);
    if (cm.Success) AddText(p, "circuit", cm.Groups[1].Value);

    // Panel
    var panelRx = new Regex(@"(?:panel|tủ điện|tu dien)\s*:?\s*(\S+)", RegexOptions.IgnoreCase);
    var pm = panelRx.Match(s);
    if (pm.Success) AddText(p, "panel", pm.Groups[1].Value);
  }

  // ════════════════════════════════════════════════════════════════════════════
  // NỘI THẤT — Lọc theo phòng, level
  // Ví dụ: "SELECT nội thất tầng 1", "SELECT furniture phòng khách"
  // ════════════════════════════════════════════════════════════════════════════
  private static void ParseFurnitureAttributes(NMKSelectionParser p, string s)
  {
    // Phòng chức năng — "phòng khách", "phòng ngủ", "room: kitchen"
    var roomRx = new Regex(@"(?:phòng|phong|room)\s*:?\s*(.+?)(?:\s+tầng|\s+tang|\s+level|$)", RegexOptions.IgnoreCase);
    var rm = roomRx.Match(s);
    if (rm.Success) AddText(p, "room", rm.Groups[1].Value.Trim());
  }
}
