using Microsoft.Extensions.Logging;

namespace UP.Infrastructure.Email;

internal static partial class EmailLog
{
    [LoggerMessage(EventId = 1200, Level = LogLevel.Error, Message = "Could not send an email")]
    public static partial void LogEmailNotSent(this ILogger logger, Exception exception);
}
