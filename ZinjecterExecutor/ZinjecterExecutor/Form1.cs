using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ZinjecterExecutor
{
    public partial class Form1 : Form
    {
        #region Native Interop
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        #endregion

        #region Fields

        private Timer splashTimer;
        private Timer fadeInTimer;
        private Timer fadeOutTimer;
        private Timer minimizeTimer;

        private bool isDragging;
        private Point dragStart;

        private bool isPerformingCloseFade;
        private const int CornerRadius = 25;

        #endregion

        #region Constructor / Initialization

        public Form1()
        {
            InitializeComponent();

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            DoubleBuffered = true;
            UpdateStyles();

            TopMost = true;
            FormBorderStyle = FormBorderStyle.None;

            ConfigureEditorControls();

            splashTimer = new Timer { Interval = 3000 };
            splashTimer.Tick += SplashTimer_Tick;

            fadeInTimer = new Timer { Interval = 15 };
            fadeInTimer.Tick += FadeInTimer_Tick;

            fadeOutTimer = new Timer { Interval = 15 };
            fadeOutTimer.Tick += FadeOutTimer_Tick;

            minimizeTimer = new Timer { Interval = 15 };
            minimizeTimer.Tick += MinimizeTimer_Tick;

            ApplyRoundedCorners();
            UpdateLineNumbers();

            this.Resize += Form1_Resize;
        }

        #endregion

        #region Initialization Helpers

        private void ConfigureEditorControls()
        {
            richTextBox1.BorderStyle = BorderStyle.None;
            richTextBox1.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);
            richTextBox1.WordWrap = false;
            richTextBox1.ScrollBars = RichTextBoxScrollBars.Both;
            richTextBox1.Multiline = true;

            richTextBox2.BorderStyle = BorderStyle.None;
            richTextBox2.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);
            richTextBox2.ReadOnly = true;
            richTextBox2.TabStop = false;
        }

        #endregion

        #region Timers - Splash & Animations

        private void SplashTimer_Tick(object sender, EventArgs e)
        {
            splashTimer.Stop();

            richTextBox1.Visible = true;
            richTextBox2.Visible = true;

            this.Opacity = 0.0;
            fadeInTimer.Start();
        }

        private void FadeInTimer_Tick(object sender, EventArgs e)
        {
            this.Opacity += 0.05;
            if (this.Opacity >= 1.0)
            {
                this.Opacity = 1.0;
                fadeInTimer.Stop();
            }
        }

        private void FadeOutTimer_Tick(object sender, EventArgs e)
        {
            this.Opacity -= 0.05;
            if (this.Opacity <= 0.0)
            {
                fadeOutTimer.Stop();
                this.Close();
                isPerformingCloseFade = false;
            }
        }

        private void MinimizeTimer_Tick(object sender, EventArgs e)
        {
            this.Opacity -= 0.06;
            if (this.Opacity <= 0.0)
            {
                minimizeTimer.Stop();
                this.WindowState = FormWindowState.Minimized;
            }
        }

        #endregion

        #region Rounded Corners & Custom Border

        private void ApplyRoundedCorners()
        {
            var bounds = new Rectangle(0, 0, this.Width, this.Height);
            using (var path = RoundedRect(bounds, CornerRadius))
            {
                this.Region = new Region(path);
            }
            this.Invalidate();
        }

        private GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int diameter = radius * 2;

            if (diameter > bounds.Width) diameter = bounds.Width;
            if (diameter > bounds.Height) diameter = bounds.Height;

            var arcRect = new Rectangle(bounds.Location, new Size(diameter, diameter));

            path.AddArc(arcRect, 180, 90);

            arcRect.X = bounds.Right - diameter;
            path.AddArc(arcRect, 270, 90);

            arcRect.Y = bounds.Bottom - diameter;
            path.AddArc(arcRect, 0, 90);

            arcRect.X = bounds.Left;
            path.AddArc(arcRect, 90, 90);

            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = RoundedRect(ClientRectangle, CornerRadius))
            using (var pen = new Pen(Color.FromArgb(200, 20, 20), 2f))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            ApplyRoundedCorners();

            if (this.WindowState == FormWindowState.Normal)
            {
                if (this.Opacity < 1.0)
                {
                    fadeInTimer.Stop();
                    fadeInTimer.Start();
                }
            }
        }

        #endregion

        #region Line Numbers

        private void UpdateLineNumbers()
        {
            var lines = richTextBox1.Lines;
            int count = (lines?.Length) ?? 1;
            if (count < 1) count = 1;

            var sb = new StringBuilder(count * 3);
            for (int i = 1; i <= count; i++)
            {
                sb.Append(i);
                if (i != count) sb.AppendLine();
            }

            string newText = sb.ToString();
            if (richTextBox2.Text != newText)
            {
                richTextBox2.Text = newText;
            }

            try
            {
                int firstVisibleLine = SendMessage(richTextBox1.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
                if (firstVisibleLine < 0) firstVisibleLine = 0;
                int firstChar = richTextBox2.GetFirstCharIndexFromLine(firstVisibleLine);
                if (firstChar >= 0 && firstChar <= richTextBox2.TextLength)
                {
                    richTextBox2.SelectionStart = firstChar;
                    richTextBox2.ScrollToCaret();
                    richTextBox2.SelectionStart = 0;
                }
            }
            catch
            {
                // Non-fatal
            }
        }

        #endregion

        #region Window Dragging (panel1)

        private void Panel1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                dragStart = new Point(e.X, e.Y);
            }
        }

        private void Panel1_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                var p = PointToScreen(e.Location);
                this.Location = new Point(p.X - dragStart.X, p.Y - dragStart.Y);
            }
        }

        private void Panel1_MouseUp(object sender, MouseEventArgs e)
        {
            isDragging = false;
        }

        #endregion

        #region Button Actions

        private void Button1_Click(object sender, EventArgs e)
        {
            if (isPerformingCloseFade) return;
            isPerformingCloseFade = true;
            fadeOutTimer.Start();
        }

        private void Button2_Click(object sender, EventArgs e)
        {
            if (minimizeTimer.Enabled) return;
            minimizeTimer.Start();
        }

        private void Button3_Click(object sender, EventArgs e)
        {
            // Placeholder
        }

        private void Button4_Click(object sender, EventArgs e)
        {
            richTextBox1.Clear();
            UpdateLineNumbers();
        }

        private void Button5_Click(object sender, EventArgs e)
        {
            // Placeholder
        }

        #endregion

        #region Event Handlers

        private void Label1_Click(object sender, EventArgs e)
        {
        }

        private void Panel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void RichTextBox1_TextChanged(object sender, EventArgs e)
        {
            UpdateLineNumbers();
        }

        private void RichTextBox2_TextChanged(object sender, EventArgs e)
        {
        }

        private void BackgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
        {
        }

        private void PictureBox5_Click_1(object sender, EventArgs e)
        {
        }

        private void PictureBox4_Click(object sender, EventArgs e)
        {
        }

        private void PictureBox3_Click(object sender, EventArgs e)
        {
        }

        private void PictureBox2_Click(object sender, EventArgs e)
        {
        }

        private void PictureBox1_Click(object sender, EventArgs e)
        {
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        #endregion

        #region Overrides

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            ApplyRoundedCorners();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!isPerformingCloseFade && !e.Cancel && !fadeOutTimer.Enabled)
            {
                e.Cancel = true;
                isPerformingCloseFade = true;
                fadeOutTimer.Start();
                return;
            }

            base.OnFormClosing(e);
        }

        #endregion
    }
}
