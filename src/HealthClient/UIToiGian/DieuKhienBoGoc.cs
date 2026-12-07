using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Thanh tim kiem bo goc tron hien dai (hover muot, vien focus ro net, icon Search + nut xoa nhanh X).
    /// </summary>
    internal sealed class OChonTimKiem : UserControl
    {
        private readonly TextBox _txt = new();
        private bool _hover, _focus, _hoverXoa;
        private Rectangle _rXoa;

        public event EventHandler? EnterPressed;
        public new event EventHandler? TextChanged;

        public OChonTimKiem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.NenTrang;
            Height = this.Px(46);
            TabStop = false;

            _txt.AutoSize = false;
            _txt.BorderStyle = BorderStyle.None;
            _txt.BackColor = AppTheme.NenTrang;
            _txt.ForeColor = AppTheme.Chu;
            _txt.Font = AppTheme.ChuNhap;
            _txt.GotFocus += (_, _) => { _focus = true; Invalidate(); };
            _txt.LostFocus += (_, _) => { _focus = false; Invalidate(); };
            _txt.TextChanged += (_, e) =>
            {
                BoTri();
                Invalidate();
                TextChanged?.Invoke(this, e);
            };
            _txt.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    EnterPressed?.Invoke(this, EventArgs.Empty);
                }
            };

            Controls.Add(_txt);
            BoTri();
        }

        [AllowNull]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get => _txt.Text;
            set => _txt.Text = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText
        {
            get => _txt.PlaceholderText;
            set => _txt.PlaceholderText = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int BanKinhBo { get; set; } = 10;

        public void FocusNhap() => _txt.Focus();

        private void BoTri()
        {
            int xL = this.Px(40);
            int wBtnX = _txt.TextLength > 0 ? this.Px(28) : 0;
            if (wBtnX > 0)
            {
                int sz = this.Px(26);
                _rXoa = new Rectangle(Width - this.Px(8) - sz, (Height - sz) / 2, sz, sz);
            }
            else
            {
                _rXoa = Rectangle.Empty;
            }
            int phai = wBtnX > 0 ? _rXoa.Left - this.Px(4) : Width - this.Px(12);
            int maxTxtH = Math.Max(this.Px(18), Height - this.Px(12));
            int hTxt = Math.Min(maxTxtH, _txt.PreferredHeight + this.Px(2));
            _txt.Bounds = new Rectangle(xL, Math.Max(this.Px(5), (Height - hTxt) / 2 + this.Px(1)), Math.Max(20, phai - xL), hTxt);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BoTri();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool onX = !_rXoa.IsEmpty && _rXoa.Contains(e.Location);
            if (!_hover || onX != _hoverXoa)
            {
                _hover = true;
                _hoverXoa = onX;
                Cursor = onX ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _hoverXoa = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (!_rXoa.IsEmpty && _rXoa.Contains(e.Location))
            {
                _txt.Clear();
                _txt.Focus();
                return;
            }
            _txt.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rect = new RectangleF(1.75f, 1.75f, Math.Max(4f, Width - 4f), Math.Max(4f, Height - 4f));
            Color border = _focus ? AppTheme.ChinhSang : (_hover ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(BanKinhBo)))
            {
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                if (_focus)
                {
                    using var halo = new Pen(AppTheme.VienOCoFocus, 3f);
                    g.DrawPath(halo, p);
                }
                using var pen = new Pen(border, _focus ? 1.85f : 1.35f);
                g.DrawPath(pen, p);
            }

            int szIc = this.Px(17);
            LucideIcons.Draw(g, LucideIconKind.Search,
                new RectangleF(this.Px(13), (Height - szIc) / 2f, szIc, szIc),
                _focus ? AppTheme.Chinh : AppTheme.ChuPhu, 2.0f);

            if (!_rXoa.IsEmpty)
            {
                if (_hoverXoa)
                {
                    using var pBg = AppTheme.DuongBoGoc(_rXoa, this.Px(6));
                    using var bBg = new SolidBrush(AppTheme.ChipXanh);
                    g.FillPath(bBg, pBg);
                }
                int szX = this.Px(14);
                LucideIcons.Draw(g, LucideIconKind.Close,
                    new RectangleF(_rXoa.X + (_rXoa.Width - szX) / 2f, _rXoa.Y + (_rXoa.Height - szX) / 2f, szX, szX),
                    _hoverXoa ? AppTheme.Chinh : AppTheme.ChuPhu, 1.9f);
            }
        }
    }

    /// <summary>
    /// O nhap lieu bo goc don dong hoac nhieu dong thay cho TextBox FixedSingle tho.
    /// </summary>
    internal sealed class ONhapBoGoc : UserControl
    {
        private readonly TextBox _txt = new();
        private bool _hover, _focus;

        public ONhapBoGoc()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.NenTrang;
            Height = this.Px(40);
            TabStop = false;

            _txt.AutoSize = false;
            _txt.BorderStyle = BorderStyle.None;
            _txt.BackColor = AppTheme.NenTrang;
            _txt.ForeColor = AppTheme.Chu;
            _txt.Font = AppTheme.ChuNhap;
            _txt.GotFocus += (_, _) => { _focus = true; Invalidate(); };
            _txt.LostFocus += (_, _) => { _focus = false; Invalidate(); };
            _txt.TextChanged += (_, e) => OnTextChanged(e);
            _txt.KeyDown += (_, e) => OnKeyDown(e);
            _txt.KeyPress += (_, e) => OnKeyPress(e);

            Controls.Add(_txt);
            BoTri();
        }

        [AllowNull]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get => _txt.Text;
            set => _txt.Text = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText
        {
            get => _txt.PlaceholderText;
            set => _txt.PlaceholderText = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Multiline
        {
            get => _txt.Multiline;
            set { _txt.Multiline = value; BoTri(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ScrollBars ScrollBars
        {
            get => _txt.ScrollBars;
            set => _txt.ScrollBars = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MaxLength
        {
            get => _txt.MaxLength;
            set => _txt.MaxLength = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ReadOnly
        {
            get => _txt.ReadOnly;
            set => _txt.ReadOnly = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string UnitText { get; set; } = string.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentFocusColor { get; set; } = AppTheme.ChinhSang;

        public new bool Focus() => _txt.Focus();

        private void BoTri()
        {
            int padX = this.Px(12);
            int wUnit = string.IsNullOrEmpty(UnitText) ? 0 : this.Px(36);
            if (_txt.Multiline)
            {
                _txt.Bounds = new Rectangle(padX, this.Px(10), Math.Max(20, Width - padX * 2 - wUnit), Math.Max(20, Height - this.Px(20)));
            }
            else
            {
                int maxTxtH = Math.Max(this.Px(18), Height - this.Px(10));
                int hTxt = Math.Min(maxTxtH, _txt.PreferredHeight + this.Px(2));
                _txt.Bounds = new Rectangle(padX, Math.Max(this.Px(5), (Height - hTxt) / 2 + this.Px(1)), Math.Max(20, Width - padX * 2 - wUnit), hTxt);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BoTri();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Cursor = Cursors.IBeam; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Cursor = Cursors.Default; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _txt.Focus(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rect = new RectangleF(1.75f, 1.75f, Math.Max(4f, Width - 4f), Math.Max(4f, Height - 4f));
            Color border = _focus ? AccentFocusColor : (_hover ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
            {
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                if (_focus)
                {
                    using var halo = new Pen(Color.FromArgb(64, AccentFocusColor), 2.8f);
                    g.DrawPath(halo, p);
                }
                using var pen = new Pen(border, _focus ? 1.75f : 1.25f);
                g.DrawPath(pen, p);
            }

            if (!string.IsNullOrEmpty(UnitText))
            {
                TextRenderer.DrawText(g, UnitText, AppTheme.ChuNhoDam,
                    new Rectangle(Width - this.Px(40), 0, this.Px(32), Height), AppTheme.ChuPhu,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>
    /// O nhap so lai bo goc: cho phep GO TRUC TIEP tu ban phim HOAC an nut tang/giam (▲ / ▼).
    /// Ho tro so nguyen (Nam sinh, Chieu cao, Can nang) va so thap phan (Nhiet do °C).
    /// </summary>
    internal sealed class ONhapSoBoGoc : UserControl
    {
        private readonly TextBox _txt = new();
        private Rectangle _rUp, _rDown;
        private int _hoverZone; // 0 none, 1 box, 2 up, 3 down
        private bool _focus;

        public event EventHandler? ValueChanged;

        public ONhapSoBoGoc()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.NenTrang;
            Height = this.Px(40);
            TabStop = false;

            _txt.AutoSize = false;
            _txt.BorderStyle = BorderStyle.None;
            _txt.BackColor = AppTheme.NenTrang;
            _txt.ForeColor = AppTheme.Chu;
            _txt.Font = AppTheme.ChuNhap;
            _txt.GotFocus += (_, _) => { _focus = true; Invalidate(); };
            _txt.LostFocus += (_, _) => { _focus = false; Invalidate(); };
            _txt.TextChanged += (_, _) =>
            {
                OnTextChanged(EventArgs.Empty);
                ValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            };
            _txt.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Up) { e.Handled = true; StepBy(Step); }
                else if (e.KeyCode == Keys.Down) { e.Handled = true; StepBy(-Step); }
            };
            _txt.KeyPress += (_, e) =>
            {
                if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar)) return;
                if (Decimals > 0 && (e.KeyChar == '.' || e.KeyChar == ',')) return;
                e.Handled = true;
            };

            Controls.Add(_txt);
            BoTri();
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal MinValue { get; set; } = 0m;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal MaxValue { get; set; } = 9999m;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal Step { get; set; } = 1m;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal DefaultWhenEmpty { get; set; } = 0m;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Decimals { get; set; } = 0;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ChoPhepTrong { get; set; } = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string UnitText { get; set; } = string.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText
        {
            get => _txt.PlaceholderText;
            set => _txt.PlaceholderText = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentFocusColor { get; set; } = AppTheme.ChinhSang;

        [AllowNull]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get => _txt.Text;
            set => _txt.Text = value ?? string.Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal? NumericValue
        {
            get
            {
                string raw = _txt.Text.Trim().Replace(',', '.');
                if (raw.Length == 0) return null;
                return decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal d) ? d : null;
            }
            set
            {
                if (!value.HasValue)
                {
                    _txt.Text = string.Empty;
                    return;
                }
                decimal v = Math.Clamp(value.Value, MinValue, MaxValue);
                _txt.Text = Decimals == 0
                    ? Math.Round(v).ToString(CultureInfo.InvariantCulture)
                    : v.ToString($"0.{new string('0', Decimals)}", CultureInfo.InvariantCulture);
            }
        }

        public new bool Focus() => _txt.Focus();

        private void StepBy(decimal delta)
        {
            decimal? cur = NumericValue;
            decimal next = cur.HasValue ? cur.Value + delta : Math.Clamp(DefaultWhenEmpty, MinValue, MaxValue);
            next = Math.Clamp(Math.Round(next, Decimals), MinValue, MaxValue);
            NumericValue = next;
            _txt.Focus();
            _txt.SelectionStart = _txt.TextLength;
        }

        private void BoTri()
        {
            int wStep = this.Px(34);
            int xStep = Math.Max(10, Width - wStep - this.Px(2));
            int hHalf = (Height - this.Px(4)) / 2;
            _rUp = new Rectangle(xStep, this.Px(2), wStep, hHalf);
            _rDown = new Rectangle(xStep, _rUp.Bottom, wStep, Height - this.Px(2) - _rUp.Bottom);

            int padX = this.Px(11);
            int wUnit = string.IsNullOrEmpty(UnitText) ? 0 : this.Px(32);
            int hTxt = Math.Min(Math.Max(this.Px(22), Height - this.Px(10)), _txt.PreferredHeight + this.Px(6));
            _txt.Bounds = new Rectangle(padX, Math.Max(this.Px(4), (Height - hTxt) / 2 + this.Px(1)),
                Math.Max(20, xStep - padX - wUnit - this.Px(4)), hTxt);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BoTri();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_focus || _hoverZone != 0)
                StepBy(e.Delta > 0 ? Step : -Step);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int z = _rUp.Contains(e.Location) ? 2 : _rDown.Contains(e.Location) ? 3 : 1;
            if (z != _hoverZone)
            {
                _hoverZone = z;
                Cursor = z >= 2 ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverZone = 0;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_rUp.Contains(e.Location)) { StepBy(Step); return; }
            if (_rDown.Contains(e.Location)) { StepBy(-Step); return; }
            _txt.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rect = new RectangleF(1.75f, 1.75f, Math.Max(4f, Width - 4f), Math.Max(4f, Height - 4f));
            Color border = _focus ? AccentFocusColor : (_hoverZone != 0 ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
            {
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                if (_focus)
                {
                    using var halo = new Pen(Color.FromArgb(64, AccentFocusColor), 2.8f);
                    g.DrawPath(halo, p);
                }
                using var pen = new Pen(border, _focus ? 1.75f : 1.25f);
                g.DrawPath(pen, p);
            }

            if (!string.IsNullOrEmpty(UnitText))
            {
                TextRenderer.DrawText(g, UnitText, AppTheme.ChuNhoDam,
                    new Rectangle(_rUp.Left - this.Px(34), 0, this.Px(28), Height), AppTheme.ChuPhu,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            // Cot nut tang/giam ben phai
            using (var pDiv = new Pen(Color.FromArgb(226, 232, 240), 1f))
            {
                g.DrawLine(pDiv, _rUp.Left, this.Px(5), _rUp.Left, Height - this.Px(5));
                g.DrawLine(pDiv, _rUp.Left + this.Px(4), _rUp.Bottom, Width - this.Px(6), _rUp.Bottom);
            }

            void VeStepBtn(Rectangle r, LucideIconKind kind, bool hover)
            {
                if (hover)
                {
                    var rHi = new Rectangle(r.X + this.Px(3), r.Y + this.Px(2), r.Width - this.Px(6), r.Height - this.Px(4));
                    using var pBg = AppTheme.DuongBoGoc(rHi, this.Px(4));
                    using var bBg = new SolidBrush(Color.FromArgb(230, 240, 253));
                    g.FillPath(bBg, pBg);
                }
                int sz = this.Px(12);
                LucideIcons.Draw(g, kind,
                    new RectangleF(r.X + (r.Width - sz) / 2f, r.Y + (r.Height - sz) / 2f, sz, sz),
                    hover ? AppTheme.Chinh : AppTheme.ChuPhu, 2.1f);
            }

            VeStepBtn(_rUp, LucideIconKind.ChevronUp, _hoverZone == 2);
            VeStepBtn(_rDown, LucideIconKind.ChevronDown, _hoverZone == 3);
        }
    }

    /// <summary>
    /// Hop chon Dropdown bo goc co menu tha tuy bien dong bo giao dien (khong dung ComboBox mac dinh xam xit).
    /// </summary>
    internal sealed class OChonBoGoc : Control
    {
        private readonly List<string> _items = new();
        private int _selectedIndex = -1;
        private bool _hover, _open;
        private ToolStripDropDown? _activeDropDown;

        public event EventHandler? SelectedIndexChanged;

        public OChonBoGoc()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = AppTheme.ChuNhap;
            Height = this.Px(40);
            BackColor = AppTheme.NenTrang;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentFocusColor { get; set; } = AppTheme.ChinhSang;

        public IReadOnlyList<string> Items => _items;

        public void DatDanhSach(IEnumerable<string> items, int index = 0)
        {
            _items.Clear();
            _items.AddRange(items);
            SelectedIndex = _items.Count > 0 ? Math.Clamp(index, 0, _items.Count - 1) : -1;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int clamp = _items.Count == 0 ? -1 : Math.Clamp(value, 0, _items.Count - 1);
                if (_selectedIndex == clamp) return;
                _selectedIndex = clamp;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string SelectedText => (_selectedIndex >= 0 && _selectedIndex < _items.Count) ? _items[_selectedIndex] : string.Empty;

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _activeDropDown?.Dispose();
                _activeDropDown = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (IsDisposed || e.Button != MouseButtons.Left || _items.Count == 0) return;

            if (_activeDropDown != null && _activeDropDown.Visible)
            {
                _activeDropDown.Close();
                return;
            }

            _activeDropDown?.Dispose();

            int itemH = this.Px(34);
            int visibleCount = Math.Min(_items.Count, 8);
            int listW = Math.Max(this.Px(148), Width);
            int listH = Math.Max(itemH + 2, visibleCount * itemH + 2);
            int hoverIdx = -1;

            var listBox = new ListBox
            {
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = itemH,
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
                BackColor = AppTheme.NenTrang,
                ForeColor = AppTheme.Chu,
                Font = Font,
                Size = new Size(listW, listH),
                Margin = Padding.Empty,
                Cursor = Cursors.Hand
            };
            listBox.Items.AddRange(_items.Cast<object>().ToArray());
            if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
            {
                listBox.SelectedIndex = _selectedIndex;
                listBox.TopIndex = Math.Max(0, Math.Min(_items.Count - visibleCount, _selectedIndex - visibleCount / 2));
            }

            var dropDown = new ToolStripDropDown
            {
                AutoSize = true,
                Padding = new Padding(1),
                Margin = Padding.Empty,
                BackColor = Color.FromArgb(203, 213, 225),
                DropShadowEnabled = true
            };

            listBox.DrawItem += (_, de) =>
            {
                if (de.Index < 0 || de.Index >= _items.Count) return;
                bool isSel = de.Index == _selectedIndex;
                bool isHover = de.Index == hoverIdx && !isSel;
                Color bg = isSel ? AppTheme.ChipXanh : (isHover ? AppTheme.NenHover : AppTheme.NenTrang);
                Color fg = isSel ? AppTheme.Chinh : AppTheme.Chu;

                using (var b = new SolidBrush(bg))
                    de.Graphics.FillRectangle(b, de.Bounds);

                int padL = this.Px(12);
                int padR = this.Px(26);
                TextRenderer.DrawText(
                    de.Graphics,
                    _items[de.Index],
                    isSel ? AppTheme.ChuDam : Font,
                    new Rectangle(de.Bounds.X + padL, de.Bounds.Y, Math.Max(20, de.Bounds.Width - padL - padR), de.Bounds.Height),
                    fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (isSel)
                {
                    int szCk = this.Px(14);
                    LucideIcons.Draw(
                        de.Graphics,
                        LucideIconKind.Check,
                        new RectangleF(de.Bounds.Right - this.Px(22), de.Bounds.Y + (de.Bounds.Height - szCk) / 2f, szCk, szCk),
                        AppTheme.Chinh,
                        2.2f);
                }
            };

            listBox.MouseMove += (_, me) =>
            {
                int idx = listBox.IndexFromPoint(me.Location);
                if (idx != hoverIdx)
                {
                    hoverIdx = idx;
                    listBox.Invalidate();
                }
            };
            listBox.MouseLeave += (_, _) =>
            {
                if (hoverIdx != -1)
                {
                    hoverIdx = -1;
                    listBox.Invalidate();
                }
            };
            listBox.MouseClick += (_, me) =>
            {
                if (me.Button != MouseButtons.Left) return;
                int idx = listBox.IndexFromPoint(me.Location);
                if (idx >= 0 && idx < _items.Count)
                {
                    dropDown.Close();
                    if (!IsDisposed) SelectedIndex = idx;
                }
            };
            listBox.KeyDown += (_, ke) =>
            {
                if (ke.KeyCode == Keys.Enter && listBox.SelectedIndex >= 0 && listBox.SelectedIndex < _items.Count)
                {
                    int idx = listBox.SelectedIndex;
                    ke.Handled = true;
                    dropDown.Close();
                    if (!IsDisposed) SelectedIndex = idx;
                }
                else if (ke.KeyCode == Keys.Escape)
                {
                    ke.Handled = true;
                    dropDown.Close();
                }
            };

            var host = new ToolStripControlHost(listBox)
            {
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                AutoSize = false,
                Size = new Size(listW, listH)
            };
            dropDown.Items.Add(host);
            _activeDropDown = dropDown;

            _open = true;
            Invalidate();
            dropDown.Closed += (_, _) =>
            {
                if (!IsDisposed)
                {
                    _open = false;
                    Invalidate();
                }
            };

            Point screenBelow = PointToScreen(new Point(0, Height + this.Px(3)));
            Rectangle work = Screen.FromControl(this).WorkingArea;
            int yOffset = (screenBelow.Y + listH + 8 > work.Bottom) ? -(listH + this.Px(5)) : Height + this.Px(3);
            dropDown.Show(this, new Point(0, yOffset));
            BeginInvoke(() =>
            {
                if (!listBox.IsDisposed && listBox.IsHandleCreated)
                    listBox.Focus();
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rect = new RectangleF(1.75f, 1.75f, Math.Max(4f, Width - 4f), Math.Max(4f, Height - 4f));
            Color border = _open ? AccentFocusColor : (_hover ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
            {
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                if (_open)
                {
                    using var halo = new Pen(Color.FromArgb(64, AccentFocusColor), 2.8f);
                    g.DrawPath(halo, p);
                }
                using var pen = new Pen(border, _open ? 1.75f : 1.25f);
                g.DrawPath(pen, p);
            }

            int szIc = this.Px(15);
            LucideIcons.Draw(g, LucideIconKind.ChevronDown,
                new RectangleF(Width - this.Px(24), (Height - szIc) / 2f, szIc, szIc),
                _open ? AppTheme.Chinh : AppTheme.ChuPhu, 2.0f);

            string txt = SelectedText;
            bool isEmptyDefault = _selectedIndex == 0 && txt.StartsWith("Chưa chọn", StringComparison.OrdinalIgnoreCase);
            TextRenderer.DrawText(g, txt, Font,
                new Rectangle(this.Px(11), 0, Math.Max(20, Width - this.Px(34)), Height),
                isEmptyDefault ? AppTheme.ChuPhu : AppTheme.Chu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>
    /// O chon ngay bo goc DPI-safe thay cho DateTimePicker Win32 (khong bao gio bi cat chu so o 144 DPI).
    /// Bam de mo lich MonthCalendar trong ToolStripDropDown.
    /// </summary>
    internal sealed class OChonNgayBoGoc : Control
    {
        private DateTime _value = DateTime.Today;
        private bool _hover, _open;
        private ToolStripDropDown? _activeDrop;

        public event EventHandler? ValueChanged;

        public OChonNgayBoGoc()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = AppTheme.ChuNhap;
            Height = this.Px(38);
            BackColor = AppTheme.NenTrang;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentFocusColor { get; set; } = AppTheme.ChinhSang;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime Value
        {
            get => _value;
            set
            {
                DateTime normalized = value.Date;
                if (_value == normalized) return;
                _value = normalized;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _activeDrop?.Dispose();
                _activeDrop = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (IsDisposed || e.Button != MouseButtons.Left) return;

            _activeDrop?.Dispose();
            var cal = new MonthCalendar
            {
                MaxSelectionCount = 1,
                ShowToday = true,
                ShowTodayCircle = true,
                SelectionStart = _value,
                SelectionEnd = _value,
                Font = AppTheme.ChuNho
            };
            var host = new ToolStripControlHost(cal)
            {
                Margin = Padding.Empty,
                Padding = new Padding(4)
            };
            var drop = new ToolStripDropDown
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = AppTheme.NenTrang
            };
            drop.Items.Add(host);
            _activeDrop = drop;

            cal.DateSelected += (_, args) =>
            {
                if (!IsDisposed)
                    Value = args.Start.Date;
                if (!drop.IsDisposed)
                    drop.Close();
            };

            _open = true;
            Invalidate();
            drop.Closed += (_, _) =>
            {
                if (!IsDisposed)
                {
                    _open = false;
                    Invalidate();
                }
            };
            drop.Show(this, new Point(0, Height + this.Px(3)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rect = new RectangleF(1.75f, 1.75f, Math.Max(4f, Width - 4f), Math.Max(4f, Height - 4f));
            Color border = _open ? AccentFocusColor : (_hover ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
            {
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                if (_open)
                {
                    using var halo = new Pen(Color.FromArgb(64, AccentFocusColor), 2.8f);
                    g.DrawPath(halo, p);
                }
                using var pen = new Pen(border, _open ? 1.75f : 1.25f);
                g.DrawPath(pen, p);
            }

            int szIc = this.Px(16);
            LucideIcons.Draw(g, LucideIconKind.Calendar,
                new RectangleF(Width - this.Px(28), (Height - szIc) / 2f, szIc, szIc),
                _open ? AppTheme.Chinh : AppTheme.ChuPhu, 1.9f);

            string txt = _value.ToString("dd/MM/yyyy");
            TextRenderer.DrawText(g, txt, Font,
                new Rectangle(this.Px(12), 0, Math.Max(40, Width - this.Px(44)), Height),
                AppTheme.Chu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>
    /// Cum nut Radio dang the bo goc hien dai (dung cho Gioi tinh, Khoi phat, Muc do kho chiu).
    /// </summary>
    internal sealed class NhomNutChonDon : Control
    {
        private readonly string[] _options;
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;

        public event EventHandler? SelectedIndexChanged;

        public NhomNutChonDon(params string[] options)
        {
            _options = options;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = AppTheme.ChuThuong;
            Height = this.Px(40);
            BackColor = AppTheme.NenTrang;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentColor { get; set; } = AppTheme.Chinh;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentBg { get; set; } = AppTheme.ChipXanh;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int clamp = value < 0 || value >= _options.Length ? -1 : value;
                if (_selectedIndex == clamp) return;
                _selectedIndex = clamp;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string? SelectedValue => (_selectedIndex >= 0 && _selectedIndex < _options.Length) ? _options[_selectedIndex] : null;

        private Rectangle[] TinhCacO()
        {
            var r = new Rectangle[_options.Length];
            if (_options.Length == 0) return r;
            int gap = this.Px(8);
            int w = Math.Max(20, (Width - gap * (_options.Length - 1)) / _options.Length);
            for (int i = 0; i < _options.Length; i++)
            {
                int x = i * (w + gap);
                int cw = i == _options.Length - 1 ? Width - x : w;
                r[i] = new Rectangle(x, 0, cw, Height);
            }
            return r;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var rects = TinhCacO();
            int hit = -1;
            for (int i = 0; i < rects.Length; i++)
                if (rects[i].Contains(e.Location)) { hit = i; break; }
            if (hit != _hoverIndex) { _hoverIndex = hit; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var rects = TinhCacO();
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].Contains(e.Location))
                {
                    SelectedIndex = i;
                    break;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            var rects = TinhCacO();
            for (int i = 0; i < rects.Length; i++)
            {
                var r = rects[i];
                bool sel = i == _selectedIndex;
                bool hov = i == _hoverIndex;
                Color bg = sel ? AccentBg : (hov ? AppTheme.Nen : AppTheme.NenTrang);
                Color bd = sel ? AccentColor : (hov ? AppTheme.VienDam : Color.FromArgb(203, 213, 225));
                Color fg = sel ? AccentColor : AppTheme.Chu;

                var rf = new RectangleF(r.X + 0.8f, r.Y + 1f, r.Width - 1.8f, r.Height - 2.2f);
                using (var p = AppTheme.DuongBoGoc(rf, this.Px(8)))
                {
                    using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                    using (var pen = new Pen(bd, sel ? 1.65f : 1.2f)) g.DrawPath(pen, p);
                }

                int dDot = this.Px(14);
                var rDot = new RectangleF(r.X + this.Px(10), r.Y + (r.Height - dDot) / 2f, dDot, dDot);
                using (var penDot = new Pen(sel ? AccentColor : AppTheme.VienDam, 1.5f))
                    g.DrawEllipse(penDot, rDot);
                if (sel)
                {
                    int dIn = this.Px(8);
                    using var bIn = new SolidBrush(AccentColor);
                    g.FillEllipse(bIn, rDot.X + (dDot - dIn) / 2f, rDot.Y + (dDot - dIn) / 2f, dIn, dIn);
                }

                int xTxt = (int)rDot.Right + this.Px(7);
                TextRenderer.DrawText(g, _options[i], sel ? AppTheme.ChuDam : AppTheme.ChuThuong,
                    new Rectangle(xTxt, r.Y, Math.Max(20, r.Right - xTxt - this.Px(6)), r.Height),
                    fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    /// <summary>
    /// The checkbox bo goc sang net (dung cho chon nhieu trieu chung o Man 6, Man 6b va Tien su benh nen).
    /// </summary>
    internal sealed class OTichVienBo : Control
    {
        private bool _checked;
        private bool _hover;
        private float _hoverT, _tuHover;
        private readonly Stopwatch _sw = new();
        private readonly System.Windows.Forms.Timer _nhip = new() { Interval = 16 };

        public event EventHandler? CheckedChanged;

        public OTichVienBo(string text, bool checkedInitial = false)
        {
            Text = text;
            _checked = checkedInitial;
            Cursor = Cursors.Hand;
            Font = AppTheme.ChuThuong;
            BackColor = AppTheme.NenTrang;
            Height = this.Px(38);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _nhip.Tick += (_, _) =>
            {
                if (IsDisposed) { _nhip.Stop(); return; }
                float t = Math.Clamp(_sw.ElapsedMilliseconds / 100f, 0f, 1f);
                _hoverT = _tuHover + ((_hover ? 1f : 0f) - _tuHover) * AppTheme.EaseOutCubic(t);
                if (t >= 1f) { _hoverT = _hover ? 1f : 0f; _nhip.Stop(); }
                Invalidate();
            };
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentColor { get; set; } = AppTheme.Chinh;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentBg { get; set; } = AppTheme.ChipXanh;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ChoPhepXuongDong { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _nhip.Stop(); _nhip.Dispose(); }
            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            if (Visible && IsHandleCreated && SystemInformation.UIEffectsEnabled)
            { _tuHover = _hoverT; _sw.Restart(); _nhip.Start(); }
            else { _hoverT = 1f; Invalidate(); }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            if (Visible && IsHandleCreated && SystemInformation.UIEffectsEnabled)
            { _tuHover = _hoverT; _sw.Restart(); _nhip.Start(); }
            else { _hoverT = 0f; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left)
                Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            Color nen = _checked ? AccentBg : AppTheme.Tron(AppTheme.NenTrang, AppTheme.Nen, _hoverT);
            Color vien = _checked ? AccentColor : AppTheme.Tron(Color.FromArgb(203, 213, 225), AccentColor, _hoverT * 0.65f);
            var rect = new RectangleF(0.8f, 0.8f, Width - 2f, Height - 2f);
            using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
            {
                using (var b = new SolidBrush(nen)) g.FillPath(b, p);
                using (var pen = new Pen(vien, _checked ? 1.65f : 1.2f)) g.DrawPath(pen, p);
            }

            int szBox = this.Px(17);
            var rBox = new RectangleF(this.Px(9), (Height - szBox) / 2f, szBox, szBox);
            using (var pBox = AppTheme.DuongBoGoc(rBox, this.Px(5)))
            {
                if (_checked)
                {
                    using var bFill = new SolidBrush(AccentColor);
                    g.FillPath(bFill, pBox);
                    LucideIcons.Draw(g, LucideIconKind.Check,
                        new RectangleF(rBox.X + 2, rBox.Y + 2, szBox - 4, szBox - 4), Color.White, 2.2f);
                }
                else
                {
                    using var bEmpty = new SolidBrush(AppTheme.NenTrang);
                    g.FillPath(bEmpty, pBox);
                    using var penBox = new Pen(AppTheme.VienDam, 1.4f);
                    g.DrawPath(penBox, pBox);
                }
            }

            int xText = (int)rBox.Right + this.Px(8);
            int wText = Math.Max(30, Width - xText - this.Px(7));
            Font fText = _checked
                ? new Font(Font.FontFamily, Font.Size, FontStyle.Bold)
                : Font;
            TextFormatFlags textFlags = ChoPhepXuongDong
                ? (TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix)
                : (TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            Rectangle rText = ChoPhepXuongDong
                ? new Rectangle(xText, this.Px(2), wText, Math.Max(16, Height - this.Px(4)))
                : new Rectangle(xText, 0, wText, Height);
            TextRenderer.DrawText(g, Text, fText,
                rText,
                _checked ? AccentColor : AppTheme.Chu,
                textFlags);
            if (_checked) fText.Dispose();
        }
    }

    /// <summary>
    /// Panel cuon chong vo hinh / de chu va giu thanh cuon doc luon on dinh khi thu phong,
    /// doi trang hoac cuon bang con lan chuot o bat ky vung con nao ben trong.
    /// </summary>
    internal sealed class KhungCuonMuot : PanelMuot
    {
        private Form? _formCha;
        private Control? _noiDungChinh;
        private int _hNoiDung;
        private int _wNoiDung;
        private int _xNoiDung;
        private bool _choDongBo;

        public event Action? CanBoTriLai;

        public KhungCuonMuot()
        {
            AutoScroll = true;
        }

        public void CapNhatKhungCuon(Control noiDung, int xNoiDung, int wNoiDung, int hTong)
        {
            if (IsDisposed) return;
            if (noiDung.Parent != this) Controls.Add(noiDung);
            int wTarget = Math.Max(1, wNoiDung);
            int hTarget = Math.Max(0, hTong);
            if (_noiDungChinh == noiDung &&
                _hNoiDung == hTarget &&
                _wNoiDung == wTarget &&
                _xNoiDung == xNoiDung &&
                noiDung.Width == wTarget &&
                noiDung.Height == hTarget &&
                noiDung.Left == xNoiDung &&
                AutoScrollMinSize.Height == hTarget)
            {
                return;
            }

            _noiDungChinh = noiDung;
            _hNoiDung = hTarget;
            _wNoiDung = wTarget;
            _xNoiDung = xNoiDung;

            int wTruoc = ClientSize.Width;
            if (!AutoScroll) AutoScroll = true;
            if (HorizontalScroll.Enabled) HorizontalScroll.Enabled = false;
            if (HorizontalScroll.Visible) HorizontalScroll.Visible = false;

            int maxScroll = Math.Max(0, _hNoiDung - ClientSize.Height);
            int curY = Math.Clamp(-AutoScrollPosition.Y, 0, maxScroll);

            if (AutoScrollMinSize != new Size(0, _hNoiDung))
                AutoScrollMinSize = new Size(0, _hNoiDung);

            if (noiDung.Left != xNoiDung || noiDung.Top != -curY || noiDung.Width != wTarget || noiDung.Height != _hNoiDung)
                noiDung.SetBounds(xNoiDung, -curY, wTarget, _hNoiDung);

            AdjustFormScrollbars(true);
            PerformLayout();

            int sauMax = Math.Max(0, _hNoiDung - ClientSize.Height);
            int clampedY = Math.Clamp(curY, 0, sauMax);
            if (-AutoScrollPosition.Y != clampedY)
            {
                AutoScrollPosition = new Point(0, clampedY);
                noiDung.Location = new Point(xNoiDung, -clampedY);
            }

            // Neu thanh cuon doc vua hien/an lam thay doi ClientSize.Width -> bo tri lai 1 nhip cho khit khung
            if (ClientSize.Width != wTruoc && IsHandleCreated && !_choDongBo)
            {
                _choDongBo = true;
                BeginInvoke(() =>
                {
                    _choDongBo = false;
                    if (!IsDisposed && Visible)
                        CanBoTriLai?.Invoke();
                });
            }
        }

        public void DongBoThanhCuon()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (!AutoScroll) AutoScroll = true;
            if (HorizontalScroll.Enabled) HorizontalScroll.Enabled = false;
            if (HorizontalScroll.Visible) HorizontalScroll.Visible = false;
            if (_hNoiDung > 0 && AutoScrollMinSize != new Size(0, _hNoiDung))
                AutoScrollMinSize = new Size(0, _hNoiDung);
            AdjustFormScrollbars(true);
            PerformLayout();
            CanBoTriLai?.Invoke();
        }

        private void LenLichDongBo()
        {
            if (IsDisposed || !IsHandleCreated || _choDongBo) return;
            _choDongBo = true;
            BeginInvoke(() =>
            {
                _choDongBo = false;
                if (!IsDisposed && Visible)
                    DongBoThanhCuon();
            });
        }

        private void GanFormCha(Form? moi)
        {
            if (ReferenceEquals(_formCha, moi)) return;
            if (_formCha != null)
            {
                _formCha.ResizeEnd -= OnFormChaSizeChanged;
            }
            _formCha = moi;
            if (_formCha != null)
            {
                _formCha.ResizeEnd += OnFormChaSizeChanged;
            }
        }

        private void OnFormChaSizeChanged(object? sender, EventArgs e) => LenLichDongBo();

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            GanFormCha(FindForm());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            GanFormCha(FindForm());
            LenLichDongBo();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && IsHandleCreated)
                LenLichDongBo();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                GanFormCha(null);
            base.Dispose(disposing);
        }
    }

        /// <summary>
        /// Panel bat DoubleBuffered san va ho tro cuon chuot muot dong bo cho ca KhungCuonMuot lan cac vung cuon chung.
        /// </summary>
        internal class PanelMuot : Panel
        {
            private const int WmVscroll = 0x0115;
            private static bool _daDangKyLocBanhXe;

            private readonly System.Windows.Forms.Timer _nhipCuon = new() { Interval = 14 };
            private double _cuonHienTai;
            private double _cuonDich;
            private bool _dangCuonMuot;

            public PanelMuot()
            {
                if (!_daDangKyLocBanhXe)
                {
                    _daDangKyLocBanhXe = true;
                    try { Application.AddMessageFilter(new BoLocBanhXeCuon()); } catch { }
                }

                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
                _nhipCuon.Tick += (_, _) => NhipCuonTick();
            }

            private int MaxScrollY()
            {
                int contentH = Math.Max(AutoScrollMinSize.Height, DisplayRectangle.Height);
                return Math.Max(0, contentH - ClientSize.Height);
            }

            internal void CuonBanhXeMuot(int delta)
            {
                if (IsDisposed || !IsHandleCreated || !AutoScroll || delta == 0) return;
                int maxScroll = MaxScrollY();
                if (maxScroll <= 0) return;

                double notches = delta / 120.0;
                double stepPx = notches * Math.Max(this.Px(88), VerticalScroll.SmallChange * 5);

                if (AppTheme.GiamChuyenDong || !SystemInformation.UIEffectsEnabled)
                {
                    HuyCuonMuot();
                    int cur = Math.Max(0, -AutoScrollPosition.Y);
                    int next = Math.Clamp((int)Math.Round(cur - stepPx), 0, maxScroll);
                    if (next != cur)
                        AutoScrollPosition = new Point(0, next);
                    return;
                }

                if (!_dangCuonMuot)
                {
                    _cuonHienTai = Math.Max(0, -AutoScrollPosition.Y);
                    _cuonDich = _cuonHienTai;
                }

                _cuonDich = Math.Clamp(_cuonDich - stepPx, 0, maxScroll);
                if (!_dangCuonMuot && Math.Abs(_cuonDich - _cuonHienTai) < 0.5)
                    return;

                _dangCuonMuot = true;
                if (!_nhipCuon.Enabled)
                    _nhipCuon.Start();
            }

            internal void HuyCuonMuot()
            {
                _nhipCuon.Stop();
                _dangCuonMuot = false;
            }

            private void NhipCuonTick()
            {
                if (IsDisposed || !Visible || !IsHandleCreated || !AutoScroll)
                {
                    HuyCuonMuot();
                    return;
                }

                int maxScroll = MaxScrollY();
                _cuonDich = Math.Clamp(_cuonDich, 0, maxScroll);
                double diff = _cuonDich - _cuonHienTai;

                if (Math.Abs(diff) <= 1.0)
                {
                    _cuonHienTai = _cuonDich;
                    HuyCuonMuot();
                }
                else
                {
                    _cuonHienTai += diff * 0.34;
                }

                int targetY = Math.Clamp((int)Math.Round(_cuonHienTai), 0, maxScroll);
                if (Math.Max(0, -AutoScrollPosition.Y) != targetY)
                    AutoScrollPosition = new Point(0, targetY);
            }

            protected override void OnVisibleChanged(EventArgs e)
            {
                base.OnVisibleChanged(e);
                if (!Visible) HuyCuonMuot();
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WmVscroll && _dangCuonMuot)
                    HuyCuonMuot();
                base.WndProc(ref m);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _nhipCuon.Stop();
                    _nhipCuon.Dispose();
                }
                base.Dispose(disposing);
            }

            private sealed class BoLocBanhXeCuon : IMessageFilter
            {
                private const int WM_MOUSEWHEEL = 0x020A;

                public bool PreFilterMessage(ref Message m)
                {
                    if (m.Msg != WM_MOUSEWHEEL || Control.ModifierKeys != Keys.None)
                        return false;

                    Control? target = Control.FromHandle(m.HWnd);
                    if (target == null) return false;
                    Form? topForm = target.FindForm();
                    if (topForm == null || !topForm.Visible) return false;

                    // Khong chan khi dang cuon ben trong TextBox nhieu dong co thanh cuon rieng
                    Point ptScreen = Cursor.Position;
                    Control? hovered = TimControlTaiDiem(topForm, ptScreen);
                    Control? walker = hovered ?? target;
                    if (walker is TextBox tb && tb.Multiline && tb.ScrollBars != ScrollBars.None)
                        return false;

                    PanelMuot? cuon = null;
                    while (walker != null)
                    {
                        if (walker is PanelMuot pm && pm.Visible && pm.IsHandleCreated && pm.AutoScroll)
                        {
                            if (pm.MaxScrollY() > 0)
                            {
                                cuon = pm;
                                break;
                            }
                        }
                        walker = walker.Parent;
                    }
                    if (cuon == null) return false;

                    int delta = (short)((long)m.WParam >> 16);
                    if (delta == 0) return false;

                    cuon.CuonBanhXeMuot(delta);
                    return true;
                }

                private static Control? TimControlTaiDiem(Control root, Point ptScreen)
                {
                    Control current = root;
                    while (true)
                    {
                        Point ptClient = current.PointToClient(ptScreen);
                        Control? child = current.GetChildAtPoint(ptClient, GetChildAtPointSkip.Invisible | GetChildAtPointSkip.Disabled | GetChildAtPointSkip.Transparent);
                        if (child == null)
                            return current;
                        current = child;
                    }
                }
            }
        }

        /// <summary>
        /// Panel bo goc DoubleBuffered co nen/vien tuy bien dung chung cho moi man hinh.
        /// Cai dat INenChoCon de cac FlatButton ben trong khong bao gio lo goc nen khac mau.
        /// </summary>
        internal sealed class TheBoGocPanel : Panel, HealthClient.UI.INenChoCon
        {
            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public int BanKinh { get; set; } = 0;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public Color MauNen { get; set; } = Color.Empty;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public Color MauVien { get; set; } = Color.Empty;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public float DoDayVien { get; set; } = 1.15f;

            public TheBoGocPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            }

            public void VeNenChoCon(Graphics g, Rectangle vung)
            {
                Color nen = MauNen.IsEmpty ? BackColor : MauNen;
                g.Clear(nen);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                if (BanKinh <= 0)
                {
                    base.OnPaintBackground(e);
                    return;
                }

                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color nen = MauNen.IsEmpty ? BackColor : MauNen;
                Color vien = MauVien.IsEmpty ? AppTheme.Vien : MauVien;
                float inset = Math.Max(0.75f, DoDayVien / 2f + 0.25f);
                var rect = new RectangleF(inset, inset, Math.Max(4f, Width - inset * 2f - 0.5f), Math.Max(4f, Height - inset * 2f - 0.5f));
                using var p = AppTheme.DuongBoGoc(rect, this.Px(BanKinh));
                using (var b = new SolidBrush(nen))
                    g.FillPath(b, p);
                using (var pen = new Pen(vien, DoDayVien))
                    g.DrawPath(pen, p);
            }
        }

        internal static class BoTroNhapLieu
        {
            public static bool XuLyEnterChuyenO(Control? activeControl, Control[] thuTuO, Action? khiEnterOCuoi = null)
            {
                if (activeControl == null || thuTuO == null || thuTuO.Length == 0)
                    return false;

                int idx = -1;
                for (int i = 0; i < thuTuO.Length; i++)
                {
                    var c = thuTuO[i];
                    if (c != null && (c == activeControl || c.Contains(activeControl)))
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx < 0) return false;

                if (thuTuO[idx] is ONhapBoGoc onHienTai && onHienTai.Multiline)
                    return false;

                for (int j = idx + 1; j < thuTuO.Length; j++)
                {
                    var next = thuTuO[j];
                    if (next == null || !next.Visible || !next.Enabled) continue;

                    if (next is FormField ff) ff.Focus();
                    else if (next is ONhapBoGoc on) on.Focus();
                    else if (next is O6SoPin pin) pin.Focus();
                    else next.Focus();
                    return true;
                }

                if (khiEnterOCuoi != null)
                {
                    khiEnterOCuoi();
                    return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Thanh phan trang gon gang (&lt;  1 / N  &gt;) dung icon mui ten tron dong bo Goc suc khoe, ho tro phim Left/Right.
        /// </summary>
        internal sealed class ThanhPhanTrang : Control
        {
            private int _trangHienTai = 1;
            private int _tongTrang = 1;
            private int _hoverNut; // 0: none, 1: prev, 2: next
            private Rectangle _rPrev, _rNext;
            private static readonly Font FontSoTrang = new("Segoe UI", 9.5F, FontStyle.Bold);

            public event Action<int>? TrangThayDoi;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public int TrangHienTai => _trangHienTai;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public int TongTrang => _tongTrang;

            public ThanhPhanTrang()
            {
                BackColor = AppTheme.Nen;
                Cursor = Cursors.Default;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Size = new Size(this.Px(168), this.Px(36));
            }

            public void CapNhatTrang(int trangHienTai, int tongTrang)
            {
                _tongTrang = Math.Max(1, tongTrang);
                _trangHienTai = Math.Clamp(trangHienTai, 1, _tongTrang);
                Visible = _tongTrang > 1;
                TinhVungNut();
                Invalidate();
            }

            public bool XuLyPhimDieuHuong(Keys keyData)
            {
                if (!Visible || _tongTrang <= 1) return false;
                if (keyData == Keys.Left && _trangHienTai > 1)
                {
                    ChuyenTrang(_trangHienTai - 1);
                    return true;
                }
                if (keyData == Keys.Right && _trangHienTai < _tongTrang)
                {
                    ChuyenTrang(_trangHienTai + 1);
                    return true;
                }
                return false;
            }

            private void ChuyenTrang(int trangMoi)
            {
                int clamped = Math.Clamp(trangMoi, 1, _tongTrang);
                if (clamped == _trangHienTai) return;
                _trangHienTai = clamped;
                Invalidate();
                TrangThayDoi?.Invoke(_trangHienTai);
            }

            private void TinhVungNut()
            {
                int sz = this.Px(30);
                int y = Math.Max(0, (Height - sz) / 2);
                int center = Width / 2;
                int halfGap = this.Px(46);
                _rPrev = new Rectangle(Math.Max(this.Px(2), center - halfGap - sz), y, sz, sz);
                _rNext = new Rectangle(Math.Min(Width - sz - this.Px(2), center + halfGap), y, sz, sz);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                TinhVungNut();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int hit = (_trangHienTai > 1 && _rPrev.Contains(e.Location)) ? 1
                    : (_trangHienTai < _tongTrang && _rNext.Contains(e.Location)) ? 2
                    : 0;
                Cursor = hit != 0 ? Cursors.Hand : Cursors.Default;
                if (hit != _hoverNut)
                {
                    _hoverNut = hit;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoverNut != 0)
                {
                    _hoverNut = 0;
                    Cursor = Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (e.Button != MouseButtons.Left) return;
                if (_trangHienTai > 1 && _rPrev.Contains(e.Location))
                    ChuyenTrang(_trangHienTai - 1);
                else if (_trangHienTai < _tongTrang && _rNext.Contains(e.Location))
                    ChuyenTrang(_trangHienTai + 1);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);
                if (Width < 40 || Height < 20) return;

                TinhVungNut();

                void VeNut(Rectangle r, bool prev, bool enabled, bool hover)
                {
                    Color fill = !enabled ? Color.FromArgb(241, 245, 249) : (hover ? Color.White : Color.FromArgb(248, 250, 252));
                    Color border = !enabled ? Color.FromArgb(226, 232, 240) : (hover ? AppTheme.Chinh : Color.FromArgb(203, 213, 225));
                    Color iconFg = !enabled ? Color.FromArgb(148, 163, 184) : (hover ? AppTheme.Chinh : Color.FromArgb(30, 41, 59));

                    if (enabled)
                    {
                        using var bShadow = new SolidBrush(Color.FromArgb(24, 15, 23, 42));
                        g.FillEllipse(bShadow, r.X + 1, r.Y + 2, r.Width, r.Height);
                    }
                    using (var b = new SolidBrush(fill)) g.FillEllipse(b, r);
                    using (var p = new Pen(border, hover && enabled ? 1.5f : 1.15f)) g.DrawEllipse(p, r);

                    float szIc = r.Width * 0.48f;
                    LucideIcons.Draw(
                        g,
                        prev ? LucideIconKind.ChevronLeft : LucideIconKind.ChevronRight,
                        new RectangleF(r.X + (r.Width - szIc) / 2f, r.Y + (r.Height - szIc) / 2f, szIc, szIc),
                        iconFg,
                        2.2f);
                }

                VeNut(_rPrev, prev: true, enabled: _trangHienTai > 1, hover: _hoverNut == 1);
                VeNut(_rNext, prev: false, enabled: _trangHienTai < _tongTrang, hover: _hoverNut == 2);

                var rTxt = new Rectangle(_rPrev.Right + this.Px(4), 0, Math.Max(20, _rNext.Left - _rPrev.Right - this.Px(8)), Height);
                TextRenderer.DrawText(g, $"{_trangHienTai} / {_tongTrang}", FontSoTrang, rTxt, AppTheme.TieuDeMau,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
}
