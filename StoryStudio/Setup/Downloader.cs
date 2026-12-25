using System.IO.Compression;
using System.Net;

namespace StoryStudio.Setup;

/// <summary>Downloads big files. A download that was cut off goes on where it stopped, also after a restart.</summary>
internal sealed class Downloader(HttpClient http)
{
    private const int Attempts = 6;
    private const long SpaceToLeave = 2_000_000_000;
    private static readonly TimeSpan LongestSilence = TimeSpan.FromMinutes(1);

    /// <param name="report">Bytes so far and in total.</param>
    public async Task GetAsync(string url, string file, Action<long, long> report, CancellationToken ct)
    {
        if (File.Exists(file)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await ContinueAsync(url, file + ".part", report, ct);
                File.Move(file + ".part", file);
                return;
            }
            catch (Exception e) when (e is HttpRequestException or IOException or TimeoutException && e is not DiskFullException && attempt < Attempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(5 * attempt), ct);
            }
        }
    }

    /// <summary>Downloads zip files into one folder, and does nothing when that folder already holds this version.</summary>
    public async Task GetUnzippedAsync(string[] urls, string folder, Action<long, long> report, CancellationToken ct)
    {
        if (Installed.Is(folder, string.Join('\n', urls))) return;
        foreach (var url in urls)
        {
            var zip = $"{folder}-{Path.GetFileName(url)}";
            await GetAsync(url, zip, report, ct);
            try { await ZipFile.ExtractToDirectoryAsync(zip, folder, overwriteFiles: true, ct); }
            finally { File.Delete(zip); } // a broken one must not be used again
        }
        Installed.Mark(folder, string.Join('\n', urls));
    }

    private async Task ContinueAsync(string url, string part, Action<long, long> report, CancellationToken ct)
    {
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(ct);
        silence.CancelAfter(LongestSilence);
        try
        {
            var have = File.Exists(part) ? new FileInfo(part).Length : 0;
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (have > 0) request.Headers.Range = new(have, null);
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, silence.Token);
            if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                if (response.Content.Headers.ContentRange?.Length == have) return; // it was complete already
                File.Delete(part);
                throw new IOException("The file on the server has changed.");
            }
            response.EnsureSuccessStatusCode();
            if (response.StatusCode != HttpStatusCode.PartialContent) have = 0;
            var total = have + (response.Content.Headers.ContentLength ?? throw new IOException($"{url} did not say how long it is."));
            CheckSpace(part, total - have);

            await using var from = await response.Content.ReadAsStreamAsync(silence.Token);
            await using var to = new FileStream(part, have == 0 ? FileMode.Create : FileMode.Append);
            var buffer = new byte[1 << 20];
            for (int read; (read = await from.ReadAsync(buffer, silence.Token)) > 0; report(have, total))
            {
                await to.WriteAsync(buffer.AsMemory(0, read), ct);
                have += read;
                silence.CancelAfter(LongestSilence);
            }
            if (have != total) throw new IOException($"The download of {url} was cut off.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new TimeoutException($"{new Uri(url).Host} stopped answering."); }
    }

    private static void CheckSpace(string file, long needed)
    {
        var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(file))!);
        if (drive.AvailableFreeSpace < needed + SpaceToLeave)
            throw new DiskFullException($"Drive {drive.Name} is too full: {needed / 1e9:0.0} GB more is needed. Make room, or set StoryStudio:SetupFolder to another drive.");
    }

    private sealed class DiskFullException(string message) : IOException(message);
}

/// <summary>Remembers in a folder which version it holds. Written last, so a half finished folder does not count.</summary>
internal static class Installed
{
    public static bool Is(string folder, string version) => File.Exists(Marker(folder)) && File.ReadAllText(Marker(folder)) == version;
    public static void Mark(string folder, string version) => File.WriteAllText(Marker(folder), version);
    private static string Marker(string folder) => Path.Combine(folder, "installed.txt");
}
