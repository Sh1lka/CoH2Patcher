using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Company of Heroes 2 — Патчер")]
[assembly: AssemblyDescription("Установщик исправленной русской локализации и фикса русской раскладки клавиатуры для Company of Heroes 2.")]
[assembly: AssemblyProduct("CoH2Patcher")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace CoH2Patcher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private const string ResLocalizationZip = "localization_ru_2022.zip";
        private const string ResWrapperExe = "RelicCoH2_Wrapper.exe";
        private const string WrapperProductMarker = "CoH2KeyboardLayoutWrapper";

        private static readonly string[] IntroMovieFiles =
        {
            "sega_intro.webm",
            "sega_intro.lua",
            "relic_intro.webm",
            "relic_intro.lua",
            "fe_intro.webm",
            "fe_intro.lua"
        };

        private static readonly Dictionary<string, int> LowEndConfigOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "shadows", 0 },
            { "postprocessing", 0 },
            { "reflections", 0 },
            { "ambocclquality", 0 },
            { "antialiasing", 0 },
            { "physics", 0 },
            { "effectsfidelity", 0 },
            { "effectsdensity", 0 },
            { "raindetail", 0 },
            { "snowdetail", 0 },
            { "shrubsdetail", 0 },
            { "terraindetail", 0 },
            { "worldviewquality", 0 },
            { "modeldetail", 0 },
            { "modelquality", 0 },
            { "modelanimationdetail", 0 },
            { "texturedetail", 3 },
            { "verticalsync", 0 },
            { "graphicsquality", 0 }
        };

        private readonly TextBox _txtGameDir;
        private readonly Label _lblGameStatus;
        private readonly CheckBox _chkLocalization;
        private readonly Label _lblLocStatus;
        private readonly CheckBox _chkLayoutFix;
        private readonly Label _lblLayoutStatus;
        private readonly CheckBox _chkSkipIntro;
        private readonly Label _lblIntroStatus;
        private readonly CheckBox _chkLowEndOpt;
        private readonly Label _lblLowEndStatus;
        private readonly Button _btnApply;
        private readonly Button _btnRevert;
        private readonly TextBox _txtLog;

        public MainForm()
        {
            Text = "Company of Heroes 2 — Патчер";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(660, 708);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(245, 247, 250);
            ForeColor = Color.FromArgb(30, 34, 42);

            // Header panel
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(28, 36, 48),
                Padding = new Padding(18, 8, 18, 6)
            };
            var lblTitle = new Label
            {
                Text = "Company of Heroes 2 — Утилита патчинга",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 12.5f),
                AutoSize = true,
                Location = new Point(18, 8)
            };
            var lblSub = new Label
            {
                Text = "Выберите нужные компоненты и укажите папку с установленной игрой",
                ForeColor = Color.FromArgb(180, 195, 215),
                Font = new Font("Segoe UI", 8.6f),
                AutoSize = true,
                Location = new Point(19, 32)
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            Controls.Add(header);

            // Game directory section
            var lblDir = new Label
            {
                Text = "Папка с игрой (где находится RelicCoH2.exe):",
                Font = new Font("Segoe UI Semibold", 9.5f),
                AutoSize = true,
                Location = new Point(18, 66)
            };
            Controls.Add(lblDir);

            _txtGameDir = new TextBox
            {
                Location = new Point(18, 88),
                Size = new Size(526, 26),
                Font = new Font("Segoe UI", 9.5f)
            };
            _txtGameDir.TextChanged += (s, e) => RefreshStatuses();
            Controls.Add(_txtGameDir);

            var btnBrowse = new Button
            {
                Text = "Обзор...",
                Location = new Point(552, 87),
                Size = new Size(90, 28),
                FlatStyle = FlatStyle.System
            };
            btnBrowse.Click += OnBrowseClick;
            Controls.Add(btnBrowse);

            _lblGameStatus = new Label
            {
                Location = new Point(18, 117),
                Size = new Size(624, 18),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.DimGray
            };
            Controls.Add(_lblGameStatus);

            // Card 1: Localization
            var pnlLoc = CreateCardPanel(18, 140, 624, 104);
            _chkLocalization = new CheckBox
            {
                Text = "Исправленная русская локализация (20.11.2022)",
                Font = new Font("Segoe UI Semibold", 9.8f),
                Checked = true,
                AutoSize = true,
                Location = new Point(14, 8)
            };
            _lblLocStatus = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(210, 20),
                Location = new Point(400, 9),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            var lblLocDesc = new Label
            {
                Text = "Фанатское исправление официального русского перевода: добавляет подробные описания бонусов от ветеранства, уточняет характеристики бюллетеней, доктрин и способностей (с таймингами и скрытыми механиками), унифицирует названия техники и юнитов. Оригинал сохраняется в .bak.",
                Location = new Point(32, 33),
                Size = new Size(578, 64),
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = Color.FromArgb(75, 82, 95)
            };
            pnlLoc.Controls.Add(_chkLocalization);
            pnlLoc.Controls.Add(_lblLocStatus);
            pnlLoc.Controls.Add(lblLocDesc);
            Controls.Add(pnlLoc);

            // Card 2: Keyboard Layout Fix
            var pnlLayout = CreateCardPanel(18, 252, 624, 104);
            _chkLayoutFix = new CheckBox
            {
                Text = "Фикс русской раскладки при запуске игры (Coh2LanguagePatch)",
                Font = new Font("Segoe UI Semibold", 9.8f),
                Checked = true,
                AutoSize = true,
                Location = new Point(14, 8)
            };
            _lblLayoutStatus = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(190, 20),
                Location = new Point(420, 9),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            var lblLayoutDesc = new Label
            {
                Text = "Решает баг CoH2, из-за которого при запуске с русской раскладкой пропадает языковая панель и перестаёт переключаться язык ввода. Переименовывает RelicCoH2.exe в __RelicCoH2.exe и ставит лёгкую обёртку (на базе kotanys/Coh2LanguagePatch): на 20 секунд ставит английский язык первым, затем возвращает порядок.",
                Location = new Point(32, 33),
                Size = new Size(578, 64),
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = Color.FromArgb(75, 82, 95)
            };
            pnlLayout.Controls.Add(_chkLayoutFix);
            pnlLayout.Controls.Add(_lblLayoutStatus);
            pnlLayout.Controls.Add(lblLayoutDesc);
            Controls.Add(pnlLayout);

            // Card 3: Skip Intro Movies
            var pnlIntro = CreateCardPanel(18, 364, 624, 96);
            _chkSkipIntro = new CheckBox
            {
                Text = "Отключить вступительные заставки при запуске игры",
                Font = new Font("Segoe UI Semibold", 9.8f),
                Checked = true,
                AutoSize = true,
                Location = new Point(14, 8)
            };
            _lblIntroStatus = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(190, 20),
                Location = new Point(420, 9),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            var lblIntroDesc = new Label
            {
                Text = "Убирает ролики SEGA, Relic и стартовую заставку при каждом запуске. Безопасно переименовывает файлы заставок (sega_intro, relic_intro, fe_intro — .webm и .lua) в папке CoH2\\Movies с суффиксом .disabled, не затрагивая фон главного меню.",
                Location = new Point(32, 33),
                Size = new Size(578, 54),
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = Color.FromArgb(75, 82, 95)
            };
            pnlIntro.Controls.Add(_chkSkipIntro);
            pnlIntro.Controls.Add(_lblIntroStatus);
            pnlIntro.Controls.Add(lblIntroDesc);
            Controls.Add(pnlIntro);

            // Card 4: Low-End PC Optimization
            var pnlLowEnd = CreateCardPanel(18, 468, 624, 102);
            _chkLowEndOpt = new CheckBox
            {
                Text = "Оптимизация графики для слабых ПК (configuration_system.lua)",
                Font = new Font("Segoe UI Semibold", 9.8f),
                Checked = false,
                AutoSize = true,
                Location = new Point(14, 8)
            };
            _lblLowEndStatus = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(190, 20),
                Location = new Point(420, 9),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            var lblLowEndDesc = new Label
            {
                Text = "Снижает нагрузку на CPU и видеокарту для повышения FPS (включая матчи 4x4): отключает тени (shadows=0), сглаживание, отражения, постобработку, VSync и переводит физику, частицы, снег/дождь и модели на минимум в Documents\\My Games\\Company of Heroes 2\\configuration_system.lua. Разрешение и звук сохраняются, создаётся .bak.",
                Location = new Point(32, 33),
                Size = new Size(578, 62),
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = Color.FromArgb(75, 82, 95)
            };
            pnlLowEnd.Controls.Add(_chkLowEndOpt);
            pnlLowEnd.Controls.Add(_lblLowEndStatus);
            pnlLowEnd.Controls.Add(lblLowEndDesc);
            Controls.Add(pnlLowEnd);

            // Action buttons
            _btnApply = new Button
            {
                Text = "Установить выбранное",
                Location = new Point(18, 582),
                Size = new Size(210, 34),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.5f),
                Cursor = Cursors.Hand
            };
            _btnApply.FlatAppearance.BorderSize = 0;
            _btnApply.Click += OnApplyClick;
            Controls.Add(_btnApply);

            _btnRevert = new Button
            {
                Text = "Откатить выбранное",
                Location = new Point(238, 582),
                Size = new Size(175, 34),
                BackColor = Color.FromArgb(229, 233, 240),
                ForeColor = Color.FromArgb(40, 46, 56),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f),
                Cursor = Cursors.Hand
            };
            _btnRevert.FlatAppearance.BorderColor = Color.FromArgb(195, 202, 214);
            _btnRevert.Click += OnRevertClick;
            Controls.Add(_btnRevert);

            // Log box
            _txtLog = new TextBox
            {
                Location = new Point(18, 626),
                Size = new Size(624, 68),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Font = new Font("Consolas", 8.5f)
            };
            Controls.Add(_txtLog);

            // Auto-detect game folder
            string detected = AutoDetectCoH2Directory();
            if (!string.IsNullOrEmpty(detected))
            {
                _txtGameDir.Text = detected;
                Log("Автоматически найдена папка игры: " + detected);
            }
            else
            {
                Log("Папка с Company of Heroes 2 не найдена автоматически — укажите её через «Обзор...».");
            }
            RefreshStatuses();
        }

        private static Panel CreateCardPanel(int x, int y, int w, int h)
        {
            return new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите корневую папку Company of Heroes 2 (содержащую RelicCoH2.exe)";
                if (!string.IsNullOrEmpty(_txtGameDir.Text) && Directory.Exists(_txtGameDir.Text))
                {
                    dlg.SelectedPath = _txtGameDir.Text;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtGameDir.Text = dlg.SelectedPath;
                }
            }
        }

        private bool IsValidGameDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return false;
            return File.Exists(Path.Combine(dir, "RelicCoH2.exe")) ||
                   File.Exists(Path.Combine(dir, "__RelicCoH2.exe"));
        }

        private bool IsWrapperInstalled(string dir)
        {
            string exe = Path.Combine(dir, "RelicCoH2.exe");
            string orig = Path.Combine(dir, "__RelicCoH2.exe");
            if (!File.Exists(orig) || !File.Exists(exe)) return false;
            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(exe);
                if (string.Equals(fvi.ProductName, WrapperProductMarker, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch { }
            // Even if installed via original ps2exe PatchLoader.ps1, __RelicCoH2.exe exists alongside RelicCoH2.exe
            return true;
        }

        private static string GetConfigSystemLuaPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                @"My Games\Company of Heroes 2\configuration_system.lua");
        }

        private void RefreshLowEndStatus()
        {
            string cfgPath = GetConfigSystemLuaPath();
            string cfgBak = cfgPath + ".bak";
            if (File.Exists(cfgBak))
            {
                _lblLowEndStatus.Text = "Применена (есть бэкап)";
                _lblLowEndStatus.ForeColor = Color.FromArgb(22, 128, 60);
            }
            else if (File.Exists(cfgPath))
            {
                _lblLowEndStatus.Text = "Стандартный конфиг";
                _lblLowEndStatus.ForeColor = Color.FromArgb(110, 118, 130);
            }
            else
            {
                _lblLowEndStatus.Text = "Конфиг не найден";
                _lblLowEndStatus.ForeColor = Color.FromArgb(180, 120, 20);
            }
        }

        private void RefreshStatuses()
        {
            RefreshLowEndStatus();

            string dir = _txtGameDir.Text.Trim();
            bool valid = IsValidGameDir(dir);

            _btnApply.Enabled = valid || _chkLowEndOpt.Checked;
            _btnRevert.Enabled = valid || _chkLowEndOpt.Checked;

            if (!valid)
            {
                _lblGameStatus.Text = "RelicCoH2.exe не найден в указанной папке.";
                _lblGameStatus.ForeColor = Color.FromArgb(185, 50, 50);
                _lblLocStatus.Text = "—";
                _lblLocStatus.ForeColor = Color.Gray;
                _lblLayoutStatus.Text = "—";
                _lblLayoutStatus.ForeColor = Color.Gray;
                _lblIntroStatus.Text = "—";
                _lblIntroStatus.ForeColor = Color.Gray;
                return;
            }

            _lblGameStatus.Text = "Игра найдена: " + dir;
            _lblGameStatus.ForeColor = Color.FromArgb(22, 128, 60);

            string ucsPath = Path.Combine(dir, @"CoH2\Locale\Russian\RelicCoH2.Russian.ucs");
            string ucsBak = ucsPath + ".bak";
            if (File.Exists(ucsBak))
            {
                _lblLocStatus.Text = "Установлена (есть бэкап)";
                _lblLocStatus.ForeColor = Color.FromArgb(22, 128, 60);
            }
            else if (File.Exists(ucsPath))
            {
                _lblLocStatus.Text = "Оригинал (не патчена)";
                _lblLocStatus.ForeColor = Color.FromArgb(110, 118, 130);
            }
            else
            {
                _lblLocStatus.Text = "Файл .ucs будет создан";
                _lblLocStatus.ForeColor = Color.FromArgb(180, 120, 20);
            }

            if (IsWrapperInstalled(dir))
            {
                _lblLayoutStatus.Text = "Установлен";
                _lblLayoutStatus.ForeColor = Color.FromArgb(22, 128, 60);
            }
            else
            {
                _lblLayoutStatus.Text = "Не установлен";
                _lblLayoutStatus.ForeColor = Color.FromArgb(110, 118, 130);
            }

            string moviesDir = Path.Combine(dir, @"CoH2\Movies");
            if (!Directory.Exists(moviesDir))
            {
                _lblIntroStatus.Text = "Папка Movies не найдена";
                _lblIntroStatus.ForeColor = Color.FromArgb(180, 120, 20);
            }
            else
            {
                int activeCount = 0;
                int disabledCount = 0;
                foreach (string name in IntroMovieFiles)
                {
                    if (File.Exists(Path.Combine(moviesDir, name))) activeCount++;
                    if (File.Exists(Path.Combine(moviesDir, name + ".disabled"))) disabledCount++;
                }

                if (activeCount == 0 && disabledCount > 0)
                {
                    _lblIntroStatus.Text = "Отключены (" + disabledCount + " файл.)";
                    _lblIntroStatus.ForeColor = Color.FromArgb(22, 128, 60);
                }
                else if (activeCount == 0)
                {
                    _lblIntroStatus.Text = "Отключены (вручную)";
                    _lblIntroStatus.ForeColor = Color.FromArgb(22, 128, 60);
                }
                else if (disabledCount > 0)
                {
                    _lblIntroStatus.Text = "Частично (" + activeCount + " акт.)";
                    _lblIntroStatus.ForeColor = Color.FromArgb(180, 120, 20);
                }
                else
                {
                    _lblIntroStatus.Text = "Включены (" + activeCount + " файл.)";
                    _lblIntroStatus.ForeColor = Color.FromArgb(110, 118, 130);
                }
            }
        }

        private void OnApplyClick(object sender, EventArgs e)
        {
            string dir = _txtGameDir.Text.Trim();
            bool needsGameDir = _chkLocalization.Checked || _chkLayoutFix.Checked || _chkSkipIntro.Checked;
            if (needsGameDir && !IsValidGameDir(dir))
            {
                MessageBox.Show(this, "Укажите корректную папку с Company of Heroes 2.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!needsGameDir && !_chkLowEndOpt.Checked)
            {
                MessageBox.Show(this, "Отметьте хотя бы один пункт для установки.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool allOk = true;

            if (_chkLocalization.Checked)
            {
                allOk &= InstallLocalization(dir);
            }
            if (_chkLayoutFix.Checked)
            {
                allOk &= InstallLayoutFix(dir);
            }
            if (_chkSkipIntro.Checked)
            {
                allOk &= DisableIntroMovies(dir);
            }
            if (_chkLowEndOpt.Checked)
            {
                allOk &= ApplyLowEndOptimization();
            }

            RefreshStatuses();

            if (allOk)
            {
                MessageBox.Show(this, "Выбранные компоненты успешно установлены!", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this, "Установка завершилась с ошибками. Подробности смотрите в журнале ниже.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRevertClick(object sender, EventArgs e)
        {
            string dir = _txtGameDir.Text.Trim();
            bool needsGameDir = _chkLocalization.Checked || _chkLayoutFix.Checked || _chkSkipIntro.Checked;
            if (needsGameDir && !IsValidGameDir(dir)) return;
            if (!needsGameDir && !_chkLowEndOpt.Checked)
            {
                MessageBox.Show(this, "Отметьте компоненты, которые нужно откатить.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool allOk = true;
            if (_chkLocalization.Checked)
            {
                allOk &= RevertLocalization(dir);
            }
            if (_chkLayoutFix.Checked)
            {
                allOk &= RevertLayoutFix(dir);
            }
            if (_chkSkipIntro.Checked)
            {
                allOk &= RevertIntroMovies(dir);
            }
            if (_chkLowEndOpt.Checked)
            {
                allOk &= RevertLowEndOptimization();
            }

            RefreshStatuses();

            if (allOk)
            {
                MessageBox.Show(this, "Откат выбранных компонентов завершён.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private bool InstallLocalization(string gameDir)
        {
            try
            {
                string localeDir = Path.Combine(gameDir, @"CoH2\Locale\Russian");
                Directory.CreateDirectory(localeDir);
                string targetUcs = Path.Combine(localeDir, "RelicCoH2.Russian.ucs");
                string backupUcs = targetUcs + ".bak";

                if (File.Exists(targetUcs) && !File.Exists(backupUcs))
                {
                    File.Copy(targetUcs, backupUcs, false);
                    Log("[Локализация] Создан бэкап: RelicCoH2.Russian.ucs.bak");
                }

                using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResLocalizationZip))
                {
                    if (resStream == null)
                        throw new InvalidOperationException("Встроенный ресурс локализации не найден.");

                    using (var archive = new ZipArchive(resStream, ZipArchiveMode.Read))
                    {
                        bool extracted = false;
                        foreach (var entry in archive.Entries)
                        {
                            if (entry.Name.EndsWith(".ucs", StringComparison.OrdinalIgnoreCase))
                            {
                                string destPath = Path.Combine(localeDir, entry.Name);
                                using (var entryStream = entry.Open())
                                using (var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                                {
                                    entryStream.CopyTo(fs);
                                }
                                extracted = true;
                                Log("[Локализация] Установлен файл: " + destPath);
                            }
                        }
                        if (!extracted)
                            throw new InvalidOperationException("В архиве локализации не найден .ucs файл.");
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Log("[Локализация] ОШИБКА: " + ex.Message);
                return false;
            }
        }

        private bool RevertLocalization(string gameDir)
        {
            try
            {
                string targetUcs = Path.Combine(gameDir, @"CoH2\Locale\Russian\RelicCoH2.Russian.ucs");
                string backupUcs = targetUcs + ".bak";
                if (!File.Exists(backupUcs))
                {
                    Log("[Локализация] Резервная копия .bak не найдена — откат не требуется.");
                    return true;
                }
                File.Copy(backupUcs, targetUcs, true);
                File.Delete(backupUcs);
                Log("[Локализация] Оригинальный RelicCoH2.Russian.ucs восстановлен из .bak.");
                return true;
            }
            catch (Exception ex)
            {
                Log("[Локализация] ОШИБКА отката: " + ex.Message);
                return false;
            }
        }

        private bool InstallLayoutFix(string gameDir)
        {
            try
            {
                string exePath = Path.Combine(gameDir, "RelicCoH2.exe");
                string origExePath = Path.Combine(gameDir, "__RelicCoH2.exe");

                // Make sure the game is not currently running
                if (Process.GetProcessesByName("RelicCoH2").Length > 0 ||
                    Process.GetProcessesByName("__RelicCoH2").Length > 0)
                {
                    throw new InvalidOperationException("Закройте Company of Heroes 2 перед установкой фикса.");
                }

                if (!File.Exists(origExePath))
                {
                    if (!File.Exists(exePath))
                        throw new FileNotFoundException("Не найден RelicCoH2.exe", exePath);

                    File.Move(exePath, origExePath);
                    Log("[Фикс раскладки] Оригинальный RelicCoH2.exe переименован в __RelicCoH2.exe");
                }
                else
                {
                    Log("[Фикс раскладки] Найден __RelicCoH2.exe — обновляем обёртку RelicCoH2.exe");
                }

                using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResWrapperExe))
                {
                    if (resStream == null)
                        throw new InvalidOperationException("Встроенный ресурс обёртки раскладки не найден.");

                    using (var fs = new FileStream(exePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        resStream.CopyTo(fs);
                    }
                }
                Log("[Фикс раскладки] Установлена обёртка RelicCoH2.exe (Coh2LanguagePatch).");
                return true;
            }
            catch (Exception ex)
            {
                Log("[Фикс раскладки] ОШИБКА: " + ex.Message);
                return false;
            }
        }

        private bool RevertLayoutFix(string gameDir)
        {
            try
            {
                string exePath = Path.Combine(gameDir, "RelicCoH2.exe");
                string origExePath = Path.Combine(gameDir, "__RelicCoH2.exe");

                if (!File.Exists(origExePath))
                {
                    Log("[Фикс раскладки] __RelicCoH2.exe не найден — фикс не установлен.");
                    return true;
                }

                if (File.Exists(exePath))
                {
                    File.Delete(exePath);
                }
                File.Move(origExePath, exePath);
                Log("[Фикс раскладки] Оригинальный RelicCoH2.exe восстановлен.");
                return true;
            }
            catch (Exception ex)
            {
                Log("[Фикс раскладки] ОШИБКА отката: " + ex.Message);
                return false;
            }
        }

        private bool DisableIntroMovies(string gameDir)
        {
            try
            {
                string moviesDir = Path.Combine(gameDir, @"CoH2\Movies");
                if (!Directory.Exists(moviesDir))
                {
                    Log("[Заставки] Папка CoH2\\Movies не найдена.");
                    return false;
                }

                int renamed = 0;
                foreach (string name in IntroMovieFiles)
                {
                    string src = Path.Combine(moviesDir, name);
                    string dst = src + ".disabled";
                    if (File.Exists(src))
                    {
                        if (File.Exists(dst))
                        {
                            File.Delete(dst);
                        }
                        File.Move(src, dst);
                        renamed++;
                    }
                }

                if (renamed > 0)
                    Log("[Заставки] Отключено файлов заставок: " + renamed + " (переименованы в *.disabled).");
                else
                    Log("[Заставки] Активных файлов заставок не найдено — возможно, уже отключены.");

                return true;
            }
            catch (Exception ex)
            {
                Log("[Заставки] ОШИБКА: " + ex.Message);
                return false;
            }
        }

        private bool RevertIntroMovies(string gameDir)
        {
            try
            {
                string moviesDir = Path.Combine(gameDir, @"CoH2\Movies");
                if (!Directory.Exists(moviesDir))
                {
                    Log("[Заставки] Папка CoH2\\Movies не найдена.");
                    return true;
                }

                int restored = 0;
                foreach (string name in IntroMovieFiles)
                {
                    string orig = Path.Combine(moviesDir, name);
                    string disabled = orig + ".disabled";
                    if (File.Exists(disabled))
                    {
                        if (File.Exists(orig))
                        {
                            File.Delete(orig);
                        }
                        File.Move(disabled, orig);
                        restored++;
                    }
                }

                if (restored > 0)
                    Log("[Заставки] Восстановлено файлов заставок: " + restored + ".");
                else
                    Log("[Заставки] Файлов *.disabled для восстановления не найдено.");

                return true;
            }
            catch (Exception ex)
            {
                Log("[Заставки] ОШИБКА отката: " + ex.Message);
                return false;
            }
        }

        private bool ApplyLowEndOptimization()
        {
            try
            {
                string cfgPath = GetConfigSystemLuaPath();
                string cfgBak = cfgPath + ".bak";

                if (!File.Exists(cfgPath))
                {
                    Log("[Оптимизация] Файл configuration_system.lua не найден. Запустите игру один раз, чтобы он создался.");
                    return false;
                }

                if (!File.Exists(cfgBak))
                {
                    File.Copy(cfgPath, cfgBak, false);
                    Log("[Оптимизация] Создан бэкап: configuration_system.lua.bak");
                }

                string content = File.ReadAllText(cfgPath);
                int updatedCount = 0;

                foreach (var kv in LowEndConfigOverrides)
                {
                    string pattern = "(setting\\s*=\\s*\"" + Regex.Escape(kv.Key) + "\",\\s*\\r?\\n\\s*value\\s*=\\s*)(-?\\d+)";
                    var regex = new Regex(pattern, RegexOptions.IgnoreCase);
                    if (regex.IsMatch(content))
                    {
                        content = regex.Replace(content, m => m.Groups[1].Value + kv.Value.ToString(), 1);
                        updatedCount++;
                    }
                }

                File.WriteAllText(cfgPath, content);
                Log("[Оптимизация] Обновлено графических параметров: " + updatedCount + " (разрешение и звук сохранены).");
                return true;
            }
            catch (Exception ex)
            {
                Log("[Оптимизация] ОШИБКА: " + ex.Message);
                return false;
            }
        }

        private bool RevertLowEndOptimization()
        {
            try
            {
                string cfgPath = GetConfigSystemLuaPath();
                string cfgBak = cfgPath + ".bak";
                if (!File.Exists(cfgBak))
                {
                    Log("[Оптимизация] Бэкап configuration_system.lua.bak не найден — откат не требуется.");
                    return true;
                }
                File.Copy(cfgBak, cfgPath, true);
                File.Delete(cfgBak);
                Log("[Оптимизация] Оригинальный configuration_system.lua восстановлен из .bak.");
                return true;
            }
            catch (Exception ex)
            {
                Log("[Оптимизация] ОШИБКА отката: " + ex.Message);
                return false;
            }
        }

        private void Log(string msg)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg;
            if (_txtLog.TextLength > 0)
                _txtLog.AppendText(Environment.NewLine);
            _txtLog.AppendText(line);
        }

        private static string AutoDetectCoH2Directory()
        {
            var candidates = new List<string>();

            // 1. Steam registry + libraryfolders.vdf
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    string steamPath = key != null ? key.GetValue("SteamPath") as string : null;
                    if (!string.IsNullOrEmpty(steamPath))
                    {
                        steamPath = steamPath.Replace('/', '\\');
                        candidates.Add(Path.Combine(steamPath, @"steamapps\common\Company of Heroes 2"));

                        string vdf = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                        if (File.Exists(vdf))
                        {
                            string content = File.ReadAllText(vdf);
                            foreach (Match m in Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\""))
                            {
                                string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                                candidates.Add(Path.Combine(lib, @"steamapps\common\Company of Heroes 2"));
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Common fallback paths across logical drives
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed) continue;
                string root = drive.RootDirectory.FullName;
                candidates.Add(Path.Combine(root, @"Program Files (x86)\Steam\steamapps\common\Company of Heroes 2"));
                candidates.Add(Path.Combine(root, @"SteamLibrary\steamapps\common\Company of Heroes 2"));
                candidates.Add(Path.Combine(root, @"Games\Company of Heroes 2"));
                candidates.Add(Path.Combine(root, @"Games\CoH2"));
            }

            foreach (string path in candidates)
            {
                try
                {
                    if (Directory.Exists(path) &&
                        (File.Exists(Path.Combine(path, "RelicCoH2.exe")) ||
                         File.Exists(Path.Combine(path, "__RelicCoH2.exe"))))
                    {
                        return path;
                    }
                }
                catch { }
            }
            return null;
        }
    }
}
