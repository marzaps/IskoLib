using System.ComponentModel.DataAnnotations;

namespace IskoLib.Models;

public class Book
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Author { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Isbn { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    [Range(0, 10000)]
    public int TotalCopies { get; set; } = 1;

    [Range(0, 10000)]
    public int AvailableCopies { get; set; } = 1;
}