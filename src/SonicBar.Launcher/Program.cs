using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SonicBar.Launcher;

/// <summary>
/// Starts SonicBar from %LOCALAPPDATA%\SonicBar\app, downloading it first from the release folder of the
/// GitHub repo (release/SonicBar-x.y.z-win-x64.zip on the main branch) when it is not there yet or when a
/// newer package is there. Every download is checked against the .sha256 file beside it; an unchecked
/// download is never unpacked.
/// </summary>
static class Program
{
    const string Repo = "nguyenvanbinhk62/SonicBar";
    const string Branch = "main";
    const string Folder = "release";
    // SONICBAR_RELEASE_API points elsewhere for testing (a local copy of GitHub's answer).
    static readonly string LatestApi = Environment.GetEnvironmentVariable("SONICBAR_RELEASE_API")
                                       ?? "https://api.github.com/repos/" + Repo + "/contents/" + Folder + "?ref=" + Branch;
    public const string ReleasesPage = "https://github.com/" + Repo + "/tree/" + Branch + "/" + Folder;
    static readonly Regex AssetName = new(@"^SonicBar-([\d.]+)-win-x64\.zip$", RegexOptions.IgnoreCase);

    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SonicBar");
    public static readonly string AppDir = Path.Combine(Root, "app");
    static readonly string AppExe = Path.Combine(AppDir, "SonicBar.exe");

    static readonly bool Vietnamese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi";
    public static string L(string vi, string en) => Vietnamese ? vi : en;

