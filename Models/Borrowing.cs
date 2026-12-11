using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IskoLib.Models;

public class Borrowing
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // null = typed in manually and not in the catalog
    public int? BookId { get; set; }
    public Book? Book { get; set; }

    // Copied at borrow time so manual entries and later book edits still show correctly
    [Required, MaxLength(20)]
    public string? Isbn { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string BookTitle { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Author { get; set; }
    // All dates stored in UTC
    public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;
    public DateTime DueAt { get; set; }

    // null = not yet returned
    public DateTime? ReturnedAt { get; set; }

    // "Returned", "Overdue" or "Borrowed" (not stored in the database)
    [NotMapped]
    public string Status =>
        ReturnedAt != null ? "Returned" :
        DueAt < DateTime.UtcNow ? "Overdue" : "Borrowed";
}
