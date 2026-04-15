using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;

namespace DL_Counter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }

    public class Form1 : Form
    {
        private Label lblCounter;
        private Button reset, setCount, setRange, exitBtn;
        private int count = 0;

        private Rectangle activeRange;
        private bool rangeSet = false;
        private GlobalMouseHook mouseHook;

        private DateTime lastClickTime = DateTime.MinValue;
        private System.Windows.Forms.Timer warningTimer;

        private Form rangeRectForm;

        private bool dragging = false;
        private Point dragStartPoint;

        public Form1()
        {
            this.Text = "DL Counter";
            this.FormBorderStyle = FormBorderStyle.None;
            this.ClientSize = new Size(260, 220);
            this.BackColor = Color.Black;
            this.TopMost = true;

            lblCounter = new Label();
            lblCounter.Text = count.ToString("D3");
            lblCounter.ForeColor = Color.Red;
            lblCounter.BackColor = Color.Black;
            lblCounter.Font = new Font("Malgun Gothic", 72, FontStyle.Bold);
            lblCounter.Dock = DockStyle.Top;
            lblCounter.TextAlign = ContentAlignment.MiddleCenter;
            lblCounter.Height = 110;
            this.Controls.Add(lblCounter);

            lblCounter.MouseDown += (s, e) => this.OnMouseDown(e);
            lblCounter.MouseMove += (s, e) => this.OnMouseMove(e);
            lblCounter.MouseUp += (s, e) => this.OnMouseUp(e);

            warningTimer = new System.Windows.Forms.Timer() { Interval = 1000 };
            warningTimer.Tick += (s, e) => {
                lblCounter.Text = count.ToString("D3");
                lblCounter.Font = new Font("Malgun Gothic", 72, FontStyle.Bold);
                warningTimer.Stop();
            };

            // --- リセットボタンに確認ダイアログ ---
            reset = new Button() { Text = "リセット", Location = new Point(40, 170), Size = new Size(80, 30) };
            reset.BackColor = Color.LightGray;
            reset.ForeColor = Color.Black;
            reset.Font = new Font("MS UI Gothic", 10, FontStyle.Bold);
            reset.Click += (s, e) =>
            {
                if (MessageBox.Show("カウントをリセットしますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    count = 0;
                    UpdateDisplay();
                }
            };
            this.Controls.Add(reset);

            setCount = new Button() { Text = "数値入力", Location = new Point(140, 130), Size = new Size(80, 30) };
            setCount.BackColor = Color.LightGray;
            setCount.ForeColor = Color.Black;
            setCount.Font = new Font("MS UI Gothic", 10, FontStyle.Bold);
            setCount.Click += (s, e) => ShowLargeInputBox();
            this.Controls.Add(setCount);

            setRange = new Button() { Text = "範囲設定", Location = new Point(40, 130), Size = new Size(80, 30) };
            setRange.BackColor = Color.LightGray;
            setRange.ForeColor = Color.Black;
            setRange.Font = new Font("MS UI Gothic", 10, FontStyle.Bold);
            setRange.Click += (s, e) => StartRangeSelection();
            this.Controls.Add(setRange);

            exitBtn = new Button() { Text = "終了", Location = new Point(140, 170), Size = new Size(80, 30) };
            exitBtn.BackColor = Color.Yellow;
            exitBtn.ForeColor = Color.Black;
            exitBtn.Font = new Font("MS UI Gothic", 10, FontStyle.Bold);
            exitBtn.Click += (s, e) => {
                if (MessageBox.Show("本当に終了しますか？", "確認", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    this.Close();
            };
            this.Controls.Add(exitBtn);

            this.MouseDown += Form_MouseDown;
            this.MouseMove += Form_MouseMove;
            this.MouseUp += Form_MouseUp;

            mouseHook = new GlobalMouseHook();
            mouseHook.MouseLeftButtonDown += MouseHook_MouseLeftButtonDown;
            mouseHook.Start();

            // --- 前回カウント読み込み ---
            LoadCount();
        }

        // ドラッグ移動
        private void Form_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                dragStartPoint = e.Location;
            }
        }

        private void Form_MouseMove(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                this.Left += e.X - dragStartPoint.X;
                this.Top += e.Y - dragStartPoint.Y;
            }
        }

        private void Form_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                dragging = false;
        }

        private void MouseHook_MouseLeftButtonDown(object sender, GlobalMouseHook.MouseEventExtArgs e)
        {
            if (!rangeSet) return;
            Point p = new Point(e.X, e.Y);

            if (activeRange.Contains(p))
            {
                if (this.IsHandleCreated)
                {
                    this.BeginInvoke((Action)(() =>
                    {
                        double elapsed = (DateTime.Now - lastClickTime).TotalSeconds;
                        if (elapsed < 5)
                        {
                            lblCounter.Font = new Font("MS UI Gothic", 20, FontStyle.Bold);
                            lblCounter.Text = "連打すんな！！";
                            warningTimer.Stop();
                            warningTimer.Start();
                            return;
                        }

                        count++;
                        lastClickTime = DateTime.Now;
                        UpdateDisplay();
                        WriteLog();
                    }));
                }
            }
        }

        private void UpdateDisplay() => lblCounter.Text = count.ToString("D3");

        private void WriteLog()
        {
            try
            {
                string logEntry = $"{DateTime.Now:yyyy/MM/dd HH:mm:ss} - Count: {count:D3}{Environment.NewLine}";
                File.AppendAllText("log.txt", logEntry);
            }
            catch { }
        }

        private void ShowLargeInputBox()
        {
            using (Form f = new Form())
            {
                f.Text = "カウント設定";
                f.Size = new Size(300, 150);
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.StartPosition = FormStartPosition.Manual;

                int x = this.Bounds.Right + 10;
                int y = this.Bounds.Top;
                if (x + f.Width > Screen.PrimaryScreen.Bounds.Right) x = this.Bounds.Left - f.Width - 10;
                if (y + f.Height > Screen.PrimaryScreen.Bounds.Bottom) y = Screen.PrimaryScreen.Bounds.Bottom - f.Height - 10;
                f.Location = new Point(x, y);

                TextBox tb = new TextBox()
                {
                    Location = new Point(20, 20),
                    Size = new Size(240, 50),
                    Font = new Font("Consolas", 24),
                    Text = count.ToString()
                };
                Button btn = new Button()
                {
                    Text = "OK",
                    Location = new Point(100, 75),
                    Size = new Size(80, 30),
                    DialogResult = DialogResult.OK
                };
                f.Controls.Add(tb);
                f.Controls.Add(btn);
                f.AcceptButton = btn;

                if (f.ShowDialog() == DialogResult.OK)
                {
                    if (int.TryParse(tb.Text, out int n))
                    {
                        count = n;
                        UpdateDisplay();
                    }
                }
            }
        }

        private void StartRangeSelection()
        {
            using (var overlay = new OverlayForm())
            {
                if (overlay.ShowDialog() == DialogResult.OK)
                {
                    activeRange = overlay.SelectedRect;
                    rangeSet = true;
                    ShowVisualRange(activeRange);
                }
            }
        }

        private void ShowVisualRange(Rectangle rect)
        {
            if (rangeRectForm != null) rangeRectForm.Close();

            rangeRectForm = new Form();
            rangeRectForm.FormBorderStyle = FormBorderStyle.None;
            rangeRectForm.StartPosition = FormStartPosition.Manual;
            rangeRectForm.Bounds = rect;
            rangeRectForm.TopMost = true;
            rangeRectForm.BackColor = Color.Lime;
            rangeRectForm.TransparencyKey = Color.Lime;
            rangeRectForm.ShowInTaskbar = false;

            rangeRectForm.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.Red, 3))
                    e.Graphics.DrawRectangle(p, 0, 0, rect.Width - 1, rect.Height - 1);
            };

            int exstyle = GetWindowLong(rangeRectForm.Handle, GWL_EXSTYLE);
            SetWindowLong(rangeRectForm.Handle, GWL_EXSTYLE, exstyle | WS_EX_LAYERED | WS_EX_TRANSPARENT);

            rangeRectForm.Show();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveCount(); // カウント保存
            if (mouseHook != null) mouseHook.Stop();
            if (rangeRectForm != null) rangeRectForm.Close();
            base.OnFormClosed(e);
        }

        private void LoadCount()
        {
            try
            {
                if (File.Exists("count.dat"))
                {
                    string s = File.ReadAllText("count.dat");
                    if (int.TryParse(s, out int n))
                        count = n;
                }
            }
            catch { }
            UpdateDisplay();
        }

        private void SaveCount()
        {
            try
            {
                File.WriteAllText("count.dat", count.ToString());
            }
            catch { }
        }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_LAYERED = 0x80000;
        private const int WS_EX_TRANSPARENT = 0x20;
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    }

    public class OverlayForm : Form
    {
        public Rectangle SelectedRect { get; private set; }
        private Point startPoint;
        private bool selecting = false;
        private Rectangle currentRect;

        public OverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.TopMost = true;
            this.BackColor = Color.LightGray;
            this.Opacity = 0.3;
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Cross;
            this.KeyPreview = true;

            this.MouseDown += OverlayForm_MouseDown;
            this.MouseMove += OverlayForm_MouseMove;
            this.MouseUp += OverlayForm_MouseUp;
            this.KeyDown += OverlayForm_KeyDown;
        }

        private void OverlayForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { startPoint = e.Location; selecting = true; }
        }

        private void OverlayForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (selecting)
            {
                currentRect = new Rectangle(
                    Math.Min(startPoint.X, e.X), Math.Min(startPoint.Y, e.Y),
                    Math.Abs(e.X - startPoint.X), Math.Abs(e.Y - startPoint.Y));
                this.Invalidate();
            }
        }

        private void OverlayForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && selecting)
            {
                SelectedRect = currentRect;
                selecting = false;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void OverlayForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { this.DialogResult = DialogResult.Cancel; this.Close(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (selecting)
            {
                using (var pen = new Pen(Color.Red, 3))
                    e.Graphics.DrawRectangle(pen, currentRect);
            }
        }
    }

    public class GlobalMouseHook
    {
        public class MouseEventExtArgs : EventArgs
        {
            public int X { get; }
            public int Y { get; }
            public MouseEventExtArgs(int x, int y) { X = x; Y = y; }
        }

        public event EventHandler<MouseEventExtArgs> MouseLeftButtonDown;
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private IntPtr hookId = IntPtr.Zero;
        private LowLevelMouseProc proc;

        public GlobalMouseHook() { proc = HookCallback; }

        public void Start()
        {
            if (hookId != IntPtr.Zero) return;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                hookId = SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        public void Stop()
        {
            if (hookId != IntPtr.Zero) { UnhookWindowsHookEx(hookId); hookId = IntPtr.Zero; }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_LBUTTONDOWN)
            {
                MSLLHOOKSTRUCT hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                MouseLeftButtonDown?.Invoke(this, new MouseEventExtArgs(hookStruct.pt.x, hookStruct.pt.y));
            }
            return CallNextHookEx(hookId, nCode, wParam, lParam);
        }

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x; public int y; }
        [StructLayout(LayoutKind.Sequential)] private struct MSLLHOOKSTRUCT { public POINT pt; public int mouseData; public int flags; public int time; public IntPtr dwExtraInfo; }
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
