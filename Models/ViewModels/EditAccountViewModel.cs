
using System.ComponentModel.DataAnnotations;
 
namespace IskoLib.Models.ViewModels;
 
// Field names match the "Edit Account" form
public class EditAccountViewModel
{
    [Required(ErrorMessage = "Enter your email address."), EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;
 
    [MaxLength(100)]
    public string? Program { get; set; }
 
    [MaxLength(20)]
    public string? YearSection { get; set; }
 
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
 
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string? ConfirmPassword { get; set; }
}
 