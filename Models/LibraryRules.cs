using System.ComponentModel.DataAnnotations;

namespace IskoLib.Models;

// One row only: the library's rules
public class LibrarySettings
{
    public int Id { get; set; }
    public int LoanPeriodDays { get; set; } = 7;
    public int BorrowLimit { get; set; } = 3;
    public TimeOnly OpeningTime { get; set; } = new TimeOnly(8, 0);
    public TimeOnly ClosingTime { get; set; } = new TimeOnly(17, 0);
}

// The choices shown in the Time-in form
public class CheckInPurpose
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;
}