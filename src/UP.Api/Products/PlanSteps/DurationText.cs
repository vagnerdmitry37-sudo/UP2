namespace UP.Api.Products.PlanSteps;

internal static class DurationText
{
    public static string Format(int durationMinutes)
    {
        int hours = durationMinutes / 60;
        int minutes = durationMinutes % 60;

        return (hours, minutes) switch
        {
            (0, _) => $"{minutes} min",
            (_, 0) => $"{hours} h",
            _ => $"{hours} h {minutes} min",
        };
    }
}
