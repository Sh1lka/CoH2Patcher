using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Company of Heroes 2 Keyboard Layout Fix Wrapper")]
[assembly: AssemblyDescription("Temporarily switches primary Windows input language to English on CoH2 launch to prevent the Russian layout freeze bug (based on kotanys/Coh2LanguagePatch).")]
[assembly: AssemblyProduct("CoH2KeyboardLayoutWrapper")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace CoH2KeyboardLayoutWrapper
{
    internal static class Program
    {
        private const string OriginalExeName = "__RelicCoH2.exe";
        private const int RestoreDelayMs = 20000;

        [STAThread]
        private static int Main(string[] args)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string targetExe = Path.Combine(baseDir, OriginalExeName);

            if (!File.Exists(targetExe))
            {
                MessageBox.Show(
                    "Не найден оригинальный файл игры:\n" + targetExe + "\n\n" +
                    "Восстановите оригинальный RelicCoH2.exe через CoH2 Patcher или проверку целостности файлов Steam.",
                    "CoH2 Layout Fix",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }

            string passThroughArgs = BuildArguments(args);
            string swappedOriginalTags = null;

            try
            {
                swappedOriginalTags = TrySwitchEnglishFirst();
                Process gameProc = StartGame(targetExe, passThroughArgs, baseDir);

                if (!string.IsNullOrEmpty(swappedOriginalTags))
                {
                    if (gameProc != null)
                    {
                        try
                        {
                            gameProc.WaitForExit(RestoreDelayMs);
                        }
                        catch
                        {
                            Thread.Sleep(RestoreDelayMs);
                        }
                    }
                    else
                    {
                        Thread.Sleep(RestoreDelayMs);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при запуске Company of Heroes 2:\n" + ex.Message,
                    "CoH2 Layout Fix",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                if (!string.IsNullOrEmpty(swappedOriginalTags))
                {
                    TryRestoreLanguageOrder(swappedOriginalTags);
                }
            }

            return 0;
        }

        private static Process StartGame(string exePath, string arguments, string workingDir)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false
            };
            return Process.Start(psi);
        }

        private static string TrySwitchEnglishFirst()
        {
            // Returns comma-separated original language tags if swapped, or empty if no swap needed.
            string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$langs = Get-WinUserLanguageList
if (-not $langs -or $langs.Count -le 1) { exit 0 }
if ($langs[0].LanguageTag -like 'en*') { exit 0 }

$enIdx = -1
for ($i = 0; $i -lt $langs.Count; $i++) {
    if ($langs[$i].LanguageTag -eq 'en-US') { $enIdx = $i; break }
}
if ($enIdx -lt 0) {
    for ($i = 0; $i -lt $langs.Count; $i++) {
        if ($langs[$i].LanguageTag -like 'en*') { $enIdx = $i; break }
    }
}
if ($enIdx -le 0) { exit 0 }

$origTags = ($langs | ForEach-Object { $_.LanguageTag }) -join ','
$newList = New-Object 'System.Collections.Generic.List[Microsoft.InternationalSettings.Commands.WinUserLanguage]'
$newList.Add($langs[$enIdx])
for ($i = 0; $i -lt $langs.Count; $i++) {
    if ($i -ne $enIdx) { $newList.Add($langs[$i]) }
}
Set-WinUserLanguageList -LanguageList $newList -Force 3>$null | Out-Null
Write-Output $origTags
";
            string output = RunHiddenPowerShell(script, 10000);
            return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
        }

        private static void TryRestoreLanguageOrder(string originalTagsCsv)
        {
            string safeTags = originalTagsCsv.Replace("'", "");
            string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$wanted = '" + safeTags + @"'.Split(',')
$langs = Get-WinUserLanguageList
if (-not $langs -or $langs.Count -le 1) { exit 0 }
$restored = New-Object 'System.Collections.Generic.List[Microsoft.InternationalSettings.Commands.WinUserLanguage]'
foreach ($tag in $wanted) {
    $match = $langs | Where-Object { $_.LanguageTag -eq $tag } | Select-Object -First 1
    if ($match) { $restored.Add($match) }
}
foreach ($l in $langs) {
    if (-not ($restored | Where-Object { $_.LanguageTag -eq $l.LanguageTag })) {
        $restored.Add($l)
    }
}
if ($restored.Count -gt 0) {
    Set-WinUserLanguageList -LanguageList $restored -Force 3>$null | Out-Null
}
";
            RunHiddenPowerShell(script, 10000);
        }

        private static string RunHiddenPowerShell(string script, int timeoutMs)
        {
            try
            {
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var proc = Process.Start(psi))
                {
                    if (proc == null) return null;
                    string stdout = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(timeoutMs);
                    return stdout;
                }
            }
            catch
            {
                return null;
            }
        }

        private static string BuildArguments(string[] args)
        {
            if (args == null || args.Length == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < args.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                string a = args[i];
                if (string.IsNullOrEmpty(a) || a.IndexOfAny(new[] { ' ', '\t', '"' }) >= 0)
                {
                    sb.Append('"').Append(a.Replace("\"", "\\\"")).Append('"');
                }
                else
                {
                    sb.Append(a);
                }
            }
            return sb.ToString();
        }
    }
}