    [STAThread]
    static int Main(string[] args)
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | (SecurityProtocolType)12288 /* TLS 1.3 */; }
        catch (NotSupportedException) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var installed = InstalledVersion();
        // Running already (its exe is locked): it cannot be replaced now; the running copy takes the call.
        if (installed != null && InUse()) return Launch(args);

        Release? latest = null;
        try
        {
            latest = Task.Run(() => LatestAsync(TimeSpan.FromSeconds(installed == null ? 30 : 5))).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (installed != null)
        {
            Trace.WriteLine($"Update check failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            Fail(L("Không kết nối được GitHub để tải SonicBar lần đầu.", "Couldn't reach GitHub to download SonicBar.") + "\n\n" + ex.Message);
            return 1;
        }

        if (installed != null && (latest == null || latest.Version <= installed)) return Launch(args);
        if (latest == null)
        {
            Fail(L("Thư mục release trên GitHub chưa có gói SonicBar nào (cần file SonicBar-x.y.z-win-x64.zip kèm .sha256).",
                   "The release folder on GitHub holds no SonicBar package yet (it needs a SonicBar-x.y.z-win-x64.zip and its .sha256)."));
            return 1;
        }

        using (var form = new InstallForm(latest, installed))
        {
            Application.Run(form);
            if (form.Error != null)
            {
                if (installed != null) return Launch(args);   // the copy already there still works
                Fail(form.Error);
                return 1;
            }
            if (form.Cancelled) return installed != null ? Launch(args) : 1;
        }
        return Launch(args);
    }

    static int Launch(string[] args)
    {
        if (!File.Exists(AppExe))
        {
            Fail(L("Không tìm thấy ", "Not found: ") + AppExe);
            return 1;
        }
        Process.Start(new ProcessStartInfo(AppExe, string.Join(" ", args.Select(Quote))) { WorkingDirectory = AppDir, UseShellExecute = false })?.Dispose();
        return 0;
    }

    static string Quote(string a) => a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"' }) < 0 ? a : "\"" + a.Replace("\"", "\\\"") + "\"";

    static void Fail(string message)
    {
        if (MessageBox.Show(message + "\n\n" + L("Mở trang tải SonicBar trên GitHub?", "Open SonicBar's download page on GitHub?"),
                "SonicBar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            Process.Start(new ProcessStartInfo(ReleasesPage) { UseShellExecute = true })?.Dispose();
    }

    static Version? InstalledVersion()
    {
        if (!File.Exists(AppExe)) return null;
        try { return Normalize(FileVersionInfo.GetVersionInfo(AppExe).FileVersion); }
        catch (Exception) { return null; }
    }

    static bool InUse()
    {
        try
        {
            using (new FileStream(AppExe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false;
        }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return true; }
    }

    static Version? Normalize(string? text)
    {
        if (text == null || !Version.TryParse(text.Trim().TrimStart('v', 'V').Split('-', '+', ' ')[0], out var v)) return null;
        return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
    }

    public static HttpClient Client(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SonicBar-Launcher/2.1 (+https://github.com/" + Repo + ")");
        return http;
    }

    static async Task<Release?> LatestAsync(TimeSpan timeout)
    {
        using var http = Client(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestApi);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;   // no release folder pushed yet
        response.EnsureSuccessStatusCode();
        GhFile[] files;
        using (var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            files = (GhFile[])new DataContractJsonSerializer(typeof(GhFile[])).ReadObject(body) ?? Array.Empty<GhFile>();

        // The newest SonicBar-x.y.z-win-x64.zip in the folder, with its .sha256 beside it.
        var newest = files
            .Where(f => f.Type == "file" && f.Name != null && f.Url != null)
            .Select(f => (File: f, Match: AssetName.Match(f.Name!)))
            .Where(x => x.Match.Success)
            .Select(x => (x.File, Version: Normalize(x.Match.Groups[1].Value)))
            .Where(x => x.Version != null)
            .OrderByDescending(x => x.Version)
            .FirstOrDefault();
        if (newest.File == null) return null;
        var zip = newest.File;
        var shaFile = files.FirstOrDefault(f => f.Url != null && string.Equals(f.Name, zip.Name + ".sha256", StringComparison.OrdinalIgnoreCase));
        return new Release(newest.Version!, "v" + newest.Version!.ToString(3), zip.Name!, new Uri(zip.Url!), zip.Size, null,
                           shaFile == null ? null : new Uri(shaFile.Url!));
    }

    /// <summary>Downloads, checks and unpacks a release into the app folder; reports 0-1 progress and a status line.</summary>
    public static async Task InstallAsync(Release release, IProgress<(double Done, string Status)> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Root);
        string part = Path.Combine(Root, "download.zip.part");
        string fresh = Path.Combine(Root, "app.new");
        string old = Path.Combine(Root, "app.old");
        try
        {
            using var http = Client(TimeSpan.FromMinutes(30));

            string? expected = release.Sha256;
            if (expected == null && release.ShaFile != null)
                expected = (await http.GetStringAsync(release.ShaFile).ConfigureAwait(false)).Trim().Split(' ', '\t', '\r', '\n')[0];
            if (expected == null || !Regex.IsMatch(expected, "^[0-9a-fA-F]{64}$"))
                throw new InvalidOperationException(L("Bản phát hành không kèm mã SHA-256 nên không thể kiểm tra file tải về.",
                                                      "The release carries no SHA-256, so the download can't be checked."));

            // Download, hashing as it arrives.
            using (var response = await http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength ?? release.Size;
                using var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var target = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
                using var sha = SHA256.Create();
                var buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
                {
                    await target.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                    sha.TransformBlock(buffer, 0, read, null, 0);
                    done += read;
                    if (total > 0) progress.Report((0.9 * done / total, L("Đang tải", "Downloading") + $" {done >> 20} / {total >> 20} MB"));
                }
                sha.TransformFinalBlock(buffer, 0, 0);
                string actual = BitConverter.ToString(sha.Hash).Replace("-", "");
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(L("File tải về không khớp mã SHA-256 nên đã bị bỏ.", "The download didn't match its SHA-256 and was discarded."));
            }

            progress.Report((0.92, L("Đang giải nén…", "Unpacking…")));
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            Extract(part, fresh, ct);
            // A zip with everything inside one top folder: that folder is the app.
            if (!File.Exists(Path.Combine(fresh, "SonicBar.exe")))
            {
                var inner = Directory.GetDirectories(fresh).FirstOrDefault(d => File.Exists(Path.Combine(d, "SonicBar.exe")))
                            ?? throw new InvalidOperationException(L("Gói tải về không có SonicBar.exe.", "The download holds no SonicBar.exe."));
                string flat = fresh + ".flat";
                Directory.Move(inner, flat);
                Directory.Delete(fresh, true);
                Directory.Move(flat, fresh);
            }

            progress.Report((0.97, L("Đang cài đặt…", "Installing…")));
            if (Directory.Exists(old)) Directory.Delete(old, true);
            if (Directory.Exists(AppDir)) Directory.Move(AppDir, old);
            Directory.Move(fresh, AppDir);
            try { if (Directory.Exists(old)) Directory.Delete(old, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            progress.Report((1, L("Xong", "Done")));
        }
        finally
        {
            try { if (File.Exists(part)) File.Delete(part); } catch (IOException) { }
            try { if (Directory.Exists(fresh)) Directory.Delete(fresh, true); } catch (IOException) { }
        }
    }

    /// <summary>Unpacks a zip, refusing any entry that would land outside the folder.</summary>
    static void Extract(string zipPath, string folder, CancellationToken ct)
    {
        string root = Path.GetFullPath(folder + Path.DirectorySeparatorChar);
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var entry in zip.Entries)
        {
            ct.ThrowIfCancellationRequested();
            string path = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unsafe path in the download: " + entry.FullName);
            if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\")) { Directory.CreateDirectory(path); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path, true);
        }
    }
}

public sealed record Release(Version Version, string Tag, string Name, Uri Url, long Size, string? Sha256, Uri? ShaFile);

/// <summary>One entry of GitHub's contents API for a folder.</summary>
[DataContract]
sealed class GhFile
{
    [DataMember(Name = "name")] public string? Name { get; set; }
    [DataMember(Name = "type")] public string? Type { get; set; }
    [DataMember(Name = "download_url")] public string? Url { get; set; }
    [DataMember(Name = "size")] public long Size { get; set; }
}

/// <summary>The small window shown while a release downloads.</summary>
sealed class InstallForm : Form
{
    readonly Release _release;
    readonly CancellationTokenSource _cancel = new();
    readonly Label _status = new() { AutoSize = false, Dock = DockStyle.Top, Height = 28, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
    readonly ProgressBar _bar = new() { Dock = DockStyle.Top, Height = 18, Maximum = 1000 };
    readonly Button _cancelButton = new() { Anchor = AnchorStyles.Right | AnchorStyles.Bottom, AutoSize = true };

    public string? Error { get; private set; }
    public bool Cancelled { get; private set; }

    public InstallForm(Release release, Version? installed)
    {
        _release = release;
        Text = "SonicBar " + release.Version.ToString(3);
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(420, 110);
        Padding = new Padding(14);
        Font = new System.Drawing.Font("Segoe UI", 9f);

        var title = new Label
        {
            Dock = DockStyle.Top, Height = 24, Font = new System.Drawing.Font("Segoe UI Semibold", 10f),
            Text = installed == null ? Program.L("Đang tải SonicBar lần đầu", "Downloading SonicBar")
                                     : Program.L($"Đang cập nhật SonicBar {installed.ToString(3)} → {release.Version.ToString(3)}",
                                                 $"Updating SonicBar {installed.ToString(3)} → {release.Version.ToString(3)}")
        };
        _status.Text = Program.L("Đang kết nối GitHub…", "Contacting GitHub…");
        _cancelButton.Text = Program.L("Hủy", "Cancel");
        _cancelButton.Location = new System.Drawing.Point(ClientSize.Width - 14 - 80, ClientSize.Height - 14 - 26);
        _cancelButton.Size = new System.Drawing.Size(80, 26);
        _cancelButton.Click += (_, _) => { Cancelled = true; _cancel.Cancel(); };
        Controls.Add(_cancelButton);
        Controls.Add(_bar);
        Controls.Add(_status);
        Controls.Add(title);
        Shown += async (_, _) => await RunAsync();
        FormClosing += (_, e) => { if (!_done) { Cancelled = true; _cancel.Cancel(); e.Cancel = true; } };
    }

    bool _done;

    async Task RunAsync()
    {
        var progress = new Progress<(double Done, string Status)>(p =>
        {
            _bar.Value = (int)Math.Round(Math.Max(0, Math.Min(1, p.Done)) * 1000);
            _status.Text = p.Status;
        });
        try
        {
            await Task.Run(() => Program.InstallAsync(_release, progress, _cancel.Token));
        }
        catch (OperationCanceledException) when (Cancelled)
        {
        }
        catch (Exception ex)
        {
            Error = Program.L("Không tải được SonicBar: ", "Couldn't download SonicBar: ") + ex.Message;
        }
        _done = true;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _cancel.Dispose();
        base.Dispose(disposing);
    }
}
