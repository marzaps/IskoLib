namespace IskoLib.Models.ViewModels;

public class SettingsPageViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int LoanPeriodDays { get; set; }
    public int BorrowLimit { get; set; }
    public TimeOnly OpeningTime { get; set; }
    public TimeOnly ClosingTime { get; set; }
    public List<CheckInPurpose> Purposes { get; set; } = new();
}