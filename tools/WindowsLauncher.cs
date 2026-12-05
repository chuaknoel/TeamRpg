using System;
using System.Diagnostics;
using System.IO;
using System.Text;

// Windows 기본 .NET Framework로 빌드하며 실제 게임은 동봉한 .NET 10에서 실행한다.
internal static class WindowsLauncher
{
    private static int Main(string[] arguments)
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string runtime = Path.Combine(root, "Runtime", "dotnet.exe");
        string game = Path.Combine(root, "TeamRpg.dll");
        try
        {
            var command = new StringBuilder();
            AppendArgument(command, game);
            foreach (string argument in arguments) AppendArgument(command, argument);
            var start = new ProcessStartInfo(runtime, command.ToString()) { UseShellExecute = false };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("게임을 시작할 수 없습니다. 압축을 모두 풀었는지 확인하세요. " + error.Message);
            return 1;
        }
    }

    // Windows 명령행 규칙에 따라 따옴표 앞과 마지막의 역슬래시를 보존한다.
    private static void AppendArgument(StringBuilder line, string value)
    {
        if (line.Length != 0) line.Append(' ');
        line.Append('"');
        int slashes = 0;
        foreach (char ch in value)
        {
            if (ch == '\\') { slashes++; continue; }
            line.Append('\\', ch == '"' ? slashes * 2 + 1 : slashes);
            line.Append(ch);
            slashes = 0;
        }
        line.Append('\\', slashes * 2);
        line.Append('"');
    }
}
