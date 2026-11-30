using System.ComponentModel.DataAnnotations;
using IskoLib.Models;

namespace Iskolib.Data;

public class LibraryVisit
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, MaxLength(80)]
    public DateTime TimeIn { get; set; } = DateTime.UtcNow;

    [MaxLength(120)]
    public string? Purpose { get; set; }
}