using System.ComponentModel;
using System.Diagnostics;

namespace NoTiming.Host.LocalDevelopment;

// The mongodb service of docker/compose.yaml. Docker's own output goes to the Shell's console.
internal static class MongoContainer
{
    public static async Task<bool> Start(string composeFile)
    {
        var command = new ProcessStartInfo("docker") { UseShellExecute = false };
        foreach (var argument in new[] { "compose", "-f", composeFile, "up", "-d", "mongodb" })
        {
            command.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(command);
            if (process is null)
            {
                return false;
            }

            await process.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            // Docker is not installed, or not on the PATH.
            return false;
        }
    }
}
