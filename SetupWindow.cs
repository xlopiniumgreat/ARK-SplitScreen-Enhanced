// Windows desktop front end. All file inspection and installation go through Engine.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ArkSetup
{
    internal sealed class SetupWindow : Form
    {
        private static readonly Color Canvas = Color.FromArgb(14, 22, 32);
        private static readonly Color PanelFill = Color.FromArgb(22, 34, 47);
        private static readonly Color Input = Color.FromArgb(9, 17, 26);
        private static readonly Color Line = Color.FromArgb(50, 69, 84);
        private static readonly Color Heading = Color.FromArgb(240, 247, 251);
        private static readonly Color Muted = Color.FromArgb(167, 187, 201);
        private static readonly Color Unavailable = Color.FromArgb(119, 142, 157);
        private static readonly Color Mint = Color.FromArgb(83, 230, 202);
        private static readonly Color Amber = Color.FromArgb(255, 202, 119);
        private static readonly Color Red = Color.FromArgb(255, 163, 159);
        private const TextFormatFlags OneLine = TextFormatFlags.SingleLine |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

        private enum Tone { Quiet, Action, Outline, Warning, Link }
        private enum Operation { Idle, Reading, Writing }

        // Sizes are logical pixels. The single scrolling surface also works on
        // small laptop displays when Windows uses an unusually high text scale.
        private sealed class LayoutUnits
        {
            private readonly float factor;
            public LayoutUnits()
            {
                using (Graphics graph = Graphics.FromHwnd(IntPtr.Zero))
                    factor = Math.Max(1f, graph.DpiX / 96f);
            }

            public int U(float n) { return (int)Math.Round(factor * n); }
            public Rectangle Rect(int x, int y, int w, int h)
            {
                return Rectangle.FromLTRB(U(x), U(y), U(x + w), U(y + h));
            }
            public Font Type(float pixels, bool strong)
            {
                return new Font(strong ? "Segoe UI Semibold" : "Segoe UI",
                    pixels * factor, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            public void Place(Control parent, Control child, int x, int y, int w, int h)
            {
                child.Bounds = Rect(x, y, w, h);
                parent.Controls.Add(child);
            }
            public Label Caption(Control parent, string text, int x, int y, int w, int h,
                                 float pixels, bool strong, Color color)
            {
                Label item = new Label {
                    AutoSize = false, Text = text, AutoEllipsis = true, UseMnemonic = false,
                    TextAlign = ContentAlignment.MiddleLeft, Font = Type(pixels, strong),
                    ForeColor = color, BackColor = Color.Transparent
                };
                Place(parent, item, x, y, w, h);
                return item;
            }
            public UiButton Button(Control parent, string title, Tone tone,
                                   int x, int y, int w, int h, EventHandler click)
            {
                UiButton btn = new UiButton(this, title, tone);
                btn.Click += click;
                Place(parent, btn, x, y, w, h);
                return btn;
            }
            public Panel Sheet(Form form, int w, int h)
            {
                form.AutoScaleMode = AutoScaleMode.None;
                form.FormBorderStyle = FormBorderStyle.FixedSingle;
                form.MaximizeBox = false;
                form.BackColor = Canvas;
                form.ForeColor = Heading;
                form.AutoScroll = true;
                form.ClientSize = new Size(U(w), U(h));
                Rectangle area = Screen.FromControl(form).WorkingArea;
                int availableH = area.Height - form.Height + form.ClientSize.Height - 8;
                int availableW = area.Width - form.Width + form.ClientSize.Width - 8;
                int bar = SystemInformation.VerticalScrollBarWidth;
                int width = Math.Min(availableW, U(w) + (U(h) > availableH ? bar : 0));
                int height = Math.Min(availableH, U(h) + (U(w) > width ? bar : 0));
                form.ClientSize = new Size(width, height);
                Panel sheet = new Surface { BackColor = Canvas };
                Place(form, sheet, 0, 0, w, h);
                return sheet;
            }
        }

        private sealed class Surface : Panel
        {
            public Surface() { DoubleBuffered = true; }
        }

        private static GraphicsPath Box(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Frame(Graphics g, Rectangle rect, int radius, Color fill,
                                  Color outline, int weight)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Box(rect, radius))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(outline, weight))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
        }

        private sealed class UiButton : Button
        {
            private readonly LayoutUnits ui;
            private readonly Tone tone;
            private bool over, down;
            public UiButton(LayoutUnits units, string title, Tone kind)
            {
                ui = units;
                tone = kind;
                Text = title;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Font = ui.Type(kind == Tone.Action ? 15 : 14, true);
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer, true);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                Color back = Parent.BackColor;
                Color ink = Heading;
                Color edge = back;
                bool hot = Enabled && over;
                if (tone == Tone.Action)
                {
                    back = !Enabled ? Line : (down ? Color.FromArgb(42, 195, 176) :
                        (hot ? Color.FromArgb(126, 250, 222) : Mint));
                    edge = back;
                    ink = Input;
                }
                else
                {
                    if (tone == Tone.Link) ink = Mint;
                    if (tone == Tone.Warning) ink = Red;
                    if (tone == Tone.Outline) edge = hot ? Mint : Line;
                    if (hot && tone != Tone.Link)
                        back = down ? Input : Color.FromArgb(36, 54, 69);
                    if (hot && tone == Tone.Link) ink = Heading;
                }
                if (!Enabled) ink = tone == Tone.Action ? Muted : Unavailable;
                Graphics graph = e.Graphics;
                graph.Clear(Parent.BackColor);
                Rectangle rect = ClientRectangle;
                rect.Inflate(-ui.U(1), -ui.U(1));
                bool ring = Focused && ShowFocusCues;
                Frame(graph, rect, ui.U(7), back, ring ? Heading : edge, ui.U(ring ? 2 : 1));
                TextRenderer.DrawText(graph, Text, Font, rect, ink, OneLine | TextFormatFlags.HorizontalCenter);
            }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); down = over = false; Invalidate(); }
            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); down = true; Invalidate(); }
            protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        }

        private sealed class ProfileTile : RadioButton
        {
            private readonly LayoutUnits ui;
            private readonly bool hasHsf;
            private readonly Font details;
            private bool over;
            public ProfileTile(LayoutUnits units, bool enhanced)
            {
                ui = units;
                hasHsf = enhanced;
                Text = enhanced ? "SplitScreen + HSF" : "SplitScreen";
                Translate();
                Font = ui.Type(19, true);
                details = ui.Type(14, false);
                AutoSize = false;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer, true);
            }
            public void Translate()
            {
                AccessibleDescription = hasHsf ?
                    T("Локальная игра с генерацией кадров NVIDIA RTX", "Local play with NVIDIA RTX frame generation") :
                    T("Две камеры и независимое управление без установки графических дополнений",
                        "Two views and independent controls without installing graphics add-ons");
                Invalidate();
            }
            protected override void Dispose(bool disposing)
            {
                if (disposing) details.Dispose();
                base.Dispose(disposing);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics graph = e.Graphics;
                graph.Clear(Canvas);
                bool on = Enabled && Checked;
                bool focus = Focused && ShowFocusCues;
                Rectangle rect = ClientRectangle;
                rect.Inflate(-ui.U(2), -ui.U(2));
                Color fill = !Enabled ? Color.FromArgb(18, 27, 38) :
                    on ? Color.FromArgb(19, 53, 56) : over ? Color.FromArgb(30, 45, 59) : PanelFill;
                Color edge = focus ? Heading : on ? Mint : (over && Enabled ? Muted : Line);
                Frame(graph, rect, ui.U(10), fill, edge, ui.U(on || focus ? 2 : 1));
                Color color = !Enabled ? Unavailable : on ? Mint : Heading;
                Rectangle radio = new Rectangle(Width - ui.U(40), ui.U(19), ui.U(17), ui.U(17));
                using (Pen pen = new Pen(on ? Mint : Muted, ui.U(1.7f)))
                    graph.DrawEllipse(pen, radio);
                if (Checked)
                {
                    radio.Inflate(-ui.U(4), -ui.U(4));
                    using (SolidBrush dot = new SolidBrush(on ? Mint : Muted)) graph.FillEllipse(dot, radio);
                }
                using (Pen pen = new Pen(color, ui.U(1.8f)))
                {
                    if (hasHsf)
                    {
                        graph.DrawRectangle(pen, ui.Rect(19, 24, 21, 14));
                        graph.DrawLines(pen, new Point[] { new Point(ui.U(22), ui.U(20)),
                            new Point(ui.U(44), ui.U(20)), new Point(ui.U(44), ui.U(35)) });
                        graph.DrawLines(pen, new Point[] { new Point(ui.U(26), ui.U(16)),
                            new Point(ui.U(48), ui.U(16)), new Point(ui.U(48), ui.U(31)) });
                    }
                    else
                    {
                        graph.DrawRectangle(pen, ui.Rect(19, 18, 28, 19));
                        graph.DrawLine(pen, ui.U(33), ui.U(18), ui.U(33), ui.U(37));
                    }
                }
                TextRenderer.DrawText(graph, Text, Font, ui.Rect(60, 12, 250, 30), color, OneLine);
                Color caption = !Enabled ? Unavailable : Muted;
                string first = hasHsf ? T("Две камеры и генерация кадров", "Two views and frame generation") :
                    T("Две камеры и независимое управление", "Two views and independent controls");
                string second = hasHsf ? T("Нужна видеокарта NVIDIA RTX", "Requires an NVIDIA RTX GPU") :
                    T("Без установки графических дополнений", "Adds no graphics components");
                TextRenderer.DrawText(graph, first, details, ui.Rect(20, 48, 334, 21), caption, OneLine);
                TextRenderer.DrawText(graph, second, details, ui.Rect(20, 69, 334, 21), caption, OneLine);
            }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = false; Invalidate(); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
            protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        }

        private readonly LayoutUnits ui = new LayoutUnits();
        private readonly ToolTip tip = new ToolTip { AutoPopDelay = 16000, InitialDelay = 350 };
        private readonly ContextMenuStrip languages = new ContextMenuStrip();
        private readonly Icon appIcon;
        private readonly Panel sheet, entry, status, rail;
        private readonly TextBox directory;
        private readonly Label current, platform, gpu, hint, summary, explain, phase;
        private readonly Label localOnly, antiCheat, folderTitle, profileTitle;
        private readonly UiButton language, browse, inspect, docs, diagnose, verify, remove, close, apply;
        private readonly ProfileTile split, hsf;
        private Operation operation;
        private Scan scan;
        private int progress;
        private string packages;
        private string scanError;
        private Func<string> lastStatus;
        private static string T(string ru, string en) { return I18n.T(ru, en); }
        private static string Msg(string message) { return I18n.Message(message ?? ""); }

        public SetupWindow(string initialRoot, string packages)
        {
            this.packages = packages;
            Text = "ARK SplitScreen Enhanced";
            // Use the installer icon embedded with /win32icon, including after a rename.
            try
            {
                appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch (Exception) { ShowIcon = false; } // A missing shell icon is non-fatal.
            StartPosition = FormStartPosition.CenterScreen;
            sheet = ui.Sheet(this, 824, 598);

            Surface header = new Surface { BackColor = PanelFill };
            ui.Place(sheet, header, 0, 0, 824, 91);
            header.Paint += DrawBrand;
            ui.Caption(header, "ARK SplitScreen Enhanced", 122, 12, 345, 39, 26, true, Heading);
            ui.Caption(header, "v0.2.0   /   Survival Evolved   /   PreAquatica 358.26", 123, 51, 347, 22, 14, false, Muted);
            localOnly = ui.Caption(header, "", 521, 20, 194, 26, 15, true, Amber);
            antiCheat = ui.Caption(header, "", 521, 46, 194, 22, 14, false, Muted);
            language = ui.Button(header, "", Tone.Outline, 721, 25, 74, 40, delegate
            {
                if (operation != Operation.Idle) return;
                languages.Show(language, new Point(language.Width, language.Height), ToolStripDropDownDirection.BelowLeft);
            });
            languages.Font = ui.Type(15, false);
            for (int i = 0; i < I18n.Codes.Length; i++)
            {
                var item = new ToolStripMenuItem(I18n.Names[i]) {
                    Tag = I18n.Codes[i], Padding = new Padding(ui.U(6), ui.U(5), ui.U(12), ui.U(5))
                };
                item.Click += delegate
                {
                    if (operation != Operation.Idle) return;
                    I18n.Code = (string)item.Tag;
                    TranslateWindow();
                };
                languages.Items.Add(item);
            }

            folderTitle = ui.Caption(sheet, "", 28, 104, 255, 25, 16, true, Heading);
            current = ui.Caption(sheet, "", 292, 104, 503, 25, 14, true, Mint);
            current.TextAlign = ContentAlignment.MiddleRight;
            entry = new Surface { BackColor = Input };
            ui.Place(sheet, entry, 28, 137, 526, 40);
            entry.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen p = new Pen(entry.ContainsFocus ? Mint : Line, ui.U(1)))
                    e.Graphics.DrawRectangle(p, 0, 0, entry.Width - 1, entry.Height - 1);
            };
            directory = new TextBox {
                Text = initialRoot ?? "", BorderStyle = BorderStyle.None, BackColor = Input,
                ForeColor = Heading, Font = ui.Type(15, false),
                TabIndex = 0, MaxLength = 1000
            };
            ui.Place(entry, directory, 11, 10, 504, 24);
            directory.Top = (entry.Height - directory.Height) / 2;
            directory.Enter += delegate { entry.Invalidate(); };
            directory.Leave += delegate { entry.Invalidate(); };
            directory.TextChanged += delegate { ClearInspection(); };
            directory.KeyDown += async delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                await ReadGame(true);
            };
            browse = ui.Button(sheet, "", Tone.Outline, 563, 137, 96, 40, BrowseGame);
            inspect = ui.Button(sheet, "", Tone.Outline, 668, 137, 128, 40,
                async delegate { await ReadGame(true); });
            status = new Surface { BackColor = Canvas };
            ui.Place(sheet, status, 28, 184, 768, 48);
            status.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush dot = new SolidBrush(scan == null ? Muted : scan.Supported ? Mint : Amber))
                    e.Graphics.FillEllipse(dot, ui.Rect(1, 8, 8, 8));
            };
            platform = ui.Caption(status, "", 18, 0, 338, 23, 14, true, Heading);
            gpu = ui.Caption(status, "", 358, 0, 409, 23, 14, false, Muted);
            gpu.TextAlign = ContentAlignment.MiddleRight;
            hint = ui.Caption(status, "", 0, 22, 766, 24, 14, false, Muted);

            profileTitle = ui.Caption(sheet, "", 28, 244, 500, 27, 17, true, Heading);
            docs = ui.Button(sheet, "", Tone.Link, 587, 241, 209, 31, ShowSources);
            split = new ProfileTile(ui, false) { Checked = true };
            hsf = new ProfileTile(ui, true);
            ui.Place(sheet, split, 26, 279, 380, 106);
            ui.Place(sheet, hsf, 418, 279, 380, 106);
            split.CheckedChanged += delegate { UpdateControls(); };
            hsf.CheckedChanged += delegate { UpdateControls(); };

            summary = ui.Caption(sheet, "", 28, 398, 768, 24, 15, true, Heading);
            explain = ui.Caption(sheet, "", 28, 423, 768, 24, 14, false, Muted);
            phase = ui.Caption(sheet, "", 28, 466, 768, 25, 14, false, Muted);
            rail = new Surface { BackColor = Line };
            ui.Place(sheet, rail, 28, 498, 768, 4);
            rail.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (SolidBrush bar = new SolidBrush(phase.ForeColor == Red ? Red : Mint))
                    e.Graphics.FillRectangle(bar, 0, 0, rail.Width * progress / 100, rail.Height);
            };

            Panel footer = new Surface { BackColor = PanelFill };
            ui.Place(sheet, footer, 0, 523, 824, 75);
            diagnose = ui.Button(footer, "", Tone.Outline, 28, 16, 130, 43,
                async delegate { await Execute("diagnose"); });
            verify = ui.Button(footer, "", Tone.Outline, 168, 16, 151, 43,
                async delegate { await Execute("verify"); });
            remove = ui.Button(footer, "", Tone.Warning, 326, 16, 115, 43,
                async delegate { await Execute("remove"); });
            close = ui.Button(footer, "", Tone.Quiet, 465, 16, 100, 43, delegate { Close(); });
            apply = ui.Button(footer, "", Tone.Action, 577, 16, 219, 43,
                async delegate { await Execute(Manual ? "import" : hsf.Checked ? "hsf" : "split"); });
            CancelButton = close;
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (operation == Operation.Writing && e.CloseReason == CloseReason.UserClosing)
                    e.Cancel = true;
            };
            TranslateWindow();
            Shown += async delegate
            {
                if (GamePath().Length > 0) await ReadGame(true);
                else directory.Focus();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tip.Dispose(); languages.Dispose(); }
            base.Dispose(disposing);
            if (disposing && appIcon != null) appIcon.Dispose();
        }

        private void DrawBrand(object sender, PaintEventArgs e)
        {
            // A pair of independently clipped camera frames, daytime and night.
            Graphics g = e.Graphics;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen separator = new Pen(Line, ui.U(1)))
            {
                g.DrawLine(separator, 0, ui.U(90), ui.U(824), ui.U(90));
                g.DrawLine(separator, ui.U(473), ui.U(18), ui.U(473), ui.U(72));
            }
            using (Pen pin = new Pen(Amber, ui.U(2)))
            {
                g.DrawEllipse(pin, ui.Rect(493, 27, 17, 17));
                g.DrawLine(pin, ui.U(501.5f), ui.U(31), ui.U(501.5f), ui.U(37));
                g.DrawLine(pin, ui.U(501.5f), ui.U(39), ui.U(501.5f), ui.U(41));
            }
            g.ScaleTransform(ui.U(100) / 100f, ui.U(100) / 100f);
            g.TranslateTransform(28f, 19f);
            for (int i = 0; i < 2; i++)
            {
                g.TranslateTransform(i * 42f, 0);
                GraphicsState scene = g.Save();
                using (GraphicsPath mask = Box(new Rectangle(0, 0, 37, 52), 7))
                using (SolidBrush sun = new SolidBrush(i == 0 ? Color.FromArgb(224, 255, 242) : Mint))
                using (LinearGradientBrush sky = new LinearGradientBrush(new Point(0, 0), new Point(0, 52),
                    i == 0 ? Color.FromArgb(36, 180, 161) : Color.FromArgb(36, 71, 107),
                    i == 0 ? Mint : Color.FromArgb(56, 141, 174)))
                using (SolidBrush ridge = new SolidBrush(i == 0 ? Color.FromArgb(18, 111, 108) : Color.FromArgb(23, 82, 102)))
                using (SolidBrush front = new SolidBrush(Color.FromArgb(10, 48, 61)))
                using (Pen rim = new Pen(i == 0 ? Mint : Color.FromArgb(99, 199, 224), 1.4f))
                {
                    g.SetClip(mask, CombineMode.Intersect);
                    g.FillPath(sky, mask);
                    g.FillEllipse(sun, 8, 8, 10, 10);
                    if (i == 1) g.FillEllipse(sky, 11, 6, 9, 9);
                    g.FillPolygon(ridge, new Point[] { new Point(0, 36), new Point(9, 27), new Point(15, 32),
                        new Point(26, 15 + i * 6), new Point(38, 37), new Point(38, 54), new Point(0, 54) });
                    g.FillPolygon(front, new Point[] { new Point(0, 42), new Point(12, 31 + i * 5), new Point(24, 42),
                        new Point(37, 34), new Point(37, 54), new Point(0, 54) });
                    g.Restore(scene);
                    g.DrawPath(rim, mask);
                }
            }
            g.Restore(saved);
        }

        private string GamePath() { return directory.Text.Trim().Trim('"').Trim(); }
        private bool Manual { get { return scan != null && scan.Manual; } }
        private bool Managed { get { return scan != null && !Manual && (scan.Installed == "hsf" || scan.Installed == "split"); } }
        private static string TitleOf(string mode)
        {
            return mode == "hsf" ? "SplitScreen + HSF" : "SplitScreen";
        }
        private static string Compact(string value)
        {
            return (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        }
        private void SetLabel(Label label, string value)
        {
            label.Text = Compact(value);
            tip.SetToolTip(label, value ?? "");
        }
        // Keep the original result and the selected profile when changing languages.
        private void TranslateWindow()
        {
            language.Text = I18n.Code.Substring(0, 2).ToUpperInvariant() + "  ▾";
            foreach (ToolStripMenuItem item in languages.Items)
            {
                item.Checked = (string)item.Tag == I18n.Code;
                if (item.Checked) language.AccessibleName = T("Язык", "Language") + " · " + item.Text;
            }
            tip.SetToolTip(language, T("Выберите язык мастера", "Select a setup language"));
            localOnly.Text = T("Только локальная игра", "Local play only");
            antiCheat.Text = T("Запуск без BattlEye", "Launch without BattlEye");
            folderTitle.Text = directory.AccessibleName = T("Папка ARK", "ARK folder");
            browse.Text = T("Обзор…", "Browse…");
            inspect.Text = T("Проверить", "Check");
            profileTitle.Text = T("Вариант установки", "Installation profile");
            docs.Text = T("Требования и файлы HSF", "HSF requirements and files");
            diagnose.Text = T("Диагностика", "Diagnostics");
            tip.SetToolTip(diagnose, T("Показать отчёт по выбранной папке.", "Show a report for the selected folder."));
            verify.Text = T("Сверить файлы", "Verify files");
            remove.Text = T("Удалить", "Remove");
            close.Text = T("Закрыть", "Close");
            split.Translate();
            hsf.Translate();
            ShowScan();
            UpdateControls();
            if (lastStatus == null) Ready();
            else SetLabel(phase, lastStatus());
        }

        private void ShowScan()
        {
            if (scan == null)
            {
                SetLabel(current, "");
                SetLabel(gpu, "");
                SetLabel(platform, scanError == null ? T("Клиент не проверен", "Game not checked") :
                    T("Проверка не завершена", "Check incomplete"));
                hint.ForeColor = scanError == null ? Muted : Amber;
                SetLabel(hint, scanError == null ?
                    T("Выберите папку ARK или вставьте путь к ShooterGame.exe и нажмите «Проверить».",
                      "Select your ARK folder or paste the path to ShooterGame.exe, then choose Check.") : Msg(scanError));
            }
            else
            {
                SetLabel(platform, Msg(scan.Platform));
                SetLabel(gpu, Msg(scan.Gpu));
                string version = String.IsNullOrWhiteSpace(scan.Version) ? "" : "  ·  " + scan.Version;
                SetLabel(current, Manual ? T("Ручная установка", "Manual installation") + version :
                    Managed ? T("Установлен  ·  ", "Installed  ·  ") + TitleOf(scan.Installed) + version : "");
                hint.ForeColor = scan.Supported || Manual ? Muted : Amber;
                SetLabel(hint, Msg(scan.Hint));
            }
            status.Invalidate();
        }

        private void Report(int percent, Func<string> message, Color color)
        {
            lastStatus = message;
            phase.ForeColor = color;
            SetLabel(phase, message());
            progress = Math.Max(0, Math.Min(100, percent));
            rail.Invalidate();
        }

        private void Ready()
        {
            Report(0, () => T("Перед установкой закройте ARK.", "Close ARK before installing."), Muted);
        }

        private void ClearInspection()
        {
            scan = null;
            scanError = null;
            ShowScan();
            Ready();
            UpdateControls();
        }

        private void UpdateControls()
        {
            bool idle = operation == Operation.Idle;
            bool valid = scan != null && scan.Supported;
            string selected = hsf.Checked ? "hsf" : "split";
            bool restore = Managed && scan.Installed == selected;
            bool noRtx = scan != null && !scan.Rtx;

            directory.ReadOnly = !idle;
            language.Enabled = browse.Enabled = docs.Enabled = idle;
            inspect.Enabled = diagnose.Enabled = idle && GamePath().Length > 0;
            close.Enabled = operation != Operation.Writing;
            verify.Visible = remove.Visible = Managed;
            verify.Enabled = remove.Enabled = idle && Managed;
            split.Enabled = idle && !Manual;
            hsf.Enabled = idle && !Manual && !noRtx;
            apply.Enabled = idle && (Manual || (valid && (!hsf.Checked || !noRtx)));
            if (Manual)
            {
                apply.Text = T("Импортировать", "Import");
                tip.SetToolTip(apply, T("Принять SplitScreen под управление мастера.", "Manage this SplitScreen installation with Setup."));
                summary.Text = T("Импортируется только SplitScreen. Сторонний HSF останется без изменений.",
                    "Only SplitScreen will be imported. Any separate HSF installation will be left intact.");
                explain.Text = T("При удалении через мастер вернётся исходная ручная установка.",
                    "Removing the mod through Setup will restore your original manual installation.");
                return;
            }
            apply.Text = restore && scan.Upgrade ? T("Обновить", "Update") :
                restore ? T("Восстановить", "Repair") : (Managed ? T("Сменить вариант", "Switch profile") : T("Установить", "Install"));
            if (restore && !scan.Upgrade) tip.SetToolTip(apply, T("Проверить установку и восстановить недостающие файлы.", "Check this installation and restore missing files."));
            else tip.SetToolTip(apply, apply.Text + " · " + TitleOf(selected));
            summary.ForeColor = Heading;
            explain.ForeColor = Muted;

            if (hsf.Checked)
            {
                summary.Text = "HSF 0.13  ·  ReShade 6.8 Full Add-On  ·  iMMERSE LaunchPad";
                explain.Text = T("Для Direct3D 11 нужен оконный режим. На RTX 20 и 30 генерация кадров экспериментальная.", "Direct3D 11 requires windowed mode. Frame generation is experimental on RTX 20 and 30 series GPUs.");
            }
            else if (Managed && scan.Installed == "hsf")
            {
                summary.Text = T("Переход на базовую установку", "Switching to the base profile");
                explain.Text = T("Мастер уберёт графические компоненты этого профиля и сохранит настройки в резервной копии.", "Setup will remove the graphics components it installed for this profile and back up your settings.");
            }
            else
            {
                summary.Text = T("Мастер сохранит копию заменяемых файлов и настроит разделение экрана.", "Setup will back up files before replacing them and enable split-screen play.");
                explain.Text = noRtx && valid ? T("NVIDIA RTX не обнаружена. Для этого компьютера доступен только SplitScreen.", "No NVIDIA RTX GPU detected. Only SplitScreen is available on this PC.") :
                    T("Миры, персонажи и содержимое обелисков останутся на месте.", "Worlds, survivors and obelisk data will stay in place.");
            }
        }

        private async void BrowseGame(object sender, EventArgs e)
        {
            using (FolderBrowserDialog picker = new FolderBrowserDialog())
            {
                picker.Description = T("Укажите папку ARK, ShooterGame или Win64", "Choose the ARK, ShooterGame or Win64 folder");
                picker.ShowNewFolderButton = false;
                string path = GamePath();
                if (path.Length > 0 && Directory.Exists(path)) picker.SelectedPath = path;
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                directory.Text = picker.SelectedPath;
            }
            await ReadGame(true);
        }

        private async Task ReadGame(bool notify)
        {
            string path = GamePath();
            if (operation != Operation.Idle || path.Length == 0) return;
            operation = Operation.Reading;
            scan = null;
            scanError = null;
            SetLabel(current, "");
            SetLabel(gpu, "");
            SetLabel(hint, "");
            SetLabel(platform, T("Идёт проверка игры…", "Checking game…"));
            status.Invalidate();
            UpdateControls();
            Report(12, () => T("Определение версии клиента и видеокарты…", "Detecting game version and graphics card…"), Muted);
            try
            {
                Scan result = await Task.Run(delegate { return Engine.Inspect(path); });
                if (IsDisposed || Disposing) return;
                if (result == null) throw new InvalidOperationException(T("Не удалось проверить эту папку.", "Could not check this folder."));
                scan = result;
                ShowScan();
                if (Manual || !result.Rtx || result.Installed == "split") split.Checked = true;
                else if (result.Installed == "hsf") hsf.Checked = true;

                if (Manual)
                    Report(0, () => T("Закройте ARK. Для импорта потребуется подтверждение.",
                        "Close ARK. You will be asked to confirm the import."), Amber);
                else if (!result.Supported)
                    Report(0, () => T("Установка недоступна для этого клиента.", "Installation is unavailable for this game client."), Amber);
                else if (Managed && result.Upgrade)
                    Report(0, () => T("Доступна версия 0.2.0. Обновите установленный вариант или выберите другой.",
                        "Version 0.2.0 is available. Update the installed profile or switch to another one."), Mint);
                else if (Managed)
                    Report(0, () => T("Выберите другой вариант или проверьте файлы текущего.",
                        "Switch profiles or check the installed files."), Muted);
                else Ready();
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing) return;
                scan = null;
                scanError = ex.Message;
                ShowScan();
                Report(0, () => T("Уточните путь к игре и повторите проверку.", "Check the game path and try again."), Amber);
                if (notify) Notice(T("Не удалось проверить игру", "Could not check the game"), Msg(scanError), null);
            }
            finally
            {
                operation = Operation.Idle;
                if (!IsDisposed && !Disposing) UpdateControls();
            }
        }

        private async Task Execute(string mode)
        {
            if (operation != Operation.Idle || GamePath().Length == 0) return;
            bool diagnosis = mode == "diagnose";
            bool tools = mode == "verify" || mode == "remove";
            bool import = mode == "import";
            if (!diagnosis)
            {
                if (scan == null || Manual != import) return;
                if (tools ? !Managed : (!import && !scan.Supported)) return;
            }
            if (import && !Notice(T("Импортировать SplitScreen?", "Import SplitScreen?"),
                    T("Мастер сохранит копию ручной установки и возьмёт под управление только SplitScreen.\r\n\r\n",
                      "Setup will back up the manual installation and manage SplitScreen only.\r\n\r\n") +
                    T("HSF не будет установлен. Если вы добавили его отдельно, его файлы останутся на месте.\r\n\r\n",
                      "HSF will not be installed. If you added HSF separately, its files will be left intact.\r\n\r\n") +
                    T("При удалении через мастер вернётся исходная ручная установка.",
                      "Removing the mod through Setup will restore your original manual installation."),
                    T("Импортировать", "Import"))) return;
            if (mode == "hsf" && (!scan.Rtx || !ConfirmSources(true))) return;
            bool strip = mode == "split" && scan.Installed == "hsf";
            if (strip && !Notice(T("Перейти на SplitScreen?", "Switch to SplitScreen?"),
                    T("Мастер уберёт установленные им компоненты HSF. Разделение экрана останется.\r\n\r\n", "Setup will remove the HSF components it installed. SplitScreen will stay enabled.\r\n\r\n") +
                    T("Настройки будут сохранены в резервной копии. Персонажи и данные второго игрока не удаляются.", "Your settings will be backed up. Survivors and player two's data will be preserved."),
                    T("Сменить вариант", "Switch profile"))) return;
            if (mode == "remove" && !Notice(T("Удалить мод и вернуть исходные файлы?", "Uninstall and restore the original files?"),
                    T("Перед удалением верните на карту выгруженных персонажей и существ, заберите вещи из обелиска.\r\n\r\n", "Before removing the mod, download all uploaded survivors and creatures to a map and retrieve your items from the obelisk.\r\n\r\n") +
                    T("Данные второго игрока не удаляются. Без мода его отдельное хранилище может стать недоступно.\r\n\r\n", "Player two's data will be preserved. You may lose access to their separate storage without the mod.\r\n\r\n") +
                    T("Мастер восстановит исходные файлы и настройки. После импорта вернётся ручная установка.", "Setup will restore the original files and settings, including any imported manual installation."),
                    T("Удалить мод", "Uninstall"))) return;

            string target = diagnosis || String.IsNullOrEmpty(scan.Root) ? GamePath() : scan.Root;
            string source = mode == "hsf" ? packages : null;
            Func<string> caption = () => diagnosis ? T("Диагностика завершена", "Diagnostics complete") :
                mode == "verify" ? T("Проверка завершена", "Verification complete") :
                mode == "remove" ? T("Удаление завершено", "Removal complete") :
                import ? T("Импорт завершён", "Import complete") : T("$1 готов", "$1 is ready").Replace("$1", TitleOf(mode));
            string resultMessage = null;
            Exception failure = null;
            operation = Operation.Writing;
            UpdateControls();
            Report(1, () => T("Подготовка…", "Preparing…"), Mint);
            try
            {
                Action<int, string> callback = delegate(int n, string text)
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)delegate
                    {
                        if (operation == Operation.Writing) Report(n, () => Msg(text), Mint);
                    });
                };
                resultMessage = await Task.Run(delegate { return Engine.Run(target, mode, source, callback); });
            }
            catch (Exception ex) { failure = ex; }
            finally
            {
                operation = Operation.Idle;
                if (!IsDisposed && !Disposing) UpdateControls();
            }
            if (IsDisposed || Disposing) return;
            if (failure != null)
            {
                string error = failure.Message;
                Report(0, () => Msg(error), Red);
                Notice(T("Операция не завершена", "Operation incomplete"), Msg(error), null);
                return;
            }
            if (diagnosis)
            {
                Report(100, caption, Mint);
                DiagnosticReport(resultMessage);
                return;
            }

            await ReadGame(false);
            if (IsDisposed || Disposing) return;
            if (scan != null && (scan.Supported || Manual)) Report(100, caption, Mint);
            resultMessage = Msg(resultMessage);
            if (!tools)
                resultMessage = (resultMessage ?? "") + "\r\n\r\n" +
                    T("Откройте ARK без BattlEye и выберите одиночную игру. После появления хоста нажмите Menu или Start на втором геймпаде.", "Launch ARK without BattlEye and choose Single Player. Once the host spawns, press Menu or Start on the second controller.");
            Notice(caption(), String.IsNullOrWhiteSpace(resultMessage) ? caption() : resultMessage.Trim(), null);
        }

        private Form NewDialog(string title, int w, int h, out Panel body)
        {
            Form dialog = new Form {
                Text = "ARK SplitScreen Enhanced", StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false, ShowIcon = false, ShowInTaskbar = false
            };
            body = ui.Sheet(dialog, w, h);
            ui.Caption(body, title, 22, 14, w - 44, 36, 21, true, Heading);
            return dialog;
        }

        private void DiagnosticReport(string report)
        {
            Panel content;
            string title = T("Отчёт диагностики", "Diagnostic report");
            using (Form dialog = NewDialog(title, 724, 476, out content))
            {
                TextBox message = new TextBox {
                    Text = report ?? "", Font = ui.Type(15, false), BackColor = Input, ForeColor = Heading,
                    BorderStyle = BorderStyle.None, Multiline = true, WordWrap = true, ReadOnly = true,
                    AccessibleName = title, ScrollBars = ScrollBars.Vertical
                };
                ui.Place(content, message, 23, 60, 678, 334);
                message.Select(0, 0);
                UiButton copy = ui.Button(content, T("Копировать отчёт", "Copy report"), Tone.Outline, 23, 414, 188, 40,
                    delegate(object sender, EventArgs e)
                    {
                        try
                        {
                            Clipboard.SetText(message.Text);
                            ((UiButton)sender).Text = T("Скопировано", "Copied");
                        }
                        catch (System.Runtime.InteropServices.ExternalException)
                        {
                            message.SelectAll();
                            message.Focus();
                            ((UiButton)sender).Text = T("Нажмите Ctrl+C", "Press Ctrl+C");
                        }
                    });
                copy.Enabled = message.TextLength > 0;
                UiButton done = ui.Button(content, T("Закрыть", "Close"), Tone.Action, 565, 414, 136, 40,
                    delegate { dialog.DialogResult = DialogResult.OK; });
                dialog.CancelButton = done;
                dialog.AcceptButton = done;
                dialog.ShowDialog(this);
            }
        }

        private bool Notice(string title, string body, string confirm)
        {
            Panel content;
            using (Form dialog = NewDialog(title, 570, 306, out content))
            {
                TextBox message = new TextBox {
                    Text = body ?? "", Font = ui.Type(15, false), BackColor = Canvas, ForeColor = Heading,
                    BorderStyle = BorderStyle.None, Multiline = true, WordWrap = true, ReadOnly = true,
                    TabStop = false, ScrollBars = ScrollBars.Vertical
                };
                ui.Place(content, message, 23, 60, 528, 174);
                UiButton cancel = ui.Button(content, confirm == null ? T("Закрыть", "Close") : T("Отмена", "Cancel"),
                    Tone.Outline, confirm == null ? 410 : 222, 248, 136, 40,
                    delegate { dialog.DialogResult = DialogResult.Cancel; });
                dialog.CancelButton = cancel;
                dialog.AcceptButton = cancel;
                if (confirm != null)
                    ui.Button(content, confirm, Tone.Action, 370, 248, 176, 40,
                        delegate { dialog.DialogResult = DialogResult.OK; });
                return dialog.ShowDialog(this) == DialogResult.OK;
            }
        }

        private void ShowSources(object sender, EventArgs e) { ConfirmSources(false); }
        private void WebLink(Panel panel, string title, string url, int x, int w)
        {
            ui.Button(panel, title, Tone.Link, x, 262, w, 33, delegate
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Exception) { MessageBox.Show(panel.FindForm(), url, T("Откройте ссылку в браузере", "Open this link in your browser")); }
            });
        }

        private bool ConfirmSources(bool installing)
        {
            Panel body;
            using (Form dialog = NewDialog("SplitScreen + HSF", 632, 559, out body))
            {
                ui.Caption(body, T("Для генерации кадров нужны три сторонних компонента.", "Frame generation requires three third-party components."),
                    23, 55, 589, 27, 15, true, Heading);
                ui.Caption(body, T("HSF 0.13 от Capt-Hunter, ReShade 6.8 Full Add-On и iMMERSE LaunchPad.\r\n", "HSF 0.13 by Capt-Hunter, ReShade 6.8 Full Add-On and iMMERSE LaunchPad.\r\n") +
                    T("На Direct3D 11 используйте окно без рамки или оконный режим. HSF показывает промежуточные кадры через hsf-dlssg-helper64.exe.",
                      "Use windowed or borderless mode with Direct3D 11. HSF uses hsf-dlssg-helper64.exe to display generated frames."),
                    23, 83, 590, 72, 15, false, Muted);
                ui.Caption(body, T("Только локальная игра без BattlEye. На RTX 20 и 30 режим экспериментальный.", "Local play without BattlEye only. Experimental on RTX 20 and 30 series GPUs."),
                    23, 162, 595, 28, 14, true, Amber);
                ui.Caption(body, T("HSF предоставляется для некоммерческого использования. Полная версия ReShade для дополнений не подписана. Перед установкой ознакомьтесь с условиями и источниками файлов.",
                    "HSF is for non-commercial use only. The Full Add-On build of ReShade is unsigned. Review the licenses and download sources before installing these components."),
                    23, 190, 590, 70, 15, false, Heading);
                WebLink(body, T("Условия HSF", "HSF license"), "https://github.com/Capt-Hunter/HSF/blob/v0.13/LICENSE", 12, 118);
                WebLink(body, "HSF 0.13", "https://github.com/Capt-Hunter/HSF/releases/tag/v0.13", 138, 94);
                WebLink(body, "ReShade", "https://reshade.me/", 252, 92);
                WebLink(body, "iMMERSE", "https://github.com/martymcmodding/iMMERSE", 364, 94);
                WebLink(body, T("Условия iMMERSE", "iMMERSE license"), "https://github.com/martymcmodding/iMMERSE/blob/main/LICENSE", 459, 165);

                string selected = packages;
                ui.Caption(body, T("Источник файлов", "File source"), 23, 305, 312, 28, 16, true, Heading);
                Label sourceType = ui.Caption(body, "", 23, 338, 576, 26, 14, true, Mint);
                Label sourceHint = ui.Caption(body, "", 23, 369, 585, 47, 14, false, Muted);
                UiButton choose = ui.Button(body, T("Выбрать папку…", "Choose folder…"), Tone.Outline, 23, 425, 157, 36,
                    delegate
                    {
                        using (FolderBrowserDialog picker = new FolderBrowserDialog())
                        {
                            picker.Description = T("Нужны HSF-0.13.zip, iMMERSE.zip и ReShade_Setup_6.8.0_Addon.exe", "Select a folder with HSF-0.13.zip, iMMERSE.zip and ReShade_Setup_6.8.0_Addon.exe");
                            picker.ShowNewFolderButton = false;
                            if (!String.IsNullOrEmpty(selected)) picker.SelectedPath = selected;
                            if (picker.ShowDialog(dialog) == DialogResult.OK)
                                selected = picker.SelectedPath;
                        }
                    });
                UiButton online = ui.Button(body, T("Из интернета", "Use internet"), Tone.Quiet, 193, 425, 136, 36,
                    delegate { selected = null; });
                UiButton cancel = ui.Button(body, T("Отмена", "Cancel"), Tone.Quiet, 208, 493, 115, 44,
                    delegate { dialog.DialogResult = DialogResult.Cancel; });
                UiButton ok = ui.Button(body, T("Сохранить выбор", "Save selection"), Tone.Action, 335, 493, 273, 44,
                    delegate { dialog.DialogResult = DialogResult.OK; });
                dialog.CancelButton = cancel;
                dialog.AcceptButton = cancel;

                Action refresh = delegate
                {
                    bool useLocal = !String.IsNullOrEmpty(selected);
                    sourceType.Text = useLocal ? selected : T("Загрузка с официальных сайтов", "Download from official websites");
                    sourceHint.Text = useLocal ?
                        T("Не распаковывайте HSF-0.13.zip, iMMERSE.zip и ReShade_Setup_6.8.0_Addon.exe.\r\n", "Leave HSF-0.13.zip, iMMERSE.zip and ReShade_Setup_6.8.0_Addon.exe as is.\r\n") +
                        T("Мастер проверит контрольные суммы файлов.", "Setup will verify their checksums.") :
                        T("Мастер получит компоненты через HTTPS и проверит контрольные суммы.\r\n", "Setup will download the files via HTTPS and verify their checksums.\r\n") +
                        T("Если файлы уже скачаны, можно указать папку с ними.", "If you already have the files, select their folder.");
                    online.Enabled = useLocal;
                    if (installing)
                        ok.Text = useLocal ? T("Согласен, установить", "Agree and install") : T("Согласен, скачать и установить", "Agree, download and install");
                };
                choose.Click += delegate { refresh(); };
                online.Click += delegate { refresh(); };
                refresh();
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                packages = selected;
                return true;
            }
        }
    }
}
