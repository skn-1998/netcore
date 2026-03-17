using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models;

[Table("diaries")]
public class Diary
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("title")]
    [MaxLength(200)]
    public required string Title { get; set; }

    [Column("body")]
    public required string Body { get; set; }

    [Column("image_url")]
    public required string ImageUrl { get; set; }

    [Column("image_key")]
    public required string ImageKey { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
