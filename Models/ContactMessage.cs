using System.ComponentModel.DataAnnotations;

namespace IskoLib.Models;

public class ContactMessage
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // Suggestion, Question or Report a problem
    [Required, MaxLength(30)]
    public string Type { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    // The library's answer, shown to the student
    [MaxLength(1000)]
    public string? Reply { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    // New, In progress or Resolved
    [Required, MaxLength(20)]
    public string Status { get; set; } = "New";

}