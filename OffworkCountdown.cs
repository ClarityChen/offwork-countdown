using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace OffworkCountdown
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

    public class Settings
    {
        public int OffHour;
        public int OffMinute;
        public int StartHour;
        public int StartMinute;
        public double MonthlySalary;
        public int WorkDays;
        public bool WorkdayOnly;
        public bool SettingsOpen;
        public bool LightMode;
        public bool PetEnabled;
        public string WaterDate;
        public int WaterMl;
        public int? Left;
        public int? Top;

        public Settings()
        {
            OffHour = 18;
            OffMinute = 0;
            StartHour = 9;
            StartMinute = 0;
            MonthlySalary = 0;
            WorkDays = 22;
            WorkdayOnly = true;
            SettingsOpen = false;
            LightMode = false;
            PetEnabled = true;
            WaterDate = string.Empty;
            WaterMl = 0;
            Left = null;
            Top = null;
        }

        private static string GetPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OffworkCountdownWidget.ini");
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string path = GetPath();
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path);
                    foreach (string raw in lines)
                    {
                        string line = raw.Trim();
                        int idx = line.IndexOf('=');
                        if (idx > 0)
                        {
                            Apply(s, line.Substring(0, idx), line.Substring(idx + 1));
                        }
                    }
                }
            }
            catch
            {
            }
            return s;
        }

        private static void Apply(Settings s, string key, string val)
        {
            int i;
            double d;
            bool b;

            switch (key)
            {
                case "OffHour": if (int.TryParse(val, out i)) s.OffHour = i; break;
                case "OffMinute": if (int.TryParse(val, out i)) s.OffMinute = i; break;
                case "StartHour": if (int.TryParse(val, out i)) s.StartHour = i; break;
                case "StartMinute": if (int.TryParse(val, out i)) s.StartMinute = i; break;
                case "MonthlySalary": if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) s.MonthlySalary = d; break;
                case "WorkDays": if (int.TryParse(val, out i)) s.WorkDays = i; break;
                case "WorkdayOnly": if (bool.TryParse(val, out b)) s.WorkdayOnly = b; break;
                case "SettingsOpen": if (bool.TryParse(val, out b)) s.SettingsOpen = b; break;
                case "LightMode": if (bool.TryParse(val, out b)) s.LightMode = b; break;
                case "PetEnabled": if (bool.TryParse(val, out b)) s.PetEnabled = b; break;
                case "WaterDate": s.WaterDate = val; break;
                case "WaterMl": if (int.TryParse(val, out i)) s.WaterMl = i; break;
                case "Left": if (int.TryParse(val, out i)) s.Left = i; break;
                case "Top": if (int.TryParse(val, out i)) s.Top = i; break;
            }
        }

        public void Save()
        {
            try
            {
                string[] lines = new string[]
                {
                    "OffHour=" + OffHour.ToString(CultureInfo.InvariantCulture),
                    "OffMinute=" + OffMinute.ToString(CultureInfo.InvariantCulture),
                    "StartHour=" + StartHour.ToString(CultureInfo.InvariantCulture),
                    "StartMinute=" + StartMinute.ToString(CultureInfo.InvariantCulture),
                    "MonthlySalary=" + MonthlySalary.ToString(CultureInfo.InvariantCulture),
                    "WorkDays=" + WorkDays.ToString(CultureInfo.InvariantCulture),
                    "WorkdayOnly=" + WorkdayOnly.ToString(CultureInfo.InvariantCulture),
                    "SettingsOpen=" + SettingsOpen.ToString(CultureInfo.InvariantCulture),
                    "LightMode=" + LightMode.ToString(CultureInfo.InvariantCulture),
                    "PetEnabled=" + PetEnabled.ToString(CultureInfo.InvariantCulture),
                    "WaterDate=" + (WaterDate == null ? string.Empty : WaterDate),
                    "WaterMl=" + WaterMl.ToString(CultureInfo.InvariantCulture),
                    "Left=" + (Left.HasValue ? Left.Value.ToString(CultureInfo.InvariantCulture) : string.Empty),
                    "Top=" + (Top.HasValue ? Top.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)
                };
                File.WriteAllLines(GetPath(), lines, System.Text.Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    public class MainForm : Form
    {
        private class FloatItem
        {
            public Label Label;
            public DateTime Start;
            public double StartY;
            public double EndY;
            public Color BaseColor;
        }

        private Settings state;
        private Label titleLabel;
        private Label countdownLabel;
        private Label targetLabel;
        private Label earnedLabel;
        private Label reminderLabel;
        private Label statusLabel;
        private Label encourageLabel;
        private Label holidayLabel;
        private Label waterLabel;
        private Label sittingLabel;
        private Label convertLabel;
        private Label salaryLabel;
        private Label startLabel;
        private Label timeLabel;
        private Button settingsBtn;
        private Button themeBtn;
        private Button closeBtn;
        private Panel settingsPanel;
        private TextBox salaryBox;
        private TextBox startBox;
        private TextBox timeBox;
        private CheckBox workdayBox;
        private CheckBox petBox;
        private Label petStatusLabel;
        private System.Windows.Forms.Timer timer;
        private System.Windows.Forms.Timer animationTimer;
        private List<FloatItem> floatLabels;
        private bool dragging;
        private Point dragOffset;
        private bool overtimeMode;
        private DateTime overtimeStart;
        private const int SittingMinutes = 40;
        private const int SittingShowSeconds = 180;
        private const int WaterMinutes = 20;
        private const int WaterShowSeconds = 30;
        private const int WaterDailyTarget = 1500;
        private int sittingCycle;
        private DateTime sittingUntil = DateTime.MinValue;
        private int waterCycle;
        private int waterAmount;
        private DateTime waterUntil = DateTime.MinValue;
        private Random waterRandom = new Random();
        private bool remindersPrimed;
        private const int ConvertMinutes = 10;
        private int convertIndex = -1;
        private DateTime convertNext = DateTime.MinValue;

        private const string PetUrl = "http://127.0.0.1:27420/hook";
        private const string PetSource = "下班倒计时";
        private string petStatus;
        private string petLastSay;
        private DateTime petLastSayAt = DateTime.MinValue;
        private volatile string petReply = "未连接";
        private int petFailures;
        private DateTime petRetryAfter = DateTime.MinValue;
        private DateTime petLastSendAt = DateTime.MinValue;

        public MainForm()
        {
            state = Settings.Load();
            floatLabels = new List<FloatItem>();

            Text = "下班倒计时";
            Width = 300;
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = true;
            MinimizeBox = false;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(34, 37, 42);
            ForeColor = Color.FromArgb(244, 241, 234);

            if (state.Left.HasValue && state.Top.HasValue)
            {
                Left = state.Left.Value;
                Top = state.Top.Value;
            }
            else
            {
                Left = 80;
                Top = 80;
            }

            BuildControls();
            ApplyTheme();
            ClampToScreen();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += OnTick;
            timer.Start();

            animationTimer = new System.Windows.Forms.Timer();
            animationTimer.Interval = 30;
            animationTimer.Tick += OnAnimationTick;
            animationTimer.Start();

            UpdateDisplay();
        }

        private void ClampToScreen()
        {
            Rectangle wa = Screen.FromPoint(new Point(Left + 10, Top + 10)).WorkingArea;
            if (Left + Width > wa.Right)
            {
                Left = Math.Max(wa.Left, wa.Right - Width);
            }
            if (Top + Height > wa.Bottom)
            {
                Top = Math.Max(wa.Top, wa.Bottom - Height);
            }
            if (Left < wa.Left)
            {
                Left = wa.Left;
            }
            if (Top < wa.Top)
            {
                Top = wa.Top;
            }
        }

        private void BuildControls()
        {
            titleLabel = MakeLabel("下班倒计时", new Point(8, 4), new Size(150, 22), Color.FromArgb(244, 241, 234), new Font("Microsoft YaHei", 9.5f, FontStyle.Bold), ContentAlignment.MiddleLeft);

            settingsBtn = new Button();
            settingsBtn.Text = "⚙";
            settingsBtn.Location = new Point(275, 2);
            settingsBtn.Size = new Size(28, 22);
            settingsBtn.FlatStyle = FlatStyle.Flat;
            settingsBtn.BackColor = Color.FromArgb(43, 47, 53);
            settingsBtn.ForeColor = Color.FromArgb(169, 164, 154);
            settingsBtn.FlatAppearance.BorderSize = 0;
            settingsBtn.Font = new Font("Segoe UI Symbol", 11);
            settingsBtn.Click += OnSettingsClick;

            themeBtn = new Button();
            themeBtn.Location = new Point(239, 2);
            themeBtn.Size = new Size(28, 22);
            themeBtn.FlatStyle = FlatStyle.Flat;
            themeBtn.FlatAppearance.BorderSize = 0;
            themeBtn.BackColor = Color.FromArgb(43, 47, 53);
            themeBtn.Click += OnThemeClick;
            themeBtn.Paint += OnThemePaint;

            closeBtn = new Button();
            closeBtn.Text = "×";
            closeBtn.Location = new Point(304, 2);
            closeBtn.Size = new Size(24, 22);
            closeBtn.FlatStyle = FlatStyle.Flat;
            closeBtn.BackColor = Color.Transparent;
            closeBtn.ForeColor = Color.FromArgb(169, 164, 154);
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.Font = new Font("Microsoft YaHei", 11);
            closeBtn.Click += delegate { Close(); };

            countdownLabel = MakeLabel("00:00:00", new Point(8, 24), new Size(316, 36), Color.FromArgb(255, 209, 102), new Font("Consolas", 16, FontStyle.Bold), ContentAlignment.MiddleCenter);
            targetLabel = MakeLabel("距离 --:-- 下班", new Point(8, 60), new Size(316, 14), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8f), ContentAlignment.MiddleCenter);

            earnedLabel = MakeLabel("今日已赚 -- 元", new Point(8, 102), new Size(180, 18), Color.FromArgb(244, 241, 234), new Font("Microsoft YaHei", 8.5f, FontStyle.Bold), ContentAlignment.MiddleLeft);
            earnedLabel.AutoEllipsis = true;
            convertLabel = MakeLabel("", new Point(8, 120), new Size(180, 16), Color.FromArgb(180, 220, 160), new Font("Microsoft YaHei", 8f), ContentAlignment.MiddleLeft);
            convertLabel.AutoEllipsis = true;
            statusLabel = MakeLabel("--", new Point(196, 102), new Size(128, 18), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8.5f), ContentAlignment.MiddleLeft);
            holidayLabel = MakeLabel("距下一个法定节假日 -- 天", new Point(196, 120), new Size(128, 16), Color.FromArgb(255, 176, 66), new Font("Microsoft YaHei", 8.5f), ContentAlignment.MiddleLeft);

            waterLabel = MakeLabel("今日饮水 0/1500 ml", new Point(8, 140), new Size(180, 16), Color.FromArgb(120, 190, 255), new Font("Microsoft YaHei", 8f, FontStyle.Bold), ContentAlignment.MiddleLeft);
            waterLabel.AutoEllipsis = true;
            sittingLabel = MakeLabel("久坐 --", new Point(196, 140), new Size(128, 16), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8f), ContentAlignment.MiddleLeft);

            reminderLabel = MakeLabel("", new Point(8, 158), new Size(316, 16), Color.FromArgb(255, 176, 66), new Font("Microsoft YaHei", 8.5f, FontStyle.Bold), ContentAlignment.MiddleCenter);
            reminderLabel.Visible = false;
            encourageLabel = MakeLabel("", new Point(8, 176), new Size(316, 16), Color.FromArgb(180, 220, 160), new Font("Microsoft YaHei", 8f), ContentAlignment.MiddleCenter);

            settingsPanel = new Panel();
            settingsPanel.Location = new Point(8, 196);
            settingsPanel.Size = new Size(316, 104);
            settingsPanel.BackColor = Color.Transparent;
            settingsPanel.Visible = state.SettingsOpen;

            salaryLabel = MakeLabel("月薪(元)", new Point(0, 8), new Size(58, 22), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8.5f), ContentAlignment.MiddleLeft);
            salaryBox = MakeTextBox(new Point(58, 4), new Size(84, 26), state.MonthlySalary.ToString("0.##", CultureInfo.InvariantCulture));

            startLabel = MakeLabel("上班时间", new Point(148, 8), new Size(56, 22), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8.5f), ContentAlignment.MiddleLeft);
            startBox = MakeTextBox(new Point(202, 4), new Size(78, 26), FormatTime(state.StartHour, state.StartMinute));

            timeLabel = MakeLabel("下班时间", new Point(0, 44), new Size(58, 22), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8.5f), ContentAlignment.MiddleLeft);
            timeBox = MakeTextBox(new Point(58, 40), new Size(84, 26), FormatTime(state.OffHour, state.OffMinute));

            workdayBox = new CheckBox();
            workdayBox.Text = "仅计算工作日";
            workdayBox.Location = new Point(202, 44);
            workdayBox.AutoSize = true;
            workdayBox.Font = new Font("Microsoft YaHei", 8.5f);
            workdayBox.Checked = state.WorkdayOnly;
            workdayBox.ForeColor = Color.FromArgb(169, 164, 154);
            workdayBox.BackColor = Color.Transparent;
            workdayBox.CheckedChanged += delegate
            {
                state.WorkdayOnly = workdayBox.Checked;
                SaveState();
                UpdateDisplay();
            };

            petBox = new CheckBox();
            petBox.Text = "联动 KuroCat 桌宠";
            petBox.Location = new Point(0, 76);
            petBox.AutoSize = true;
            petBox.Font = new Font("Microsoft YaHei", 8.5f);
            petBox.Checked = state.PetEnabled;
            petBox.ForeColor = Color.FromArgb(169, 164, 154);
            petBox.BackColor = Color.Transparent;
            petBox.CheckedChanged += delegate
            {
                state.PetEnabled = petBox.Checked;
                petStatus = null;
                SaveState();
                UpdateDisplay();
            };

            petStatusLabel = MakeLabel("桌宠：未连接", new Point(150, 76), new Size(166, 18), Color.FromArgb(169, 164, 154), new Font("Microsoft YaHei", 8f), ContentAlignment.MiddleLeft);
            petStatusLabel.AutoEllipsis = true;

            settingsPanel.Controls.Add(salaryLabel);
            settingsPanel.Controls.Add(salaryBox);
            settingsPanel.Controls.Add(startLabel);
            settingsPanel.Controls.Add(startBox);
            settingsPanel.Controls.Add(timeLabel);
            settingsPanel.Controls.Add(timeBox);
            settingsPanel.Controls.Add(workdayBox);
            settingsPanel.Controls.Add(petBox);
            settingsPanel.Controls.Add(petStatusLabel);

            Controls.Add(titleLabel);
            Controls.Add(themeBtn);
            Controls.Add(settingsBtn);
            Controls.Add(closeBtn);
            Controls.Add(countdownLabel);
            Controls.Add(targetLabel);
            Controls.Add(earnedLabel);
            Controls.Add(convertLabel);
            Controls.Add(statusLabel);
            Controls.Add(holidayLabel);
            Controls.Add(waterLabel);
            Controls.Add(sittingLabel);
            Controls.Add(reminderLabel);
            Controls.Add(encourageLabel);
            Controls.Add(settingsPanel);

            ClientSize = state.SettingsOpen ? new Size(332, 308) : new Size(332, 200);

            salaryBox.LostFocus += delegate { ApplySalary(); };
            salaryBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Return) ApplySalary(); };

            startBox.LostFocus += delegate { ApplyStartTime(); };
            startBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Return) ApplyStartTime(); };

            timeBox.LostFocus += delegate { ApplyOffTime(); };
            timeBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Return) ApplyOffTime(); };

            AddDrag(titleLabel);
            AddDrag(countdownLabel);
            AddDrag(targetLabel);
            AddDrag(earnedLabel);
            AddDrag(reminderLabel);
            AddDrag(statusLabel);
            AddDrag(waterLabel);
            AddDrag(sittingLabel);
            AddDrag(convertLabel);
            AddDrag(encourageLabel);
            AddDrag(holidayLabel);
            AddDrag(settingsPanel);

            FormClosing += delegate { SaveState(); };
        }

        private Label MakeLabel(string text, Point location, Size size, Color foreColor, Font font, ContentAlignment alignment)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = location;
            label.Size = size;
            label.ForeColor = foreColor;
            label.Font = font;
            label.BackColor = Color.Transparent;
            label.TextAlign = alignment;
            return label;
        }

        private TextBox MakeTextBox(Point location, Size size, string text)
        {
            TextBox box = new TextBox();
            box.Location = location;
            box.Size = size;
            box.BackColor = Color.FromArgb(43, 47, 53);
            box.ForeColor = Color.FromArgb(244, 241, 234);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Text = text;
            return box;
        }

        private void AddDrag(Control control)
        {
            control.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragOffset = new Point(e.X, e.Y);
                }
            };

            control.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (dragging)
                {
                    Left = e.X + Left - dragOffset.X;
                    Top = e.Y + Top - dragOffset.Y;
                }
            };

            control.MouseUp += delegate
            {
                dragging = false;
                SaveState();
            };
        }

        private void OnTick(object sender, EventArgs e)
        {
            UpdateDisplay();
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            state.SettingsOpen = !state.SettingsOpen;
            settingsPanel.Visible = state.SettingsOpen;
            ClientSize = state.SettingsOpen ? new Size(332, 308) : new Size(332, 200);
            SaveState();
        }

        private void OnThemeClick(object sender, EventArgs e)
        {
            state.LightMode = !state.LightMode;
            SaveState();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            Color back;
            Color fore;
            Color button;
            Color muted;
            Color boxBack;
            Color boxFore;
            Color accent;

            if (state.LightMode)
            {
                back = Color.FromArgb(245, 246, 248);
                fore = Color.FromArgb(38, 41, 47);
                button = Color.FromArgb(232, 236, 241);
                muted = Color.FromArgb(92, 97, 107);
                boxBack = Color.White;
                boxFore = Color.FromArgb(38, 41, 47);
                accent = Color.FromArgb(217, 119, 6);
            }
            else
            {
                back = Color.FromArgb(34, 37, 42);
                fore = Color.FromArgb(244, 241, 234);
                button = Color.FromArgb(43, 47, 53);
                muted = Color.FromArgb(169, 164, 154);
                boxBack = Color.FromArgb(43, 47, 53);
                boxFore = Color.FromArgb(244, 241, 234);
                accent = Color.FromArgb(255, 209, 102);
            }

            BackColor = back;
            ForeColor = fore;
            titleLabel.ForeColor = fore;
            targetLabel.ForeColor = muted;
            earnedLabel.ForeColor = fore;
            reminderLabel.ForeColor = Color.FromArgb(255, 145, 30);
            countdownLabel.ForeColor = accent;
            statusLabel.ForeColor = muted;
            sittingLabel.ForeColor = muted;
            waterLabel.ForeColor = state.LightMode ? Color.FromArgb(21, 101, 192) : Color.FromArgb(120, 190, 255);
            convertLabel.ForeColor = state.LightMode ? Color.FromArgb(120, 110, 20) : Color.FromArgb(214, 196, 120);
            encourageLabel.ForeColor = state.LightMode ? Color.FromArgb(46, 125, 86) : Color.FromArgb(180, 220, 160);
            holidayLabel.ForeColor = state.LightMode ? Color.FromArgb(196, 112, 12) : Color.FromArgb(255, 176, 66);
            salaryLabel.ForeColor = muted;
            startLabel.ForeColor = muted;
            timeLabel.ForeColor = muted;

            settingsBtn.BackColor = button;
            settingsBtn.ForeColor = muted;
            themeBtn.BackColor = button;
            themeBtn.ForeColor = muted;
            closeBtn.BackColor = Color.Transparent;
            closeBtn.ForeColor = muted;

            salaryBox.BackColor = boxBack;
            salaryBox.ForeColor = boxFore;
            startBox.BackColor = boxBack;
            startBox.ForeColor = boxFore;
            timeBox.BackColor = boxBack;
            timeBox.ForeColor = boxFore;
            workdayBox.ForeColor = muted;

            themeBtn.Invalidate();
        }

        private void OnThemePaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color moon = state.LightMode ? Color.FromArgb(80, 85, 95) : Color.FromArgb(244, 241, 234);
            Color sun = Color.FromArgb(255, 193, 7);
            int cx = 17;
            int cy = 14;
            int r = 8;
            Rectangle circle = new Rectangle(cx - r, cy - r, r * 2, r * 2);

            using (Region left = new Region(new Rectangle(0, 0, 17, 28)))
            using (Region right = new Region(new Rectangle(17, 0, 17, 28)))
            {
                g.Clip = left;
                using (Brush moonBrush = new SolidBrush(moon))
                {
                    g.FillEllipse(moonBrush, circle);
                }
                using (Brush bgBrush = new SolidBrush(themeBtn.BackColor))
                {
                    g.FillEllipse(bgBrush, new Rectangle(cx - r + 3, cy - r, r * 2, r * 2));
                }

                g.Clip = right;
                using (Brush sunBrush = new SolidBrush(sun))
                {
                    g.FillEllipse(sunBrush, circle);
                }

                g.ResetClip();
            }
        }

        private void UpdateDisplay()
        {
            DateTime now = DateTime.Now;
            DateTime todayStart = new DateTime(now.Year, now.Month, now.Day, state.StartHour, state.StartMinute, 0);
            DateTime todayEnd = new DateTime(now.Year, now.Month, now.Day, state.OffHour, state.OffMinute, 0);

            if (todayEnd <= todayStart)
            {
                todayEnd = todayStart.AddHours(8);
            }

            bool workdayToday = !state.WorkdayOnly || (now.DayOfWeek != DayOfWeek.Saturday && now.DayOfWeek != DayOfWeek.Sunday);

            overtimeMode = false;
            if (workdayToday && now >= todayEnd)
            {
                overtimeMode = true;
                overtimeStart = todayEnd;
            }
            else if (now < todayStart)
            {
                DateTime prevEnd = todayEnd.AddDays(-1);
                DayOfWeek prevDay = now.AddDays(-1).DayOfWeek;
                bool prevWorkday = !state.WorkdayOnly || (prevDay != DayOfWeek.Saturday && prevDay != DayOfWeek.Sunday);
                if (prevWorkday && now >= prevEnd && (now - prevEnd).TotalHours < 12)
                {
                    overtimeMode = true;
                    overtimeStart = prevEnd;
                }
            }

            if (overtimeMode)
            {
                TimeSpan ot = now - overtimeStart;
                countdownLabel.Text = string.Format("加班 {0:00}:{1:00}:{2:00}", (int)ot.TotalHours, ot.Minutes, ot.Seconds);
                targetLabel.Text = "已过下班时间 " + overtimeStart.ToString("HH:mm") + "，正在加班计时";
            }
            else
            {
                DateTime target = todayEnd;
                if (target <= now)
                {
                    target = target.AddDays(1);
                }

                if (state.WorkdayOnly)
                {
                    while (target.DayOfWeek == DayOfWeek.Saturday || target.DayOfWeek == DayOfWeek.Sunday)
                    {
                        target = target.AddDays(1);
                    }
                }

                TimeSpan diff = target - now;
                DateTime lunchStart = new DateTime(now.Year, now.Month, now.Day, 12, 0, 0);
                DateTime lunchEnd = new DateTime(now.Year, now.Month, now.Day, 13, 30, 0);
                double lunchRemaining = target.Date == now.Date ? OverlapSeconds(now, target, lunchStart, lunchEnd) : 0;
                double remainingSeconds = Math.Max(0, diff.TotalSeconds - lunchRemaining);

                int hours = (int)Math.Floor(remainingSeconds / 3600);
                int minutes = (int)Math.Floor(remainingSeconds / 60) % 60;
                int seconds = (int)Math.Floor(remainingSeconds) % 60;
                countdownLabel.Text = string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds);
                targetLabel.Text = "距离 " + target.ToString("yyyy-MM-dd HH:mm") + " 下班";
            }

            UpdateIncome();
            UpdateReminder();
            UpdateStatus();
            UpdateHoliday();
            PetSync(DateTime.Now);
            if (petStatusLabel != null && petStatusLabel.Visible)
            {
                petStatusLabel.Text = state.PetEnabled ? "桌宠：" + petReply : "桌宠：已关闭";
            }
        }

        private void PetSync(DateTime now)
        {
            if (!state.PetEnabled)
            {
                petStatus = null;
                return;
            }

            string status;
            string text;

            if (state.WorkdayOnly && (now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday))
            {
                status = "waiting";
                text = "周末，先躺一会儿";
            }
            else
            {
                DateTime start = new DateTime(now.Year, now.Month, now.Day, state.StartHour, state.StartMinute, 0);
                DateTime end = new DateTime(now.Year, now.Month, now.Day, state.OffHour, state.OffMinute, 0);
                if (end <= start)
                {
                    end = start.AddHours(8);
                }
                DateTime lunchStart = new DateTime(now.Year, now.Month, now.Day, 12, 0, 0);
                DateTime lunchEnd = new DateTime(now.Year, now.Month, now.Day, 13, 30, 0);

                if (now >= end)
                {
                    status = "done";
                    text = "下班啦，收工！";
                }
                else if (now < start)
                {
                    status = "waiting";
                    text = "还没上班，再眯一会儿";
                }
                else if (now >= lunchStart && now < lunchEnd)
                {
                    status = "waiting";
                    text = "午休中，别打扰我";
                }
                else
                {
                    status = "working";
                    text = "盯着倒计时呢";
                }
            }

            if (status == petStatus)
            {
                if ((DateTime.Now - petLastSendAt).TotalSeconds >= 120)
                {
                    PetSend(status, null);
                }
                return;
            }

            petStatus = status;
            PetSend(status, text);
        }

        private void PetSay(string text)
        {
            if (!state.PetEnabled || string.IsNullOrEmpty(text))
            {
                return;
            }
            if (petLastSay == text && (DateTime.Now - petLastSayAt).TotalSeconds < 10)
            {
                return;
            }
            petLastSay = text;
            petLastSayAt = DateTime.Now;
            PetSend("waiting", text);
        }

        private void PetSend(string status, string text)
        {
            if (!state.PetEnabled || DateTime.Now < petRetryAfter)
            {
                return;
            }

            string json = "{\"status\":\"" + status + "\",\"source\":\"" + PetSource + "\"";
            if (!string.IsNullOrEmpty(text))
            {
                json += ",\"text\":\"" + PetEscape(text) + "\"";
            }
            json += "}";

            petLastSendAt = DateTime.Now;
            string payload = json;
            ThreadPool.QueueUserWorkItem(delegate(object ignored)
            {
                try
                {
                    byte[] data = Encoding.UTF8.GetBytes(payload);
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(PetUrl);
                    request.Method = "POST";
                    request.ContentType = "application/json; charset=utf-8";
                    request.Timeout = 1500;
                    request.ReadWriteTimeout = 1500;
                    request.KeepAlive = false;
                    request.Proxy = null;
                    using (Stream stream = request.GetRequestStream())
                    {
                        stream.Write(data, 0, data.Length);
                    }
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        response.Close();
                    }
                    petFailures = 0;
                    petReply = "已连接";
                }
                catch
                {
                    petFailures++;
                    petReply = "未连接";
                    if (petFailures >= 3)
                    {
                        petRetryAfter = DateTime.Now.AddSeconds(60);
                    }
                }
            });
        }

        private static string PetEscape(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length + 8);
            foreach (char c in text)
            {
                if (c == '"' || c == '\\')
                {
                    sb.Append('\\').Append(c);
                }
                else if (c == '\n')
                {
                    sb.Append("\\n");
                }
                else if (c == '\r')
                {
                    sb.Append("\\r");
                }
                else if (c < ' ')
                {
                    sb.Append(' ');
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private void UpdateHoliday()
        {
            DateTime today = DateTime.Today;
            for (int i = 0; i < Holidays.Length; i++)
            {
                TimeSpan span = Holidays[i].Date.Date - today;
                int days = (int)span.TotalDays;

                if (days == 0)
                {
                    holidayLabel.Text = "今天" + Holidays[i].Name + "，假期快乐";
                    return;
                }

                if (days > 0)
                {
                    holidayLabel.Text = string.Format("距{0} {1} 天", Holidays[i].Name, days);
                    return;
                }
            }

            holidayLabel.Text = "节假日表已到期";
        }

        private class HolidayItem
        {
            public DateTime Date;
            public string Name;

            public HolidayItem(int year, int month, int day, string name)
            {
                Date = new DateTime(year, month, day);
                Name = name;
            }
        }

        private static readonly HolidayItem[] Holidays = new HolidayItem[]
        {
            new HolidayItem(2026, 10, 1, "国庆节"),
            new HolidayItem(2027, 1, 1, "元旦"),
            new HolidayItem(2027, 2, 5, "春节"),
            new HolidayItem(2027, 4, 5, "清明节"),
            new HolidayItem(2027, 5, 1, "劳动节"),
            new HolidayItem(2027, 6, 9, "端午节"),
            new HolidayItem(2027, 9, 15, "中秋节"),
            new HolidayItem(2027, 10, 1, "国庆节"),
            new HolidayItem(2028, 1, 1, "元旦"),
            new HolidayItem(2028, 1, 25, "春节")
        };

        private void UpdateStatus()
        {
            DateTime now = DateTime.Now;
            DayOfWeek day = now.DayOfWeek;
            string weekName = GetShortWeekdayName(day);

            if (day == DayOfWeek.Saturday || day == DayOfWeek.Sunday)
            {
                statusLabel.Text = weekName + " · 周末";
            }
            else
            {
                int workdaysToWeekend = (int)DayOfWeek.Friday - (int)day;
                statusLabel.Text = string.Format("{0} · 距周末 {1} 天", weekName, workdaysToWeekend);
            }

            encourageLabel.Text = GetDailyQuote(now);
        }

        private string GetDailyQuote(DateTime now)
        {
            for (int i = 0; i < Holidays.Length; i++)
            {
                if (Holidays[i].Date.Date == now.Date)
                {
                    return string.Format("今天是{0}，把工作暂时忘掉。", Holidays[i].Name);
                }
            }

            int seed = now.Year * 1000 + now.DayOfYear;
            int index = new Random(seed).Next(0, DailyQuotes.Length);
            return DailyQuotes[index];
        }

        private static readonly string[] DailyQuotes = new string[]
        {
            "今天的会议纪要记录了三个小时里没有人改变想法。",
            "领导说「简单说一下」，我的午休就这么没了。",
            "我已经很努力了，努力到开始怀疑努力的意义。",
            "工资到账那一下，是这三十天里我最像人的时刻。",
            "我妈问我累不累，我说不累，因为累是要花钱治的。",
            "报销单在审批流里走了一个月，比我先下班。",
            "同事说他今天特别忙，我看他一直在回复「收到」。",
            "今天唯一准时到的，是中午的外卖。",
            "KPI 是公司的，脂肪肝是自己的。",
            "我把「马上」理解成今天之内，领导理解成三秒。",
            "会议室没有窗户，可能是为了让我们忘记外面有太阳。",
            "每天早上我都重新规划一遍人生，然后在工位坐下。",
            "下班倒计时是我唯一的信仰，秒针是唯一的良心。",
            "办公室的空调很冷，但没冷过某些反馈。",
            "话术学了三年，还是学不会在群里发「辛苦了」。",
            "年度总结写到「持续成长」，我自己都快信了。",
            "周六醒来第一件事是确认不用上班，第二件事是失落。",
            "我的加班时长，比我的年假忠诚多了。",
            "系统又崩了，但我的表情没有。",
            "买了一杯咖啡，喝完还是困，只是更贵地困。",
            "写周报才发现，这周我唯一完成的事是活着。",
            "绩效考核是个谜，谜底每年都不一样。",
            "工位的绿萝活下来了，我替它骄傲，也替自己惭愧。",
            "我说「没问题」，其实问题很大，只是不归我解决。",
            "显示器关了，脑子还开着，这算加班吗。",
            "打车回家那二十分钟，是一天里最自由的时刻。",
            "年会抽奖，我抽到了明年继续。",
            "越来越熟练地写「感谢领导栽培」，越来越不熟练地笑。",
            "食堂的菜一年没变，我的耐心也是。",
            "工位上贴着「加油」，贴了两年，油没加上，人快没油了。",
            "打卡机比我诚实，它从不问我今天感觉怎么样。",
            "日历上唯一红着的日子，是我请假的那一天。"
        };

        private string GetWeekdayName(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return "星期一";
                case DayOfWeek.Tuesday: return "星期二";
                case DayOfWeek.Wednesday: return "星期三";
                case DayOfWeek.Thursday: return "星期四";
                case DayOfWeek.Friday: return "星期五";
                case DayOfWeek.Saturday: return "星期六";
                default: return "星期日";
            }
        }

        private string GetShortWeekdayName(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return "周一";
                case DayOfWeek.Tuesday: return "周二";
                case DayOfWeek.Wednesday: return "周三";
                case DayOfWeek.Thursday: return "周四";
                case DayOfWeek.Friday: return "周五";
                case DayOfWeek.Saturday: return "周六";
                default: return "周日";
            }
        }

        private void UpdateReminder()
        {
            DateTime now = DateTime.Now;
            string message = null;

            if (now.Hour == 11 && now.Minute == 50)
            {
                message = "午饭时间到！";
            }
            else if (now.Hour == 17 && now.Minute == 50)
            {
                message = "准备下班啦！";
            }

            if (message == null)
            {
                message = GetSittingMessage(now);
            }

            if (message != null)
            {
                PetSay(message);
            }

            UpdateSittingLabel(now, message);

            reminderLabel.Text = message ?? string.Empty;
            reminderLabel.Visible = message != null;

            UpdateWater(now);
        }

        private void UpdateSittingLabel(DateTime now, string message)
        {
            if (message != null)
            {
                sittingLabel.Text = message;
                sittingLabel.ForeColor = Color.FromArgb(255, 176, 66);
                return;
            }

            double workSeconds = GetWorkSecondsForNow(now);
            if (workSeconds < 0)
            {
                sittingLabel.Text = "久坐 --";
                sittingLabel.ForeColor = MutedColor();
                return;
            }

            int mins = (int)(workSeconds % (SittingMinutes * 60)) / 60;
            sittingLabel.Text = string.Format("已坐 {0} 分钟", mins);
            sittingLabel.ForeColor = MutedColor();
        }

        private Color MutedColor()
        {
            return state.LightMode ? Color.FromArgb(92, 97, 107) : Color.FromArgb(169, 164, 154);
        }

        private double GetWorkSecondsForNow(DateTime now)
        {
            if (state.WorkdayOnly && (now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday))
            {
                return -1;
            }

            DateTime start = new DateTime(now.Year, now.Month, now.Day, state.StartHour, state.StartMinute, 0);
            DateTime end = new DateTime(now.Year, now.Month, now.Day, state.OffHour, state.OffMinute, 0);
            if (end <= start)
            {
                end = start.AddHours(8);
            }

            if (now < start || now >= end)
            {
                return -1;
            }

            DateTime lunchStart = new DateTime(now.Year, now.Month, now.Day, 12, 0, 0);
            DateTime lunchEnd = new DateTime(now.Year, now.Month, now.Day, 13, 30, 0);
            double lunchDaily = OverlapSeconds(start, end, lunchStart, lunchEnd);
            double dailySeconds = Math.Max(1, (end - start).TotalSeconds - lunchDaily);
            return GetTodayWorkSeconds(now, start, end, dailySeconds, lunchStart, lunchEnd);
        }

        private string GetSittingMessage(DateTime now)
        {
            double workSeconds = GetWorkSecondsForNow(now);
            if (workSeconds < 0)
            {
                sittingCycle = 0;
                return null;
            }

            int cycle = (int)(workSeconds / (SittingMinutes * 60));
            if (!remindersPrimed)
            {
                sittingCycle = cycle;
                return null;
            }

            if (cycle > sittingCycle)
            {
                sittingCycle = cycle;
                sittingUntil = now.AddSeconds(SittingShowSeconds);
                try
                {
                    System.Media.SystemSounds.Asterisk.Play();
                }
                catch
                {
                }
            }

            if (now < sittingUntil)
            {
                return string.Format("坐满{0}分钟，起来走走", SittingMinutes);
            }
            return null;
        }

        private void UpdateWater(DateTime now)
        {
            string today = now.ToString("yyyy-MM-dd");
            if (state.WaterDate != today)
            {
                state.WaterDate = today;
                state.WaterMl = 0;
                SaveState();
            }

            double workSeconds = GetWorkSecondsForNow(now);
            if (workSeconds < 0)
            {
                waterCycle = 0;
            }
            else
            {
                int cycle = (int)(workSeconds / (WaterMinutes * 60));

                if (!remindersPrimed)
                {
                    waterCycle = cycle;
                }
                else if (cycle > waterCycle && state.WaterMl < WaterDailyTarget)
                {
                    waterCycle = cycle;

                    int remain = WaterDailyTarget - state.WaterMl;
                    int amount = waterRandom.Next(50, 201);
                    if (amount > remain)
                    {
                        amount = remain;
                    }

                    waterAmount = amount;
                    state.WaterMl += amount;
                    waterUntil = now.AddSeconds(WaterShowSeconds);
                    SaveState();

                    try
                    {
                        System.Media.SystemSounds.Beep.Play();
                    }
                    catch
                    {
                    }

                    PetSay(string.Format("喝口水，{0} ml", amount));
                }
            }

            remindersPrimed = true;

            if (state.WaterMl >= WaterDailyTarget)
            {
                waterLabel.Text = string.Format("饮水 {0}/{1} ml 达标", state.WaterMl, WaterDailyTarget);
                return;
            }

            if (now < waterUntil)
            {
                waterLabel.Text = string.Format("喝水 +{0}ml（{1}/{2}）", waterAmount, state.WaterMl, WaterDailyTarget);
            }
            else
            {
                waterLabel.Text = string.Format("今日饮水 {0}/{1} ml", state.WaterMl, WaterDailyTarget);
            }
        }

        private void UpdateIncome()
        {
            if (state.MonthlySalary <= 0)
            {
                earnedLabel.Text = "今日已赚 -- 元";
                convertLabel.Text = string.Empty;
                return;
            }

            DateTime now = DateTime.Now;
            DateTime basis = overtimeMode ? overtimeStart.Date : now.Date;
            DateTime start = new DateTime(basis.Year, basis.Month, basis.Day, state.StartHour, state.StartMinute, 0);
            DateTime end = new DateTime(basis.Year, basis.Month, basis.Day, state.OffHour, state.OffMinute, 0);

            if (end <= start)
            {
                end = start.AddHours(8);
            }

            DateTime lunchStart = new DateTime(basis.Year, basis.Month, basis.Day, 12, 0, 0);
            DateTime lunchEnd = new DateTime(basis.Year, basis.Month, basis.Day, 13, 30, 0);
            double lunchDaily = OverlapSeconds(start, end, lunchStart, lunchEnd);
            double dailySeconds = Math.Max(1, (end - start).TotalSeconds - lunchDaily);
            double monthlySeconds = Math.Max(1, state.WorkDays * dailySeconds);
            double perSecond = state.MonthlySalary / monthlySeconds;
            double workSeconds = GetTodayWorkSeconds(now, start, end, dailySeconds, lunchStart, lunchEnd);
            double todayEarned = perSecond * workSeconds;

            if (overtimeMode)
            {
                earnedLabel.Text = string.Format("今日已赚 {0:N2} 元 · 封顶", todayEarned);
                UpdateConvert(todayEarned);
                return;
            }

            earnedLabel.Text = string.Format("今日已赚 {0:N2} 元", todayEarned);
            UpdateConvert(todayEarned);
            if (workSeconds > 0 && now < end)
            {
                SpawnIncome(perSecond);
            }
        }

        private void UpdateConvert(double todayEarned)
        {
            if (todayEarned <= 0)
            {
                convertLabel.Text = string.Empty;
                return;
            }

            DateTime now = DateTime.Now;
            if (convertIndex < 0 || now >= convertNext)
            {
                PickConvertItem();
                convertNext = now.AddMinutes(ConvertMinutes);
            }

            ConvertItem item = ConvertItems[convertIndex];
            double count = todayEarned / item.Price;
            string countText = count >= 100 ? count.ToString("N0") : count.ToString("N1");

            convertLabel.Text = string.Format("≈{0}{1}{2}（{3} 元）", countText, item.Unit, item.Name, item.Price.ToString("0.##"));
        }

        private void PickConvertItem()
        {
            if (ConvertItems.Length <= 1)
            {
                convertIndex = 0;
                return;
            }

            int next = convertIndex;
            while (next == convertIndex)
            {
                next = waterRandom.Next(0, ConvertItems.Length);
            }
            convertIndex = next;
        }

        private class ConvertItem
        {
            public string Name;
            public string Unit;
            public double Price;

            public ConvertItem(string name, string unit, double price)
            {
                Name = name;
                Unit = unit;
                Price = price;
            }
        }

        private static readonly ConvertItem[] ConvertItems = new ConvertItem[]
        {
            new ConvertItem("奶茶", "杯", 15),
            new ConvertItem("醋椒豆腐", "份", 15),
            new ConvertItem("馒头", "个", 1),
            new ConvertItem("豆包订阅", "个月", 68),
            new ConvertItem("卡尔老师的杯子", "个", 150),
            new ConvertItem("罗森包子", "个", 2.9),
            new ConvertItem("卡尔老师的生活费", "个月", 50),
            new ConvertItem("古丽花儿", "顿", 80),
            new ConvertItem("原神小月卡", "张", 30),
            new ConvertItem("地铁", "趟", 5),
            new ConvertItem("羽毛球场地费", "小时", 30),
            new ConvertItem("猫罐头", "个", 8),
            new ConvertItem("乒乓球", "个", 3),
            new ConvertItem("乒乓球场地费", "小时", 25),
            new ConvertItem("2L 大可乐", "瓶", 7),
            new ConvertItem("2L 大雪碧", "瓶", 7),
            new ConvertItem("煎饼果子", "套", 8),
            new ConvertItem("老豆腐脑", "碗", 5),
            new ConvertItem("天津大麻花", "根", 10),
            new ConvertItem("螺蛳粉", "袋", 10),
            new ConvertItem("泡面", "桶", 5),
            new ConvertItem("卤蛋", "个", 2),
            new ConvertItem("冰美式", "杯", 15),
            new ConvertItem("共享单车", "次", 1.5),
            new ConvertItem("电费", "度", 0.5),
            new ConvertItem("猫砂", "袋", 40),
            new ConvertItem("宠物洗澡", "次", 80),
            new ConvertItem("电影票", "张", 45),
            new ConvertItem("打印一页", "页", 0.5),
            new ConvertItem("一次性雨伞", "把", 10)
        };

        private void SpawnIncome(double perSecond)
        {
            Label label = new Label();
            label.Text = "+" + perSecond.ToString("N4", CultureInfo.CurrentCulture) + " 元";
            label.Width = 180;
            label.Height = 16;
            label.Left = 8;
            label.Top = 76;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Font = new Font("Microsoft YaHei", 8.5f, FontStyle.Bold);
            label.BackColor = Color.Transparent;
            label.ForeColor = Color.FromArgb(180, 220, 160);
            Controls.Add(label);
            label.SendToBack();

            FloatItem item = new FloatItem();
            item.Label = label;
            item.Start = DateTime.Now;
            item.StartY = 76;
            item.EndY = 84;
            item.BaseColor = Color.FromArgb(180, 220, 160);
            floatLabels.Add(item);
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            for (int i = floatLabels.Count - 1; i >= 0; i--)
            {
                FloatItem item = floatLabels[i];
                double elapsed = (DateTime.Now - item.Start).TotalMilliseconds;
                double duration = 1200;
                double progress = Math.Min(1, elapsed / duration);

                item.Label.Top = (int)(item.StartY + (item.EndY - item.StartY) * progress);
                int alpha = (int)(255 * (1 - progress));
                item.Label.ForeColor = Color.FromArgb(alpha, item.BaseColor);

                if (progress >= 1)
                {
                    Controls.Remove(item.Label);
                    item.Label.Dispose();
                    floatLabels.RemoveAt(i);
                }
            }
        }

        private double GetTodayWorkSeconds(DateTime now, DateTime start, DateTime end, double dailySeconds, DateTime lunchStart, DateTime lunchEnd)
        {
            if (state.WorkdayOnly && (now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday))
            {
                return 0;
            }

            if (now <= start)
            {
                return 0;
            }

            if (now >= end)
            {
                return dailySeconds;
            }

            double elapsed = (now - start).TotalSeconds;
            double lunchUsed = OverlapSeconds(start, now, lunchStart, lunchEnd);
            return Math.Min(dailySeconds, Math.Max(0, elapsed - lunchUsed));
        }

        private double OverlapSeconds(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
        {
            DateTime overlapStart = aStart > bStart ? aStart : bStart;
            DateTime overlapEnd = aEnd < bEnd ? aEnd : bEnd;
            if (overlapEnd <= overlapStart)
            {
                return 0;
            }
            return (overlapEnd - overlapStart).TotalSeconds;
        }

        private void ApplyOffTime()
        {
            int hour;
            int minute;
            if (TryParseTime(timeBox.Text, out hour, out minute))
            {
                state.OffHour = hour;
                state.OffMinute = minute;
                SaveState();
                UpdateDisplay();
            }
            else
            {
                timeBox.Text = FormatTime(state.OffHour, state.OffMinute);
            }
        }

        private void ApplyStartTime()
        {
            int hour;
            int minute;
            if (TryParseTime(startBox.Text, out hour, out minute))
            {
                state.StartHour = hour;
                state.StartMinute = minute;
                SaveState();
                UpdateDisplay();
            }
            else
            {
                startBox.Text = FormatTime(state.StartHour, state.StartMinute);
            }
        }

        private void ApplySalary()
        {
            double value;
            if (double.TryParse(salaryBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0)
            {
                state.MonthlySalary = value;
                SaveState();
                UpdateDisplay();
            }
            else
            {
                salaryBox.Text = state.MonthlySalary.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }

        private bool TryParseTime(string text, out int hour, out int minute)
        {
            hour = 0;
            minute = 0;
            string[] parts = text.Split(':');
            if (parts.Length != 2)
            {
                return false;
            }

            return int.TryParse(parts[0], out hour) && int.TryParse(parts[1], out minute) && hour >= 0 && hour <= 23 && minute >= 0 && minute <= 59;
        }

        private static string FormatTime(int hour, int minute)
        {
            return string.Format("{0:00}:{1:00}", hour, minute);
        }

        private void SaveState()
        {
            state.Left = Left;
            state.Top = Top;
            state.SettingsOpen = settingsPanel.Visible;
            state.Save();
        }
    }
}











