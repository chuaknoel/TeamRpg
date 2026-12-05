using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

internal static class Probe
{
    private static int Main(string[] args)
    {
        TeamRpg.PlayerProfile.SelectDirectory();
        var lines = new List<string> { Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR") };
        lines.AddRange(args);
        File.WriteAllLines(Environment.GetEnvironmentVariable("TEAMRPG_LAUNCH_RESULT"), lines, new UTF8Encoding(false));
        return 37;
    }
}
