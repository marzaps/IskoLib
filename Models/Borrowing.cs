using System.ComponentModel.DataAnnotations;

namespace IskoLib.Models;

public class Borrowing
{
    public int Id { get; set; }

    // Who borrowed it
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // Which book
    public int BookId { get; set; }
    public Book? Book { get; set; }

    public DateTime DateBorrowed { get; set; } = DateTime.UtcNow;

    public DateTime DueDate { get; set; }

    // Empty until the student returns the book
    public DateTime? ReturnedDate { get; set; }

    // Worked out from the dates above. It is not saved in the database.
    public string Status
    {
        get
        {
            if (ReturnedDate != null) return "Returned";
            if (DueDate.Date < DateTime.UtcNow.Date) return "Overdue";
            return "Borrowed";
        }
    }
}
