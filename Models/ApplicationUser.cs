using IskoLib.Models;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace IskoLib.Models;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(100)]
    [Display(Name = "Student Number")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    [Display(Name = "Library ID")]
    public string LibraryId { get; set; } = 
        "LIB-" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4));

    [Required, MaxLength(20)]
    public string YearLevel { get; set; } = string.Empty;

    [Display(Name = "College")]
    public string College { get; set; } = string.Empty;

    [Display(Name = "Program")]
    public string Program { get; set; } = string.Empty;

    // public ICollection<Borrowing> Borrowings { get; set; } = new List<Borrowing>();
    // public ICollection<LibraryVisit> LibraryVisits { get; set; } = new List<LibraryVisit>();

}