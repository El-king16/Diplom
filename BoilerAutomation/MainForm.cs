using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WinForms;
using SkiaSharp;

namespace BoilerAutomation
{
    public class MainForm : Form
    {
        // Цвета 
        static readonly Color CBackground  = Color.FromArgb(248, 249, 250);
        static readonly Color CCard        = Color.White;
        static readonly Color CBorder      = Color.FromArgb(232, 234, 237);
        static readonly Color CBlue        = Color.FromArgb(26, 115, 232);
        static readonly Color CGreen       = Color.FromArgb(52, 168, 83);
        static readonly Color CRed         = Color.FromArgb(234, 67, 53);
        static readonly Color CTextPrimary = Color.FromArgb(32, 33, 36);
        static readonly Color CTextGray    = Color.FromArgb(95, 99, 104);
        static readonly Color CAlertBg     = Color.FromArgb(255, 243, 224);
        static readonly Color CAlertFg     = Color.FromArgb(230, 81, 0);

        // Шрифты
        static readonly Font FTitle = new("Segoe UI", 11f, FontStyle.Bold);
        static readonly Font FBig   = new("Segoe UI", 22f, FontStyle.Bold);
        static readonly Font FMed   = new("Segoe UI", 10f, FontStyle.Bold);
        static readonly Font FPump  = new("Segoe UI", 17f, FontStyle.Bold);
        static readonly Font FSmall = new("Segoe UI",  8.5f);
        static readonly Font FLabel = new("Segoe UI",  8f,  FontStyle.Bold);
        static readonly Font FLog   = new("Consolas",  9f);

        //  Состояние устройств
        bool _b1On = true, _b2On = true;
        bool _p1On = true, _p2On = true, _p3On = true, _p4On = true;

        //  Последнее чтение
        SensorReading? _last;

        // Таймер
        readonly System.Windows.Forms.Timer _timer = new();

        // Котлы 
        Label lblB1Temp = null!, lblB1Press = null!, lblB1Status = null!, lblB1Alert = null!;
        Label lblB2Temp = null!, lblB2Press = null!, lblB2Status = null!, lblB2Alert = null!;
        ToggleSwitch togB1 = null!, togB2 = null!;

        // Насосы 
        readonly Label[] pPress  = new Label[4];
        readonly Label[] pStatus = new Label[4];
        readonly Label[] pAlert  = new Label[4];
        readonly ToggleSwitch[] pTog = new ToggleSwitch[4];

        //Прочее 
        ListBox lstLog     = null!;
        Label   lblStatus  = null!;
        CartesianChart chart = null!;
        readonly List<ObservablePoint> _b1Pts = new();
        readonly List<ObservablePoint> _b2Pts = new();
        int _chartIdx = 0;

        // ─────────────────────────────────────────────────────
        public MainForm()
        {
            Text          = "🔥 Котельная — Система автоматизации";
            Size          = new Size(1280, 820);
            MinimumSize   = new Size(1100, 700);
            BackColor     = CBackground;
            Font          = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;

            BuildUI();

            _timer.Interval = TelegramConfig.RefreshMs;
            _timer.Tick    += (s, e) => RefreshData();
            _timer.Start();

            RefreshData();
            Log("ℹ Система запущена.");
        }

