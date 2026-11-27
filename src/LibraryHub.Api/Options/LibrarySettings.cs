using System.ComponentModel.DataAnnotations;

namespace LibraryHub.Api.Options;

// DAY 1 - Options class: DataAnnotations describe the valid values; ValidateDataAnnotations() in Program.cs enforces them at startup.
public class LibrarySettings
{
    public const string SectionName = "LibrarySettings";

    [Required]
    public string AppName { get; set; } = string.Empty;

    [Range(1, 60)]
    public int LoanPeriodDays { get; set; } = 14;
}   