using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace IskoLib.Models.ViewModels;

public class RegisterViewModel
{
    [Required, MaxLength(100)]
    [Display(Name = "Student ID")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string YearLevel { get; set; } = string.Empty;

    [Required, EmailAddress]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    // Not on the form: the controller works this out from the Program
    public string College { get; set; } = string.Empty;

    [Required]
    public string Program { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Year & Section")]
    public string YearLevel { get; set; } = string.Empty;

    // Dropdown for Colleges and Program
    public List<SelectListItem> Colleges { get; set; } = new();
    public List<SelectListItem> Programs { get; set; } = new();
}