        // ══════════════════════════════════════════════════════
        //  ПОСТРОЕНИЕ ИНТЕРФЕЙСА
        // ══════════════════════════════════════════════════════
        void BuildUI()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1,
                BackColor = CBackground, Padding = Padding.Empty,
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,  100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(),    0, 0);
            root.Controls.Add(BuildTabs(),      0, 1);
            root.Controls.Add(BuildStatusBar(), 0, 2);
        }

        // ── Шапка ────────────────────────────────────────────
        Control BuildHeader()
        {
            var pnl = new Panel { Dock = DockStyle.Fill, BackColor = CCard };
            pnl.Paint += (s, e) =>
            {
                using var pen = new Pen(CBorder, 1);
                e.Graphics.DrawLine(pen, 0, pnl.Height - 1, pnl.Width, pnl.Height - 1);
            };

            var logo = Lbl("🔥 Котельная", new Font("Segoe UI", 14f, FontStyle.Bold), CTextPrimary);
            logo.Location = new Point(20, 12);

            var sub = Lbl("Система мониторинга и управления", FSmall, CTextGray);
            sub.Location = new Point(22, 38);

            var pill = new RoundPanel(14) { BackColor = Color.FromArgb(232, 245, 233), Size = new Size(160, 28) };
            var pillTxt = Lbl("● Система активна", FSmall, Color.FromArgb(27, 94, 32));
            pillTxt.Location = new Point(10, 6);
            pill.Controls.Add(pillTxt);
            pnl.Resize += (s, e) => pill.Location = new Point(pnl.Width / 2 - 80, 18);

            pnl.Controls.AddRange(new Control[] { logo, sub, pill });
            return pnl;
        }

        // ── Вкладки ──────────────────────────────────────────
        Control BuildTabs()
        {
            var tc = new TabControl
            {
                Dock = DockStyle.Fill, Padding = new Point(16, 6),
                Font = new Font("Segoe UI", 10f),
            };
            tc.TabPages.Add(BuildMonitorTab());
            tc.TabPages.Add(BuildChartTab());
            tc.TabPages.Add(BuildLogTab());
            return tc;
        }

        // ══════════════════════════════════════════════════════
        //  TAB 1: МОНИТОРИНГ
        //  Карточки имеют ФИКСИРОВАННУЮ высоту — никакого
        //  AutoSize на самих карточках, чтобы они не росли.
        // ══════════════════════════════════════════════════════
        TabPage BuildMonitorTab()
        {
            var page   = new TabPage("📊 Мониторинг") { BackColor = CBackground };
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = CBackground };
            page.Controls.Add(scroll);

            // Внешний контейнер — только вертикальный стек секций
            var stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents  = false,
                AutoSize      = true,
                AutoSizeMode  = AutoSizeMode.GrowAndShrink,
                Dock          = DockStyle.Top,
                BackColor     = CBackground,
                Padding       = new Padding(10, 8, 10, 8),
            };

            // ─── Котлы ───────────────────────────────────────
            stack.Controls.Add(SectionHdr("Котлы"));

            // Строка котлов: TableLayoutPanel с % колонками (не AutoSize)
            var boilerRow = new TableLayoutPanel
            {
                ColumnCount = 2,
                Height      = 175,
                BackColor   = CBackground,
                Margin      = new Padding(0, 0, 0, 4),
            };
            // Ширина подстраивается под scroll
            scroll.Resize += (s, e) => boilerRow.Width = scroll.ClientSize.Width - 20;
            boilerRow.Width = 1200;
            boilerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            boilerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            (var cB1, lblB1Temp, lblB1Press, lblB1Status, lblB1Alert, togB1) = MakeBoilerCard("🔥 Котёл 1", "Boiler1");
            (var cB2, lblB2Temp, lblB2Press, lblB2Status, lblB2Alert, togB2) = MakeBoilerCard("🔥 Котёл 2", "Boiler2");
            boilerRow.Controls.Add(cB1, 0, 0);
            boilerRow.Controls.Add(cB2, 1, 0);
            stack.Controls.Add(boilerRow);

            // ─── Насосы ──────────────────────────────────────
            stack.Controls.Add(SectionHdr("Насосы"));

            var pumpRow = new TableLayoutPanel
            {
                ColumnCount = 4,
                Height      = 145,
                BackColor   = CBackground,
                Margin      = new Padding(0, 0, 0, 4),
            };
            scroll.Resize += (s, e) => pumpRow.Width = scroll.ClientSize.Width - 20;
            pumpRow.Width = 1200;
            for (int i = 0; i < 4; i++)
                pumpRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            for (int i = 0; i < 4; i++)
            {
                var (card, lp, ls, la, tog) = MakePumpCard($"💧 Насос {i + 1}", $"Pump{i + 1}");
                pPress[i]  = lp;
                pStatus[i] = ls;
                pAlert[i]  = la;
                pTog[i]    = tog;
                pumpRow.Controls.Add(card, i, 0);
            }
            stack.Controls.Add(pumpRow);

            scroll.Controls.Add(stack);
            return page;
        }

        // ── Карточка котла ───────────────────────────────────
        (Panel, Label, Label, Label, Label, ToggleSwitch)
            MakeBoilerCard(string title, string tag)
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(5) };

            var tog = new ToggleSwitch { Checked = true };
            tog.Location = new Point(card.Width - 66, 14);
            card.Resize += (s, e) => tog.Location = new Point(card.Width - 66, 14);

            var lblName   = Lbl(title,     FTitle,  CTextPrimary, new Point(14, 14));
            var lblStatus = Lbl("Включён", FSmall,  CGreen,       new Point(16, 34));

            var sep = new Panel { BackColor = CBorder, Height = 1, Location = new Point(14, 52) };
            card.Resize += (s, e) => sep.Width = card.Width - 28;

            var capT = Lbl("ТЕМПЕРАТУРА", FLabel, CTextGray, new Point(14, 62));
            var lblT = Lbl("—°C",         FBig,   CBlue,     new Point(14, 78));

            var capP = Lbl("ДАВЛЕНИЕ", FLabel, CTextGray, new Point(14, 62));
            var lblP = Lbl("— бар",    FBig,   CBlue,     new Point(14, 78));
            card.Resize += (s, e) =>
            {
                int mid = card.Width / 2;
                capP.Location = new Point(mid, 62);
                lblP.Location = new Point(mid, 78);
            };

            var lblAlert = new Label
            {
                Text = "", Font = FSmall, ForeColor = CAlertFg, BackColor = CAlertBg,
                AutoSize = true, Visible = false,
                Padding = new Padding(7, 3, 7, 3), Location = new Point(14, 132),
            };

            // ВАЖНО: Tag устанавливается ДО подписки на событие
            tog.Tag = tag;
            tog.CheckedChanged += OnToggle;

            card.Controls.AddRange(new Control[]
                { lblName, lblStatus, sep, capT, lblT, capP, lblP, lblAlert, tog });

            return (card, lblT, lblP, lblStatus, lblAlert, tog);
        }

        // ── Карточка насоса ──────────────────────────────────
        (Panel, Label, Label, Label, ToggleSwitch)
            MakePumpCard(string title, string tag)
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(5) };

            var tog = new ToggleSwitch { Checked = true };
            tog.Location = new Point(card.Width - 66, 10);
            card.Resize += (s, e) => tog.Location = new Point(card.Width - 66, 10);

            var lblName   = Lbl(title,     FMed,   CTextPrimary, new Point(12, 10));
            var lblStatus = Lbl("Включён", FSmall, CGreen,       new Point(14, 28));

            var sep = new Panel { BackColor = CBorder, Height = 1, Location = new Point(12, 46) };
            card.Resize += (s, e) => sep.Width = card.Width - 24;

            var capP  = Lbl("ДАВЛЕНИЕ", FLabel, CTextGray, new Point(12, 55));
            var lblP  = Lbl("— бар",    FPump,  CBlue,     new Point(12, 70));

            var lblAlert = new Label
            {
                Text = "", Font = FSmall, ForeColor = CAlertFg, BackColor = CAlertBg,
                AutoSize = true, Visible = false,
                Padding = new Padding(6, 2, 6, 2), Location = new Point(12, 102),
            };

            tog.Tag = tag;
            tog.CheckedChanged += OnToggle;

            card.Controls.AddRange(new Control[]
                { lblName, lblStatus, sep, capP, lblP, lblAlert, tog });

            return (card, lblP, lblStatus, lblAlert, tog);
        }

        // ── Tab 2: График ────────────────────────────────────
        TabPage BuildChartTab()
        {
            var page = new TabPage("📈 График температуры") { BackColor = CBackground };
            var wrap = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16), Margin = new Padding(10) };

            var title = Lbl("Температура котлов (°C)", FTitle, CTextPrimary);
            title.Dock    = DockStyle.Top;
            title.Padding = new Padding(0, 0, 0, 8);

            chart = new CartesianChart
            {
                Dock   = DockStyle.Fill,
                Series = new ISeries[]
                {
                    new LineSeries<ObservablePoint>
                    {
                        Name           = "Котёл 1",
                        Values         = _b1Pts,
                        Stroke         = new SolidColorPaint(SKColor.Parse("#1A73E8")) { StrokeThickness = 2.5f },
                        Fill           = new SolidColorPaint(SKColor.Parse("#1A73E820")),
                        GeometrySize   = 5,
                        GeometryStroke = new SolidColorPaint(SKColor.Parse("#1A73E8")) { StrokeThickness = 2 },
                        GeometryFill   = new SolidColorPaint(SKColors.White),
                        YToolTipLabelFormatter = p => $"Котёл 1: {p.Coordinate.PrimaryValue:F1}°C",
                    },
                    new LineSeries<ObservablePoint>
                    {
                        Name           = "Котёл 2",
                        Values         = _b2Pts,
                        Stroke         = new SolidColorPaint(SKColor.Parse("#34A853")) { StrokeThickness = 2.5f },
                        Fill           = new SolidColorPaint(SKColor.Parse("#34A85320")),
                        GeometrySize   = 5,
                        GeometryStroke = new SolidColorPaint(SKColor.Parse("#34A853")) { StrokeThickness = 2 },
                        GeometryFill   = new SolidColorPaint(SKColors.White),
                        YToolTipLabelFormatter = p => $"Котёл 2: {p.Coordinate.PrimaryValue:F1}°C",
                    },
                },
                XAxes = new[] { new Axis {
                    Name = "Обновления",
                    NamePaint       = new SolidColorPaint(SKColor.Parse("#5F6368")),
                    LabelsPaint     = new SolidColorPaint(SKColor.Parse("#5F6368")),
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E8EAED")),
                    TextSize = 10,
                }},
                YAxes = new[] { new Axis {
                    Name = "°C",
                    NamePaint       = new SolidColorPaint(SKColor.Parse("#5F6368")),
                    LabelsPaint     = new SolidColorPaint(SKColor.Parse("#5F6368")),
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E8EAED")),
                    TextSize = 10, MinLimit = 40, MaxLimit = 110,
                }},
            };

            wrap.Controls.Add(chart);
            wrap.Controls.Add(title);
            page.Controls.Add(wrap);
            return page;
        }

        // ── Tab 3: Журнал ────────────────────────────────────
        TabPage BuildLogTab()
        {
            var page = new TabPage("📋 Журнал событий") { BackColor = CBackground };
            var wrap = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(10) };

            var top   = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = CCard };
            var title = Lbl("Журнал событий", FTitle, CTextPrimary, new Point(0, 10));

            var btnClear = new RoundBtn("Очистить", CRed);
            btnClear.Click += (s, e) => lstLog.Items.Clear();
            top.Resize += (s, e) => btnClear.Location = new Point(top.Width - 106, 6);
            top.Controls.AddRange(new Control[] { title, btnClear });

            lstLog = new ListBox
            {
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
                BackColor = CCard, Font = FLog, ForeColor = CTextPrimary,
            };

            wrap.Controls.Add(lstLog);
            wrap.Controls.Add(top);
            page.Controls.Add(wrap);
            return page;
        }

        // ── Статус-бар ───────────────────────────────────────
        Control BuildStatusBar()
        {
            var bar = new Panel { Dock = DockStyle.Fill, BackColor = CCard };
            bar.Paint += (s, e) =>
            {
                using var pen = new Pen(CBorder, 1);
                e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0);
            };
            lblStatus = Lbl("Готов к работе", FSmall, CTextGray, new Point(18, 8));
            bar.Controls.Add(lblStatus);
            return bar;
        }

        //  ОБНОВЛЕНИЕ ДАННЫХ
        void RefreshData()
        {
            if (_last != null)
                SensorDataReader.AppendSimulated(TelegramConfig.DataFilePath, _last);

            var r = SensorDataReader.GetLatest(TelegramConfig.DataFilePath);
            if (r == null) { lblStatus.Text = "⚠ Файл не найден: " + TelegramConfig.DataFilePath; return; }
            _last = r;

            ApplyBoiler(r.Boiler1Temp, r.Boiler1Pressure, _b1On, lblB1Temp, lblB1Press, lblB1Status, lblB1Alert);
            ApplyBoiler(r.Boiler2Temp, r.Boiler2Pressure, _b2On, lblB2Temp, lblB2Press, lblB2Status, lblB2Alert);

            double[] pp = { r.Pump1Pressure, r.Pump2Pressure, r.Pump3Pressure, r.Pump4Pressure };
            bool[]   po = { _p1On, _p2On, _p3On, _p4On };
            for (int i = 0; i < 4; i++)
                ApplyPump(pp[i], po[i], pPress[i], pStatus[i], pAlert[i]);

            // График
            _b1Pts.Add(new ObservablePoint(_chartIdx, r.Boiler1Temp));
            _b2Pts.Add(new ObservablePoint(_chartIdx, r.Boiler2Temp));
            _chartIdx++;
            if (_b1Pts.Count > 30) { _b1Pts.RemoveAt(0); _b2Pts.RemoveAt(0); }
            chart.CoreChart.Update();

            lblStatus.Text = $"Обновлено: {r.Timestamp:HH:mm:ss}";
            CheckAlerts(r);
        }

        void ApplyBoiler(double temp, double press, bool on,
            Label lT, Label lP, Label lS, Label lA)
        {
            lT.Text      = on ? $"{temp:F1}°C"    : "—°C";
            lP.Text      = on ? $"{press:F2} бар" : "— бар";
            lT.ForeColor = on ? CBlue : CTextGray;
            lP.ForeColor = on ? CBlue : CTextGray;
            lS.Text      = on ? "Включён" : "Выключен";
            lS.ForeColor = on ? CGreen    : CTextGray;

            bool lo = on && press < TelegramConfig.PressureMin;
            bool hi = on && press > TelegramConfig.PressureMax;
            lA.Visible = lo || hi;
            lA.Text = lo ? $"⚠ Низкое давление ({press:F2} бар)"
                     : hi ? $"⚠ Высокое давление ({press:F2} бар)" : "";
        }

        void ApplyPump(double press, bool on, Label lP, Label lS, Label lA)
        {
            lP.Text      = on ? $"{press:F2} бар" : "— бар";
            lP.ForeColor = on ? CBlue : CTextGray;
            lS.Text      = on ? "Включён" : "Выключен";
            lS.ForeColor = on ? CGreen    : CTextGray;

            bool lo = on && press < TelegramConfig.PressureMin;
            bool hi = on && press > TelegramConfig.PressureMax;
            lA.Visible = lo || hi;
            lA.Text = lo ? $"⚠ Низкое ({press:F2})" : hi ? $"⚠ Высокое ({press:F2})" : "";
        }

        async void CheckAlerts(SensorReading r)
        {
            var sb = new System.Text.StringBuilder();
            void Chk(string name, double p)
            {
                if      (p < TelegramConfig.PressureMin) sb.AppendLine($"🔴 {name}: {p:F2} бар — НИЗКОЕ");
                else if (p > TelegramConfig.PressureMax) sb.AppendLine($"🔴 {name}: {p:F2} бар — ВЫСОКОЕ");
            }
            if (_b1On) Chk("Котёл 1", r.Boiler1Pressure);
            if (_b2On) Chk("Котёл 2", r.Boiler2Pressure);
            if (_p1On) Chk("Насос 1", r.Pump1Pressure);
            if (_p2On) Chk("Насос 2", r.Pump2Pressure);
            if (_p3On) Chk("Насос 3", r.Pump3Pressure);
            if (_p4On) Chk("Насос 4", r.Pump4Pressure);

            if (sb.Length > 0)
            {
                Log("⚠ " + sb.ToString().Trim());
                await TelegramSender.SendAsync($"⚠ АВАРИЯ КОТЕЛЬНАЯ\n{DateTime.Now:dd.MM.yyyy HH:mm}\n\n{sb}");
            }
        }

        // Переключатели
        void OnToggle(object? sender, EventArgs e)
        {
            if (sender is not ToggleSwitch tog) return;
            bool on = tog.Checked;
            switch (tog.Tag?.ToString())
            {
                case "Boiler1": _b1On = on; Log($"🔥 Котёл 1 {(on ? "включён" : "выключен")}"); break;
                case "Boiler2": _b2On = on; Log($"🔥 Котёл 2 {(on ? "включён" : "выключен")}"); break;
                case "Pump1":   _p1On = on; Log($"💧 Насос 1 {(on ? "включён" : "выключен")}"); break;
                case "Pump2":   _p2On = on; Log($"💧 Насос 2 {(on ? "включён" : "выключен")}"); break;
                case "Pump3":   _p3On = on; Log($"💧 Насос 3 {(on ? "включён" : "выключен")}"); break;
                case "Pump4":   _p4On = on; Log($"💧 Насос 4 {(on ? "включён" : "выключен")}"); break;
            }

            // Немедленно отразить изменение в UI (не ждём следующего тика)
            if (_last != null)
            {
                ApplyBoiler(_last.Boiler1Temp, _last.Boiler1Pressure, _b1On, lblB1Temp, lblB1Press, lblB1Status, lblB1Alert);
                ApplyBoiler(_last.Boiler2Temp, _last.Boiler2Pressure, _b2On, lblB2Temp, lblB2Press, lblB2Status, lblB2Alert);
                double[] pp = { _last.Pump1Pressure, _last.Pump2Pressure, _last.Pump3Pressure, _last.Pump4Pressure };
                bool[]   po = { _p1On, _p2On, _p3On, _p4On };
                for (int i = 0; i < 4; i++) ApplyPump(pp[i], po[i], pPress[i], pStatus[i], pAlert[i]);
            }
        }

        void Log(string msg)
        {
            if (lstLog == null) return;
            lstLog.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}]  {msg}");
            if (lstLog.Items.Count > 300) lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            base.OnFormClosed(e);
        }

        // Вспомогательные фабрики
        static Label Lbl(string text, Font font, Color fore, Point? loc = null)
        {
            var l = new Label { Text = text, Font = font, ForeColor = fore, AutoSize = true };
            if (loc.HasValue) l.Location = loc.Value;
            return l;
        }

        static Label SectionHdr(string text) => new Label
        {
            Text      = text,
            Font      = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = CTextPrimary,
            AutoSize  = true,
            Padding   = new Padding(4, 10, 0, 2),
        };
    }

    //
    //  КАСТОМНЫЕ КОНТРОЛЫ
    // 

    /// Белая карточка с закруглёнными углами.
    public class CardPanel : Panel
    {
        public CardPanel() { BackColor = Color.White; DoubleBuffered = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Лёгкая тень
            for (int i = 3; i >= 1; i--)
            {
                var sr = new Rectangle(i, i, Width - i * 2 - 1, Height - i * 2 - 1);
                using var sp = new Pen(Color.FromArgb(10, 0, 0, 0), 1);
                g.DrawPath(sp, MakePath(sr, 10));
            }

            var rc = new Rectangle(1, 1, Width - 3, Height - 3);
            using var brush = new SolidBrush(BackColor);
            using var path  = MakePath(rc, 10);
            g.FillPath(brush, path);

            using var border = new Pen(Color.FromArgb(232, 234, 237), 1);
            g.DrawPath(border, path);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        internal static GraphicsPath MakePath(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
            p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
            p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
            p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    ///  Панель с закруглёнными углами (статус-пилюля в шапке).
    public class RoundPanel : Panel
    {
        readonly int _r;
        public RoundPanel(int r = 10) { _r = r; DoubleBuffered = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var b = new SolidBrush(BackColor);
            var p = new GraphicsPath();
            p.AddArc(0, 0, _r * 2, _r * 2, 180, 90);
            p.AddArc(Width - _r * 2, 0, _r * 2, _r * 2, 270, 90);
            p.AddArc(Width - _r * 2, Height - _r * 2, _r * 2, _r * 2, 0, 90);
            p.AddArc(0, Height - _r * 2, _r * 2, _r * 2, 90, 90);
            p.CloseFigure();
            e.Graphics.FillPath(b, p);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
    }

    ///  iOS-style переключатель ВКЛ/ВЫКЛ. 
    public class ToggleSwitch : Control
    {
        bool _checked;

        public event EventHandler? CheckedChanged;

        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            Size           = new Size(52, 28);
            Cursor         = Cursors.Hand;
            DoubleBuffered = true;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color trackColor = _checked
                ? Color.FromArgb(26, 115, 232)
                : Color.FromArgb(200, 202, 206);

            using var tb = new SolidBrush(trackColor);
            g.FillEllipse(tb, 0, 0, Height, Height);
            g.FillEllipse(tb, Width - Height, 0, Height, Height);
            g.FillRectangle(tb, Height / 2, 0, Width - Height, Height);

            int tx = _checked ? Width - Height + 3 : 3;
            using var wb = new SolidBrush(Color.White);
            g.FillEllipse(wb, tx, 3, Height - 6, Height - 6);
        }
    }

    ///  Кнопка с закруглёнными углами. 
    public class RoundBtn : Button
    {
        public RoundBtn(string text, Color bg)
        {
            Text = text; Size = new Size(100, 30);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            BackColor = bg; ForeColor = Color.White;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var b = new SolidBrush(BackColor);
            var p = new GraphicsPath(); int r = 8; var rc = ClientRectangle;
            p.AddArc(rc.X, rc.Y, r * 2, r * 2, 180, 90);
            p.AddArc(rc.Right - r * 2, rc.Y, r * 2, r * 2, 270, 90);
            p.AddArc(rc.Right - r * 2, rc.Bottom - r * 2, r * 2, r * 2, 0, 90);
            p.AddArc(rc.X, rc.Bottom - r * 2, r * 2, r * 2, 90, 90);
            p.CloseFigure();
            e.Graphics.FillPath(b, p);
            TextRenderer.DrawText(e.Graphics, Text, Font, rc, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
