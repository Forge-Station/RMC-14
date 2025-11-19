using Content.Server.Administration;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Forge.Environment.Commands;

[AdminCommand(AdminFlags.Host)]
public sealed class CFGetTemperatureCommand : LocalizedEntityCommands
{
    public override string Command => "cfgettemperature";

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.Empty;
    }

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        // Find map with CFMapTemperatureComponent
        var temperatureQuery = EntityManager.EntityQueryEnumerator<CFMapTemperatureComponent>();
        if (!temperatureQuery.MoveNext(out _, out var mapTemp))
        {
            shell.WriteError(LocalizationManager.GetString("command-cfgettemperature-no-controller"));
            return;
        }

        var kelvin = mapTemp.CurrentTemperature;
        var celsius = kelvin - 273.15f;

        // Get biome from global controller
        var biome = "Unknown";
        var controllerQuery = EntityManager.EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (controllerQuery.MoveNext(out _, out var controller))
        {
            biome = controller.Biome;
        }

        shell.WriteLine(LocalizationManager.GetString("command-cfgettemperature-success",
            ("kelvin", kelvin.ToString("0.##")),
            ("celsius", celsius.ToString("0.##")),
            ("zone", biome)));
    }
}
