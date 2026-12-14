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

    // The opening hours are in Philippine time (UTC+8)
    public bool IsOpenAt(DateTime utc)
    {
        var time = TimeOnly.FromDateTime(utc.AddHours(8));
        return time >= OpeningTime && time < ClosingTime;
    }

    public string ClosedMessage() =>
        $"The library is closed. Opening hours are {OpeningTime:h:mm tt} to {ClosingTime:h:mm tt}.";
}

// The choices shown in the Time-in form
public class CheckInPurpose
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;
}