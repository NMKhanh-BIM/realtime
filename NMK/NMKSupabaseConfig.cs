using System.IO;
using System.Reflection;
using Newtonsoft.Json;

namespace NMK;

public sealed class NMKSupabaseConfig
{
  public string SupabaseUrl { get; set; } = "https://mnkketnlcmvzmzurtgte.supabase.co";
  public string SupabaseKey { get; set; } = "sb_publishable_2p_FEE0HGjwzIk61tbBgqA_EZ7MXnVA";

  /// <summary>JSON: topic UUID; chỉ lấy message topic này. Để trống = mọi topic.</summary>
  public string? TopicId { get; set; }

  public Guid? ParsedTopicId =>
    Guid.TryParse(TopicId?.Trim(), out var g) ? g : null;

  public static NMKSupabaseConfig? TryLoadFromAddinFolder()
  {
    try
    {
      string? dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
      if (string.IsNullOrEmpty(dir))
        return null;

      string path = Path.Combine(dir, "nmk.supabase.json");
      if (!File.Exists(path))
        return null;

      return JsonConvert.DeserializeObject<NMKSupabaseConfig>(File.ReadAllText(path));
    }
    catch
    {
      return null;
    }
  }

  public bool IsValid =>
    !string.IsNullOrWhiteSpace(SupabaseUrl)
    && SupabaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
    && !string.IsNullOrWhiteSpace(SupabaseKey)
    && SupabaseKey.Length > 12;
}
