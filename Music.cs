using NAudio.Wave;

namespace TeamRpg;

public static class Music
{
    private static IWavePlayer? outputDevice;
    private static AudioFileReader? audioFile;
    private static string? currentFile;
    private static bool warningShown;

    internal static bool ForceMute { get; private set; }
    internal static bool Muted
    {
        get => ForceMute || PlaySettings.Current.Silent;
        set => ForceMute = value;
    }

    public static void PlayMusic(string filePath, int startSeconds = 0, bool forcePlay = false)
    {
        if (Muted) return;

        if (!forcePlay && Game.Instance.player?.Job == "육군 이등별")
        {
            string armyTheme = Path.Combine(AppContext.BaseDirectory, "Audio", "armytiger.wav");
            if (File.Exists(armyTheme)) filePath = armyTheme;
        }

        try
        {
            if (currentFile == filePath && IsPlaying) return;
            StopMusic();
            if (!File.Exists(filePath))
            {
                // A clean build ships without the optional legacy soundtrack.
                if (Directory.Exists(Path.GetDirectoryName(filePath))) WarnOnce();
                return;
            }

            audioFile = new AudioFileReader(filePath);
            outputDevice = new WaveOutEvent();
            outputDevice.Init(audioFile);
            audioFile.CurrentTime = TimeSpan.FromSeconds(startSeconds);
            outputDevice.Play();
            currentFile = filePath;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            StopMusic();
            WarnOnce();
        }
    }

    private static void WarnOnce()
    {
        if (warningShown) return;
        warningShown = true;
        Console.WriteLine("음원 또는 출력 장치를 사용할 수 없어 음악 없이 진행합니다.");
    }

    public static void StopMusic()
    {
        try
        {
            outputDevice?.Dispose();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            WarnOnce();
        }
        finally
        {
            outputDevice = null;
            currentFile = null;
            var reader = audioFile;
            audioFile = null;
            try
            {
                reader?.Dispose();
            }
            catch (IOException)
            {
                WarnOnce();
            }
        }
    }

    public static bool IsPlaying => outputDevice?.PlaybackState == PlaybackState.Playing;
}
