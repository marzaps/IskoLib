using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IskoLib.Models.ViewModels;

public class ProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string LibraryId { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string YearLevel { get; set; } = string.Empty;
    public string College { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<SelectListItem> Programs { get; set; } = new();

    public string Initials
    {
        get
        {
            var suffixes = new[] { "jr", "sr", "ii", "iii", "iv", "v" };
            var parts = FullName.Replace('.', ' ').Replace(',', ' ')
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !suffixes.Contains(p.ToLowerInvariant()))
                .ToArray();

            if (parts.Length == 0)  return "?";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }
    }

    // Library Activity Overview
    public int TotalVisits { get; set; }
    public int VisitsThisMonth { get; set; }
    public int TotalBorrowed { get; set; }
    public int CurrentlyBorrowed { get; set; }

    // Time-in state: show a Time Out button while IsTimedIn is true
    public bool IsTimedIn { get; set; }

    // Borrowed Books and Library Visit History (newest first)
    public List<Borrowing> Loans { get; set; } = new();
    public List<LibraryVisit> Visits { get; set; } = new();

    // The student's own Contact & Suggestions messages (newest first)
    public List<ContactMessage> Messages { get; set; } = new();

    // Displaying time (Philippine time, UTC+8)
    public static DateTime ToLocal(DateTime utc) => utc.AddHours(8);
}

