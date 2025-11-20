using Content.Server.Administration;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Localization;

namespace Content.Server._Forge.Environment.Commands;

[AdminCommand(AdminFlags.Host)]
public sealed class CFGetTemperatureCommand : IConsoleCommand
{
    public string Command => "cfgettemperature";
    public string Description => Loc.GetString("command-cfgettemperature-description");
    public string Help => Loc.GetString("command-cfgettemperature-help");

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.Empty;
    }

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (!CFDayTimeCommandHelper.TryGetEnvironment(out var controller))
        {
            shell.WriteError(Loc.GetString("command-cfgettemperature-no-controller"));
            return;
        }

        var kelvin = controller.CurrentTemperature;
        var celsius = kelvin - 273.15f;

        shell.WriteLine(Loc.GetString("command-cfgettemperature-success",
            ("kelvin", kelvin.ToString("0.##")),
            ("celsius", celsius.ToString("0.##")),
            ("zone", controller.Biome)));
    }
}
