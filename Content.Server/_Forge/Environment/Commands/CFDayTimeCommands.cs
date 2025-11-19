using Content.Server.Administration;
using Content.Shared._Forge.Environment;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.IoC;
using Robust.Shared.Localization;

namespace Content.Server._Forge.Environment.Commands;

internal static class CFDayTimeCommandHelper
{
    public static string GetPhaseName(CFDayPhase phase)
    {
        return phase switch
        {
            CFDayPhase.DeepNight => Loc.GetString("dayphase-deep-night"),
            CFDayPhase.Night => Loc.GetString("dayphase-night"),
            CFDayPhase.Dawn => Loc.GetString("dayphase-dawn"),
            CFDayPhase.Morning => Loc.GetString("dayphase-morning"),
            CFDayPhase.Day => Loc.GetString("dayphase-day"),
            CFDayPhase.Afternoon => Loc.GetString("dayphase-afternoon"),
            CFDayPhase.Evening => Loc.GetString("dayphase-evening"),
            CFDayPhase.LateEvening => Loc.GetString("dayphase-late-evening"),
            _ => Loc.GetString("dayphase-day"),
        };
    }

    public static bool TryGetEnvironment([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out CFRoundEnvironmentComponent? controller)
    {
        controller = null;
        var entManager = IoCManager.Resolve<IEntityManager>();
        var query = entManager.EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (!query.MoveNext(out _, out controller))
            return false;
        return true;
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed class CFGetDayPhaseCommand : IConsoleCommand
{
    public string Command => "cfgetdayphase";
    public string Description => Loc.GetString("command-cfgetdayphase-description");
    public string Help => Loc.GetString("command-cfgetdayphase-help");

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.Empty;
    }

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (!CFDayTimeCommandHelper.TryGetEnvironment(out var controller))
        {
            shell.WriteError(Loc.GetString("command-cfgetdayphase-no-cycle"));
            return;
        }

        shell.WriteLine(Loc.GetString("command-cfgetdayphase-success",
            ("phase", CFDayTimeCommandHelper.GetPhaseName(controller.CurrentPhase)),
            ("day", controller.CurrentDay)));
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed class CFGetDayTimeCommand : IConsoleCommand
{
    public string Command => "cfgetdaytime";
    public string Description => Loc.GetString("command-cfgetdaytime-description");
    public string Help => Loc.GetString("command-cfgetdaytime-help");

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.Empty;
    }

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (!CFDayTimeCommandHelper.TryGetEnvironment(out var controller))
        {
            shell.WriteError(Loc.GetString("command-cfgetdaytime-no-cycle"));
            return;
        }

        var timeText = $"{controller.CurrentHour:D2}:{controller.CurrentMinute:D2}";
        shell.WriteLine(Loc.GetString("command-cfgetdaytime-success",
            ("time", timeText),
            ("day", controller.CurrentDay)));
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed class CFGetDayInfoCommand : IConsoleCommand
{
    public string Command => "cfgetdayinfo";
    public string Description => Loc.GetString("command-cfgetdayinfo-description");
    public string Help => Loc.GetString("command-cfgetdayinfo-help");

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.Empty;
    }

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (!CFDayTimeCommandHelper.TryGetEnvironment(out var controller))
        {
            shell.WriteError(Loc.GetString("command-cfgetdayinfo-no-cycle"));
            return;
        }

        var timeText = $"{controller.CurrentHour:D2}:{controller.CurrentMinute:D2}";
        shell.WriteLine(Loc.GetString("command-cfgetdayinfo-success",
            ("day", controller.CurrentDay),
            ("phase", CFDayTimeCommandHelper.GetPhaseName(controller.CurrentPhase)),
            ("time", timeText)));
    }
}
