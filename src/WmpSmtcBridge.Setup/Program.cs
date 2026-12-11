using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using WmpSmtcBridge.Setup.Localization;

namespace WmpSmtcBridge.Setup
{
    internal static class Program
    {
        private const string PluginClsid = "{AEC06E8E-6DDC-4751-A2A1-8294F74141A7}";
        private const string PluginClass = "WmpSmtcBridge.WmpSmtcPlugin";
        private const string PluginProgId = "WmpSmtcBridge.Plugin";
        private const string PluginFileName = "WmpSmtcBridge.Plugin.dll";
        private const int PluginCapabilities = unchecked((int)0x42000001); // background | hidden | install-auto-run

        private static readonly string InstallDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "WmpSmtcBridge");

        private static string InstalledPluginPath => Path.Combine(InstallDirectory, PluginFileName);

        private static string LogPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WmpSmtcBridge",
            "bridge.log");

        private static int Main(string[] args)
        {
            TrySetUtf8Console();

            var options = Options.Parse(args);
            SetupLocalization.Select(options.Language);
            var text = SetupLocalization.Current;

            if (options.Help)
            {
                PrintUsage();
                return 0;
            }

            if (!IsKnownCommand(options.Command))
            {
                PrintUsage();
                return 2;
            }

            try
            {
                if ((options.Command == "install" || options.Command == "uninstall") && !IsAdministrator())
                {
                    return RelaunchElevated(options);
                }

                switch (options.Command)
                {
                    case "install":
                        return Install(options);
                    case "uninstall":
                        return Uninstall();
                    default:
                        return Status();
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(text.OperationFailed + exception.Message);
                return 1;
            }
        }

        private static int Install(Options options)
        {
            var text = SetupLocalization.Current;
            EnsureMediaPlayerClosed();

            var source = ResolvePluginSource(options);
            if (source == null)
            {
                Console.Error.WriteLine(text.PluginNotFound);
                return 3;
            }

            Console.WriteLine(text.PluginDll + source);
            Directory.CreateDirectory(InstallDirectory);
            File.Copy(source, InstalledPluginPath, true);

            var assemblyName = AssemblyName.GetAssemblyName(InstalledPluginPath);
            // mscoree cannot resolve a percent-encoded CodeBase (%20), so keep the literal path.
            var codeBase = InstalledPluginPath;

            WriteComRegistration(RegistryView.Registry64, MscoreePath(for32Bit: false), assemblyName, codeBase);
            if (Environment.Is64BitOperatingSystem)
            {
                WriteComRegistration(RegistryView.Registry32, MscoreePath(for32Bit: true), assemblyName, codeBase);
            }

            WritePluginRegistration(RegistryView.Registry64);
            if (Environment.Is64BitOperatingSystem)
            {
                WritePluginRegistration(RegistryView.Registry32);
            }

            RemoveUserScopeDevelopmentKeys();

            Console.WriteLine(text.InstalledAt + InstalledPluginPath);
            Console.WriteLine();
            Console.WriteLine(text.RestartWmp);
            Console.WriteLine(string.Format(text.EnablePluginHintFormat, text.PluginDisplayName));
            Console.WriteLine(text.LogPathLabel + LogPath);
            Console.WriteLine(text.UninstallHint);
            return 0;
        }

        private static int Uninstall()
        {
            var text = SetupLocalization.Current;
            EnsureMediaPlayerClosed();

            RemoveUserScopeDevelopmentKeys();

            DeleteRegistryKey(RegistryView.Registry64, @"Software\Microsoft\MediaPlayer\UIPlugins\" + PluginClsid);
            DeleteRegistryKey(RegistryView.Registry64, @"Software\Classes\CLSID\" + PluginClsid);
            DeleteRegistryKey(RegistryView.Registry64, @"Software\Classes\" + PluginProgId);

            if (Environment.Is64BitOperatingSystem)
            {
                DeleteRegistryKey(RegistryView.Registry32, @"Software\Microsoft\MediaPlayer\UIPlugins\" + PluginClsid);
                DeleteRegistryKey(RegistryView.Registry32, @"Software\Classes\CLSID\" + PluginClsid);
                DeleteRegistryKey(RegistryView.Registry32, @"Software\Classes\" + PluginProgId);
            }

            if (Directory.Exists(InstallDirectory))
            {
                Directory.Delete(InstallDirectory, true);
            }

            Console.WriteLine(text.Uninstalled + LogPath);
            return 0;
        }

        private static int Status()
        {
            var text = SetupLocalization.Current;
            var installed = File.Exists(InstalledPluginPath);
            Console.WriteLine(text.PluginFileLabel + (installed ? InstalledPluginPath : text.NotInstalled));
            Console.WriteLine(text.Com64 + (ReadCodeBase(RegistryView.Registry64) ?? text.Missing));
            if (Environment.Is64BitOperatingSystem)
            {
                Console.WriteLine(text.Com32 + (ReadCodeBase(RegistryView.Registry32) ?? text.Missing));
            }

            Console.WriteLine(text.PluginEntry64 + (ReadPluginKey(RegistryView.Registry64) ? text.Present : text.Missing));
            if (Environment.Is64BitOperatingSystem)
            {
                Console.WriteLine(text.PluginEntry32 + (ReadPluginKey(RegistryView.Registry32) ? text.Present : text.Missing));
            }

            Console.WriteLine(text.WmpProcess + (IsWmpRunning() ? text.Running : text.NotRunning));
            Console.WriteLine(text.LogPathLabel + LogPath);

            if (File.Exists(LogPath))
            {
                Console.WriteLine(text.RecentLog);
                foreach (var line in File.ReadLines(LogPath).Reverse().Take(15).Reverse())
                {
                    Console.WriteLine(line);
                }
            }

            return 0;
        }

        private static void WriteComRegistration(
            RegistryView view,
            string mscoreePath,
            AssemblyName assemblyName,
            string codeBase)
        {
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var key = baseKey.CreateSubKey(@"Software\Classes\CLSID\" + PluginClsid))
            {
                key.SetValue(null, PluginProgId);

                using (var inproc = key.CreateSubKey("InprocServer32"))
                {
                    inproc.SetValue(null, mscoreePath);
                    inproc.SetValue("ThreadingModel", "Both");
                    inproc.SetValue("Class", PluginClass);
                    inproc.SetValue("Assembly", assemblyName.FullName);
                    inproc.SetValue("RuntimeVersion", "v4.0.30319");
                    inproc.SetValue("CodeBase", codeBase);

                    using (var version = inproc.CreateSubKey(assemblyName.Version.ToString()))
                    {
                        version.SetValue("Class", PluginClass);
                        version.SetValue("Assembly", assemblyName.FullName);
                        version.SetValue("RuntimeVersion", "v4.0.30319");
                        version.SetValue("CodeBase", codeBase);
                    }
                }
            }

            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var progId = baseKey.CreateSubKey(@"Software\Classes\" + PluginProgId))
            {
                progId.SetValue(null, SetupLocalization.Current.PluginDisplayName);

                using (var clsid = progId.CreateSubKey("CLSID"))
                {
                    clsid.SetValue(null, PluginClsid);
                }
            }
        }

        private static void WritePluginRegistration(RegistryView view)
        {
            var text = SetupLocalization.Current;

            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var key = baseKey.CreateSubKey(@"Software\Microsoft\MediaPlayer\UIPlugins\" + PluginClsid))
            {
                key.SetValue("FriendlyName", text.PluginDisplayName);
                key.SetValue("Description", text.PluginDescription);
                key.SetValue("Capabilities", PluginCapabilities, RegistryValueKind.DWord);
            }
        }

        private static void RemoveUserScopeDevelopmentKeys()
        {
            DeleteRegistryKey(RegistryView.Registry64, @"Software\Classes\CLSID\" + PluginClsid, RegistryHive.CurrentUser);
            DeleteRegistryKey(RegistryView.Registry64, @"Software\Classes\" + PluginProgId, RegistryHive.CurrentUser);
            DeleteRegistryKey(RegistryView.Registry64, @"Software\Microsoft\MediaPlayer\UIPlugins\" + PluginClsid, RegistryHive.CurrentUser);
        }

        private static void DeleteRegistryKey(RegistryView view, string path, RegistryHive hive = RegistryHive.LocalMachine)
        {
            using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
            {
                baseKey.DeleteSubKeyTree(path, false);
            }
        }

        private static string ReadCodeBase(RegistryView view)
        {
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var key = baseKey.OpenSubKey(@"Software\Classes\CLSID\" + PluginClsid + @"\InprocServer32"))
            {
                return key == null ? null : key.GetValue("CodeBase") as string;
            }
        }

        private static bool ReadPluginKey(RegistryView view)
        {
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var key = baseKey.OpenSubKey(@"Software\Microsoft\MediaPlayer\UIPlugins\" + PluginClsid))
            {
                return key != null;
            }
        }

        private static string MscoreePath(bool for32Bit)
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var directory = for32Bit && Environment.Is64BitOperatingSystem ? "SysWOW64" : "System32";
            return Path.Combine(windows, directory, "mscoree.dll");
        }

        private static string ResolvePluginSource(Options options)
        {
            if (!string.IsNullOrWhiteSpace(options.PluginPath))
            {
                var explicitPath = Path.GetFullPath(options.PluginPath);
                return File.Exists(explicitPath) ? explicitPath : null;
            }

            var candidates = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PluginFileName),
                Path.GetFullPath(Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    @"..\..\..\WmpSmtcBridge.Plugin\bin\Release",
                    PluginFileName))
            };

            return candidates.FirstOrDefault(File.Exists);
        }

        private static void EnsureMediaPlayerClosed()
        {
            if (IsWmpRunning())
            {
                throw new InvalidOperationException(SetupLocalization.Current.WmpNotClosed);
            }
        }

        private static bool IsWmpRunning()
        {
            return Process.GetProcessesByName("wmplayer").Length > 0;
        }

        private static bool IsAdministrator()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        private static int RelaunchElevated(Options options)
        {
            var text = SetupLocalization.Current;

            if (IsWmpRunning())
            {
                Console.Error.WriteLine(text.OperationFailed + text.WmpNotClosed);
                return 1;
            }

            var executable = Assembly.GetEntryAssembly().Location;
            var arguments = BuildElevatedArguments(options);

            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas"
            };

            try
            {
                Console.WriteLine(options.Command == "install" ? text.AdminRequiredInstall : text.AdminRequiredUninstall);
                using (var process = Process.Start(startInfo))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0)
                    {
                        Console.WriteLine(options.Command == "install" ? text.InstallDone : text.UninstallDone);
                        Status();
                    }
                    else
                    {
                        Console.WriteLine(string.Format(text.ElevatedFailedFormat, process.ExitCode));
                    }

                    return process.ExitCode;
                }
            }
            catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
            {
                Console.WriteLine(text.UacCancelled);
                return 5;
            }
        }

        private static string BuildElevatedArguments(Options options)
        {
            var parts = new List<string> { options.Command };

            if (!string.IsNullOrWhiteSpace(options.PluginPath))
            {
                parts.Add(Path.GetFullPath(options.PluginPath));
            }

            if (SetupLocalization.Language == "zh-CN")
            {
                parts.Add("--lang");
                parts.Add("zh-CN");
            }

            return string.Join(" ", parts.Select(QuoteArgument));
        }

        private static string QuoteArgument(string argument)
        {
            return argument.Contains(" ") ? "\"" + argument.Replace("\"", "\\\"") + "\"" : argument;
        }

        private static bool IsKnownCommand(string command)
        {
            return command == "install" || command == "uninstall" || command == "status";
        }

        private static void PrintUsage()
        {
            var text = SetupLocalization.Current;
            Console.WriteLine(text.Title);
            Console.WriteLine(text.UsageHeader);
            Console.WriteLine(text.UsageInstall);
            Console.WriteLine(text.UsageUninstall);
            Console.WriteLine(text.UsageStatus);
            Console.WriteLine(text.UsageLanguage);
        }

        private static void TrySetUtf8Console()
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
            }
            catch
            {
            }
        }

        private sealed class Options
        {
            public string Command = "install";
            public string PluginPath;
            public string Language = "en";
            public bool Help;

            public static Options Parse(string[] args)
            {
                var options = new Options();
                var positionals = new List<string>();

                for (var index = 0; index < args.Length; index++)
                {
                    var argument = args[index];

                    if (string.Equals(argument, "--lang", StringComparison.OrdinalIgnoreCase))
                    {
                        if (index + 1 < args.Length)
                        {
                            options.Language = args[++index];
                        }

                        continue;
                    }

                    if (argument.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                    {
                        options.Language = argument.Substring("--lang=".Length);
                        continue;
                    }

                    positionals.Add(argument);
                }

                if (positionals.Count > 0)
                {
                    options.Command = positionals[0].Trim().ToLowerInvariant();
                }

                if (positionals.Count > 1)
                {
                    options.PluginPath = positionals[1];
                }

                options.Help =
                    options.Command == "-h" ||
                    options.Command == "--help" ||
                    options.Command == "help";

                return options;
            }
        }
    }
}
