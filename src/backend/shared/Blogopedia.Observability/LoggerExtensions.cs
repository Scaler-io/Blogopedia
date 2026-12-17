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

    public static ILogger MethodEntered(
        this ILogger logger,
        [CallerMemberName] string member = "",
        [CallerFilePath] string caller = "")
    {
        logger.Here(member, caller).Information("Method entered");
        return logger.Here(member, caller);
    }

    public static ILogger MethodExited(
        this ILogger logger,
        [CallerMemberName] string member = "",
        [CallerFilePath] string caller = "")
    {
        logger.Here(member, caller).Information("Method exited");
        return logger.Here(member, caller);
    }
}
