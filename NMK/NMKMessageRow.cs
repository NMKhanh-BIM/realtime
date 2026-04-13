using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NMK;

/// <summary>Cùng bảng <c>messages</c> với NMKMobile.</summary>
[Table("messages")]
public class NMKMessageRow : BaseModel
{
  [PrimaryKey("id")]
  public Guid Id { get; set; }

  [Column("topic_id")]
  public Guid TopicId { get; set; }

  [Column("content")]
  public string Content { get; set; } = "";

  [Column("action")]
  public string? Action { get; set; }

  [Column("role")]
  public string Role { get; set; } = "user";

  [Column("created_at")]
  public DateTimeOffset? CreatedAt { get; set; }

  /// <summary>pending | completed | cancelled | failed — chỉ dùng cho hàng đợi Revit.</summary>
  [Column("revit_status")]
  public string? RevitStatus { get; set; }
}
