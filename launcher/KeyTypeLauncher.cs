using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

[assembly: AssemblyTitle("KeyType")]
[assembly: AssemblyDescription("KeyType 键盘代打 - 单文件启动器")]
[assembly: AssemblyProduct("KeyType")]
[assembly: AssemblyCompany("KeyType")]
[assembly: AssemblyFileVersion("2.1.1.0")]
[assembly: AssemblyVersion("2.1.1.0")]
[assembly: AssemblyInformationalVersion("2.1.1")]
[assembly: AssemblyCopyright("MITNC-1.0")]

namespace KeyTypePortable
{
    internal static class Program
    {
        private const string PayloadResource = "KeyTypePayload.zip";
        private const string MarkerName = ".ready";
        private const string InnerExeName = "KeyType.exe";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        [STAThread]
        private static int Main(string[] args)
        {
            string errorLog = null;
            try
            {
                using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource))
                {
                    if (payload == null) throw new InvalidOperationException("内置资源包缺失。");
                    string bundleId = ComputeBundleId(payload);
                    errorLog = TryAllRoots(payload, bundleId, args);
                }
            }
            catch (Exception ex)
            {
                errorLog = ex.Message;
            }

            if (errorLog == null) return 0;

            string message = "KeyType 无法启动。\n\n"
                + "程序尝试释放内置运行组件，但可用位置都失败了：\n\n"
                + errorLog
                + "\n\n可以尝试：\n"
                + "1. 把 KeyType.exe 放到可写目录（例如桌面或“下载”文件夹）后重试。\n"
                + "2. 检查安全软件是否拦截了程序写入文件。";
            MessageBoxW(IntPtr.Zero, message, "KeyType 启动失败", 0x10);
            return 1;
        }

        private static string TryAllRoots(Stream payload, string bundleId, string[] args)
        {
            StringBuilder failures = new StringBuilder();
            foreach (string root in CandidateRoots())
            {
                if (string.IsNullOrEmpty(root)) continue;
                try
                {
                    string target = Path.Combine(root, "runtime-" + bundleId);
                    using (Mutex gate = new Mutex(false, "Local\\KeyTypeBootstrap_" + bundleId))
                    {
                        bool locked = false;
                        try
                        {
                            try
                            {
                                locked = gate.WaitOne(30000);
                            }
                            catch (AbandonedMutexException)
                            {
                                locked = true;
                            }
                            if (!locked) throw new TimeoutException("另一个 KeyType 启动器正在准备运行文件。");
                            string exePath = EnsureRuntime(payload, target);
                            Launch(exePath, args);
                            return null;
                        }
                        finally
                        {
                            if (locked)
                            {
                                try { gate.ReleaseMutex(); } catch { }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    failures.AppendLine("· " + root + "：" + ex.Message);
                }
            }
            if (failures.Length == 0) return "没有可用的目录。";
            return failures.ToString().TrimEnd();
        }

        private static IEnumerable<string> CandidateRoots()
        {
            string local = SafeFolder(Environment.SpecialFolder.LocalApplicationData);
            if (local.Length > 0) yield return Path.Combine(local, "KeyType");

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (baseDir.Length > 0)
            {
                string trimmed = baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                yield return Path.Combine(trimmed, "KeyType-runtime");
            }

            string temp = SafeTempPath();
            if (temp.Length > 0) yield return Path.Combine(temp, "KeyType");

            string profile = SafeFolder(Environment.SpecialFolder.UserProfile);
            if (profile.Length > 0) yield return Path.Combine(profile, ".keytype-runtime");
        }

        private static string SafeFolder(Environment.SpecialFolder folder)
        {
            try { return Environment.GetFolderPath(folder) ?? string.Empty; }
            catch { return string.Empty; }
        }

        private static string SafeTempPath()
        {
            try { return Path.GetTempPath() ?? string.Empty; }
            catch { return string.Empty; }
        }

        private static string ComputeBundleId(Stream payload)
        {
            payload.Position = 0;
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(payload);
                StringBuilder text = new StringBuilder();
                for (int i = 0; i < 8; i++) text.Append(digest[i].ToString("x2"));
                payload.Position = 0;
                return text.ToString();
            }
        }

        private static string EnsureRuntime(Stream payload, string target)
        {
            string exePath = Path.Combine(target, InnerExeName);
            if (IsReady(target)) return exePath;

            string root = Path.GetDirectoryName(target);
            Directory.CreateDirectory(root);
            string staging = Path.Combine(
                root,
                ".staging-" + Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N")
            );
            Directory.CreateDirectory(staging);
            try
            {
                payload.Position = 0;
                using (ZipArchive archive = new ZipArchive(payload, ZipArchiveMode.Read, true))
                {
                    string stagingFull = Path.GetFullPath(staging);
                    string stagingPrefix = stagingFull.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
                        string destination = Path.GetFullPath(Path.Combine(stagingFull, relative));
                        if (!destination.StartsWith(stagingPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException("资源包路径非法：" + entry.FullName);
                        }
                        if (entry.Name.Length == 0)
                        {
                            Directory.CreateDirectory(destination);
                            continue;
                        }
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        using (Stream input = entry.Open())
                        using (FileStream output = File.Create(destination))
                        {
                            input.CopyTo(output);
                        }
                    }
                }
                if (!File.Exists(Path.Combine(staging, InnerExeName)))
                {
                    throw new InvalidDataException("资源包不完整：缺少 " + InnerExeName);
                }
                File.WriteAllText(Path.Combine(staging, MarkerName), "ready");
                if (Directory.Exists(target))
                {
                    if (IsReady(target)) { TryDelete(staging); return exePath; }
                    TryDelete(target);
                }
                try
                {
                    Directory.Move(staging, target);
                }
                catch (IOException)
                {
                    if (IsReady(target)) { TryDelete(staging); return exePath; }
                    throw;
                }
                return exePath;
            }
            catch
            {
                TryDelete(staging);
                throw;
            }
        }

        private static bool IsReady(string directory)
        {
            return File.Exists(Path.Combine(directory, MarkerName))
                && File.Exists(Path.Combine(directory, InnerExeName));
        }

        private static void TryDelete(string directory)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            catch { }
        }

        private static void Launch(string exePath, string[] args)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = exePath;
            info.WorkingDirectory = Path.GetDirectoryName(exePath);
            info.UseShellExecute = false;
            if (args != null && args.Length > 0)
            {
                StringBuilder line = new StringBuilder();
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0) line.Append(' ');
                    line.Append(QuoteArgument(args[i]));
                }
                info.Arguments = line.ToString();
            }
            Process.Start(info);
        }

        private static string QuoteArgument(string arg)
        {
            if (arg == null) return "\"\"";
            if (arg.Length > 0 && arg.IndexOfAny(new char[] { ' ', '\t', '\n', '\v', '"' }) < 0) return arg;
            StringBuilder text = new StringBuilder();
            text.Append('"');
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    text.Append('\\', backslashes * 2 + 1);
                    text.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0)
                    {
                        text.Append('\\', backslashes);
                        backslashes = 0;
                    }
                    text.Append(c);
                }
            }
            if (backslashes > 0) text.Append('\\', backslashes * 2);
            text.Append('"');
            return text.ToString();
        }
    }
}
