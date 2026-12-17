using System.Runtime.CompilerServices;
using Serilog;

namespace Blogopedia.Observability;

public static class LoggerExtensions
{
    public static ILogger Here(
        this ILogger logger,
        [CallerMemberName] string member = "",
        [CallerFilePath] string caller = "")
    {
        var callerType = Path.GetFileNameWithoutExtension(caller);
        return logger
            .ForContext("MemberName", member)
            .ForContext("CallerType", callerType);
    }
}
