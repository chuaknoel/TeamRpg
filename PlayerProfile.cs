#if PLAYER_EDITION
using System;
using System.IO;

namespace TeamRpg
{
    internal static class PlayerProfile
    {
        // Select the entire profile so read history, settings and dispatch follow its save slots.
        internal static void SelectDirectory()
        {
            const string variable = "TEAMRPG_SAVE_DIR";
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))) return;

            var local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (string.IsNullOrWhiteSpace(local))
                local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local)) return;
            var team = Path.Combine(local, "TeamRpg");
            var current = Path.Combine(team, "IntoTheAbyss");
            var legacy = Path.Combine(team, "Aftertide-Dev");
            var selected = !HasSlot(current) && HasSlot(legacy) ? legacy : current;
            Environment.SetEnvironmentVariable(variable, selected);
        }

        private static bool HasSlot(string profile)
        {
            var main = Path.Combine(profile, "save.json");
            var dispatch = Path.Combine(profile, "dispatch", "save.json");
            return File.Exists(main) || File.Exists(main + ".bak") ||
                File.Exists(dispatch) || File.Exists(dispatch + ".bak");
        }
    }
}
#endif
