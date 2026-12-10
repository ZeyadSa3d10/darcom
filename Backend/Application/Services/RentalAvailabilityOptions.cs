namespace Application.Services;

public sealed class RentalAvailabilityOptions
{
    public const string Section = "RentalAvailability";

    public int SuggestionHorizonDays { get; set; } = 365;
    public int MaxDateSuggestions { get; set; } = 3;
}
