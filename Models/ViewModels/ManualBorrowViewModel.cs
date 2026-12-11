using System.ComponentModel.DataAnnotations;
 
namespace IskoLib.Models.ViewModels;
 
// Field names match the "Enter Book Manually" form: bookTitle, bookAuthor, bookIsbn
public class ManualBorrowViewModel
{
    [Required(ErrorMessage = "Enter the book title."), MaxLength(200)]
    public string BookTitle { get; set; } = string.Empty;
 
    [MaxLength(120)]
    public string? BookAuthor { get; set; }
 
    [MaxLength(20)]
    public string? BookIsbn { get; set; }
}