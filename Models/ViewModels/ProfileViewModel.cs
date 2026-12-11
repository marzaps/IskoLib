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

}

