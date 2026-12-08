using System.ComponentModel.DataAnnotations;
using IskoLib.Models;

namespace IskoLib.Models;

public class LibraryVisit
{
    public int Id { get; set; } 

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; } 

    [Required, MaxLength(120)]
    public string Purpose { get; set; } = string.Empty; // e.g., "Use of Study Area", "Group Study", "Research", etc.
    
    public DateTime TimeIn { get; set; } = DateTime.UtcNow;

    public DateTime? TimeOut { get; set; } // null = still inside the library
}