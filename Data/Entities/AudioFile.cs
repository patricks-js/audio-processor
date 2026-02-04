using System.ComponentModel.DataAnnotations;

namespace AudioProcessor.Data.Entities;

public class AudioFile
{
    public long Id { get; set; }

    [Required]
    public Guid FileStoreUuid { get; set; }

    [Required]
    public string Url { get; set; } = null!;

    [Required]
    public string PublicUrl { get; set; } = null!;

    [Required]
    public string Extension { get; set; } = null!;

    [Required]
    public string OriginalFileName { get; set; } = null!;

    [Required]
    public string Summary { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
