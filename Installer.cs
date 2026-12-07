using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("PEAK 20 Pemain")]
[assembly: AssemblyDescription("Installer PEAK Unlimited untuk Steam")]
[assembly: AssemblyVersion("1.0.0.0")]

internal static class Installer
{
    private const string Title = "PEAK 20 Pemain";
    private const string ModUrl = "https://thunderstore.io/package/download/glarmer/PEAK_Unlimited/4.0.2/";
    private const string ModHash = "62a3651e35f4b455ceac4a123c253decf8d8198d2c2c6968881e1495e22934d5";
    private const string LoaderUrl = "https://thunderstore.io/package/download/BepInEx/BepInExPack_PEAK/5.4.75301/";
    private const string LoaderHash = "a71432613ab0b2f560046bc341d949c9d853b4f5d5223ab5e7f2ef1f113522e7";
    private const string ModDll = "PEAKUnlimited.dll";

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        using (var mutex = new Mutex(false, "PEAK20Installer"))
        {
            bool acquired;
            try { acquired = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired)
                return;

            try
            {
                string game = FindGame();
                if (game == null)
                {
                    using (var select = new OpenFileDialog())
                    {
                        select.Title = "Pilih PEAK.exe dari folder instalasi Steam";
                        select.Filter = "PEAK (PEAK.exe)|PEAK.exe";
                        if (select.ShowDialog() != DialogResult.OK)
                            return;
                        game = Path.GetDirectoryName(select.FileName);
                    }
                }
                EnsureGameClosed();
                RunInstallation(game);
            }
            catch (Exception error)
            {
                ShowError(error);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    private static void RunInstallation(string game)
    {
        using (var window = new Form())
        using (var worker = new BackgroundWorker())
        {
            window.Text = Title;
            window.StartPosition = FormStartPosition.CenterScreen;
            window.FormBorderStyle = FormBorderStyle.FixedDialog;
            window.ControlBox = false;
            window.ClientSize = new Size(420, 100);
            var message = new Label { Text = "Mengunduh dan memasang PEAK Unlimited…", AutoSize = true, Location = new Point(20, 18) };
            var progress = new ProgressBar { Style = ProgressBarStyle.Marquee, Bounds = new Rectangle(20, 48, 380, 18) };
            window.Controls.Add(message);
            window.Controls.Add(progress);

            Exception failure = null;
            worker.DoWork += (sender, args) => Install(game);
            worker.RunWorkerCompleted += (sender, args) =>
            {
                failure = args.Error;
                window.Close();
            };
            window.Shown += (sender, args) => worker.RunWorkerAsync();
            window.ShowDialog();
            if (failure != null)
            {
                ShowError(failure);
                return;
            }
        }
        MessageBox.Show("PEAK Unlimited sudah terpasang. Buka PEAK dari Steam, buat lobi online baru, lalu undang teman. Kapasitasnya 20 pemain termasuk host.",
            Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static void ShowError(Exception error)
    {
        string message = error.Message;
        if (error is UnauthorizedAccessException)
            message = "Windows menolak akses tulis ke folder PEAK. Buka installer sebagai administrator atau jalankan dari akun yang bisa menulis ke folder game.";
        if (error is WebException)
            message = "Unduhan dari Thunderstore gagal. Periksa koneksi internet, lalu buka installer lagi.\n\n" + message;
        MessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    internal static string FindGame()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        roots.Add(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string);
        roots.Add(Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\WOW6432Node\Valve\Steam", "InstallPath", null) as string);
        roots.Add(Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\Valve\Steam", "InstallPath", null) as string);
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        foreach (string root in roots)
        {
            if (String.IsNullOrWhiteSpace(root))
                continue;
            var libraries = new List<string> { root };
            string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"\\r\\n]+)\""))
                    libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
            foreach (string library in libraries)
            {
                string steamApps = Path.Combine(library, "steamapps");
                if (!File.Exists(Path.Combine(steamApps, "appmanifest_3527290.acf")))
                    continue;
                string game = Path.Combine(steamApps, "common", "PEAK");
                if (IsPeakFolder(game))
                    return Path.GetFullPath(game);
            }
        }
        return null;
    }

    private static bool IsPeakFolder(string game)
    {
        return File.Exists(Path.Combine(game, "PEAK.exe")) &&
            File.Exists(Path.Combine(game, "PEAK_Data", "Managed", "Assembly-CSharp.dll"));
    }

    private static void EnsureGameClosed()
    {
        Process[] games = Process.GetProcessesByName("PEAK");
        foreach (Process game in games)
            game.Dispose();
        if (games.Length != 0)
            throw new InvalidOperationException("Tutup PEAK dulu, lalu buka installer lagi.");
    }

    internal static void Install(string game)
    {
        if (!IsPeakFolder(game))
            throw new DirectoryNotFoundException("Folder PEAK tidak ditemukan. Pilih PEAK.exe dari instalasi Steam.");

        string plugins = Path.Combine(game, "BepInEx", "plugins");
        string[] existing = Directory.Exists(plugins)
            ? Directory.GetFiles(plugins, ModDll, SearchOption.AllDirectories)
            : new string[0];
        if (existing.Length > 1)
            throw new InvalidOperationException("Ada beberapa salinan PEAKUnlimited.dll di BepInEx\\plugins. Sisakan satu salinan, lalu buka installer lagi.");

        string doorstop = Path.Combine(game, "doorstop_config.ini");
        bool needsLoader = !File.Exists(Path.Combine(game, "winhttp.dll")) || !File.Exists(doorstop) ||
            !File.Exists(Path.Combine(game, "BepInEx", "core", "BepInEx.dll")) ||
            !File.Exists(Path.Combine(game, "BepInEx", "core", "BepInEx.Preloader.dll"));
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        byte[] modArchive = Download(ModUrl, ModHash);
        byte[] loaderArchive = needsLoader ? Download(LoaderUrl, LoaderHash) : null;

        EnsureGameClosed();
        if (loaderArchive != null)
        {
            const string prefix = "BepInExPack_PEAK/";
            using (var archive = new ZipArchive(new MemoryStream(loaderArchive), ZipArchiveMode.Read))
            {
                // The archive hash pins the exact published paths and contents.
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal) || entry.Name.Length == 0)
                        continue;
                    string destination = Path.Combine(game, entry.FullName.Substring(prefix.Length).Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(destination))
                        WriteAtomically(destination, ReadEntry(entry));
                }
            }
        }

        SetValue(doorstop, "General", "enabled", "true");
        SetValue(Path.Combine(game, "BepInEx", "config", "PEAKUnlimited.cfg"), "General", "MaxPlayers", "20");
        string plugin = existing.Length == 0 ? Path.Combine(plugins, "PEAKUnlimited", ModDll) : existing[0];
        using (var archive = new ZipArchive(new MemoryStream(modArchive), ZipArchiveMode.Read))
            WriteAtomically(plugin, ReadEntry(archive.GetEntry(ModDll)));
    }

    private static byte[] Download(string url, string expectedHash)
    {
        var request = WebRequest.CreateHttp(url);
        request.Timeout = 30000;
        request.ReadWriteTimeout = 30000;
        using (var response = request.GetResponse())
        using (var network = response.GetResponseStream())
        using (var data = new MemoryStream())
        using (var sha256 = SHA256.Create())
        {
            var buffer = new byte[8192];
            int count;
            while ((count = network.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (data.Length + count > 2 * 1024 * 1024)
                    throw new InvalidDataException("Ukuran unduhan Thunderstore melebihi batas yang diharapkan.");
                data.Write(buffer, 0, count);
            }
            byte[] result = data.ToArray();
            string hash = BitConverter.ToString(sha256.ComputeHash(result)).Replace("-", "");
            if (!hash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Isi unduhan Thunderstore tidak cocok dengan versi yang diperiksa. Pemasangan dihentikan.");
            return result;
        }
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using (var source = entry.Open())
        using (var data = new MemoryStream())
        {
            source.CopyTo(data);
            return data.ToArray();
        }
    }

    private static void SetValue(string path, string section, string key, string value)
    {
        var lines = File.Exists(path) ? new List<string>(File.ReadAllLines(path)) : new List<string>();
        string header = "[" + section + "]";
        int first = lines.FindIndex(line => line.Trim().Equals(header, StringComparison.Ordinal));
        if (first < 0)
        {
            if (lines.Count > 0)
                lines.Add("");
            lines.Add(header);
            first = lines.Count - 1;
        }
        int last = lines.FindIndex(first + 1, line => line.TrimStart().StartsWith("[", StringComparison.Ordinal));
        if (last < 0)
            last = lines.Count;

        string setting = key + " = " + value;
        int index = lines.FindIndex(first + 1, last - first - 1, line => line.Split('=')[0].Trim() == key);
        if (index < 0)
            lines.Insert(last, setting);
        else if (lines[index].Trim() == setting || lines[index].Trim() == key + "=" + value)
            return;
        else
            lines[index] = setting;
        WriteAtomically(path, System.Text.Encoding.UTF8.GetBytes(String.Join(Environment.NewLine, lines) + Environment.NewLine));
    }

    private static void WriteAtomically(string path, byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, content);
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
