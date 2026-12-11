using System.ComponentModel.DataAnnotations;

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
    public string Isbn { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string BookTitle { get; set; } = string.Empty;

    // All dates stored in UTC
    public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;
    public DateTime DueAt { get; set; }

    // null = not yet returned
    public DateTime? ReturnedAt { get; set; }

    // Worked out from the dates above. It is not saved in the database.
    public string Status
    {
        get
        {
            if (ReturnedAt != null) return "Returned";
            if (DueAt.Date < DateTime.UtcNow.Date) return "Overdue";
            return "Borrowed";
        }
    }
}
