using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BoilerAutomation
{
    /// <summary>
    /// Всплывающее окно — паспорт устройства.
    /// Вызывается кнопкой ℹ на карточке котла/насоса.
    /// </summary>
    public class DeviceInfoForm : Form
    {
        readonly DeviceInfo _info;

        // ── Поля ввода ────────────────────────────────────
        TextBox txtCommission  = null!;
        TextBox txtLastService = null!;
        ComboBox cmbServiceType = null!;
        TextBox txtComments    = null!;

        // ── Цвета ─────────────────────────────────────────
        static readonly Color CBlue  = Color.FromArgb(26, 115, 232);
        static readonly Color CGreen = Color.FromArgb(52, 168, 83);
        static readonly Color CBg    = Color.FromArgb(248, 249, 250);
        static readonly Color CBorder= Color.FromArgb(232, 234, 237);
        static readonly Color CText  = Color.FromArgb(32, 33, 36);
        static readonly Color CGray  = Color.FromArgb(95, 99, 104);

        public DeviceInfoForm(string deviceId, string displayName)
        {
            _info = DeviceInfoStore.Get(deviceId);
            if (string.IsNullOrEmpty(_info.DisplayName)) _info.DisplayName = displayName;

            Text            = $"ℹ Паспорт устройства — {displayName}";
            Size            = new Size(460, 460);
            MinimumSize     = new Size(420, 440);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox     = false;
            MinimizeBox     = false;
            StartPosition   = FormStartPosition.CenterParent;
            BackColor       = CBg;
            Font            = new Font("Segoe UI", 9.5f);

            BuildUI();
        }

        void BuildUI()
        {
            // ── Заголовок ────────────────────────────────
            var header = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 54,
                BackColor = CBlue,
            };
            var headerLbl = new Label
            {
                Text      = _info.DisplayName,
                Font      = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize  = true,
                Location  = new Point(16, 14),
            };
            header.Controls.Add(headerLbl);

            // ── Форма ─────────────────────────────────────
            var body = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 2,
                RowCount    = 5,
                Padding     = new Padding(16, 12, 16, 8),
                BackColor   = CBg,
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  100));
            for (int i = 0; i < 4; i++)
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // комментарии

            // Строка 0 — дата ввода в эксплуатацию
            body.Controls.Add(FieldLabel("Дата ввода в эксплуатацию:"), 0, 0);
            txtCommission = StyledTextBox(_info.CommissionDate, "дд.мм.гггг");
            body.Controls.Add(txtCommission, 1, 0);

            // Строка 1 — последнее обслуживание
            body.Controls.Add(FieldLabel("Дата последнего обслуживания:"), 0, 1);
            txtLastService = StyledTextBox(_info.LastServiceDate, "дд.мм.гггг");
            body.Controls.Add(txtLastService, 1, 1);

            // Строка 2 — тип обслуживания
            body.Controls.Add(FieldLabel("Тип обслуживания:"), 0, 2);
            cmbServiceType = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock          = DockStyle.Fill,
                Font          = new Font("Segoe UI", 9.5f),
                FlatStyle     = FlatStyle.Flat,
                BackColor     = Color.White,
                Margin        = new Padding(0, 10, 0, 6),
            };
            cmbServiceType.Items.AddRange(new object[] { "Плановое", "Внеплановое" });
            cmbServiceType.SelectedItem = _info.ServiceType;
            if (cmbServiceType.SelectedIndex < 0) cmbServiceType.SelectedIndex = 0;
            body.Controls.Add(cmbServiceType, 1, 2);

            // Строка 3 — подпись для комментариев
            body.Controls.Add(FieldLabel("Комментарии:"), 0, 3);
            body.Controls.Add(new Label(), 1, 3); // placeholder

            // Строка 4 — многострочное поле (span 2 колонки)
            txtComments = new TextBox
            {
                Multiline   = true,
                Dock        = DockStyle.Fill,
                Font        = new Font("Segoe UI", 9.5f),
                BackColor   = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars  = ScrollBars.Vertical,
                Text        = _info.Comments,
                Margin      = new Padding(0, 0, 0, 8),
            };
            body.SetColumnSpan(txtComments, 2);
            body.Controls.Add(txtComments, 0, 4);

            // ── Кнопки ────────────────────────────────────
            var btnBar = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 50,
                BackColor = CBg,
                Padding   = new Padding(16, 8, 16, 8),
            };
            btnBar.Paint += (s, e) =>
            {
                using var pen = new Pen(CBorder, 1);
                e.Graphics.DrawLine(pen, 0, 0, btnBar.Width, 0);
            };

            var btnSave = new RoundBtn("💾 Сохранить", CGreen) { Location = new Point(0, 8), Size = new Size(130, 32) };
            btnSave.Click += BtnSave_Click;

            var btnCancel = new RoundBtn("Отмена", Color.FromArgb(95, 99, 104)) { Size = new Size(90, 32) };
            btnCancel.Click += (s, e) => Close();
            btnBar.Resize += (s, e) => btnCancel.Location = new Point(btnBar.Width - 32 - 90, 8);

            btnBar.Controls.AddRange(new Control[] { btnSave, btnCancel });

            Controls.Add(body);
            Controls.Add(btnBar);
            Controls.Add(header);
        }

        void BtnSave_Click(object? sender, EventArgs e)
        {
            _info.CommissionDate  = txtCommission.Text.Trim();
            _info.LastServiceDate = txtLastService.Text.Trim();
            _info.ServiceType     = cmbServiceType.SelectedItem?.ToString() ?? "Плановое";
            _info.Comments        = txtComments.Text;
            DeviceInfoStore.Save(_info);
            Close();
        }

        static Label FieldLabel(string text) => new Label
        {
            Text      = text,
            Font      = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(95, 99, 104),
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
        };

        static TextBox StyledTextBox(string text, string placeholder) => new TextBox
        {
            Text        = text,
            Font        = new Font("Segoe UI", 9.5f),
            Dock        = DockStyle.Fill,
            BackColor   = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin      = new Padding(0, 10, 0, 6),
        };
    }
}
