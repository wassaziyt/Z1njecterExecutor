using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ZinjecterExecutor
{
    internal class Gredient_Box : panel
    {
        public Color ColorTop { get; set; }

        public Color ColorBottom { get; set; }
        public RectangleF ClientRectangle { get; private set; }

        protected new void OnPaint(PaintEventArgs e)
        {
            LinearGradientBrush lgb = GetLgb();

            Graphics g = e.Graphics;
            g.FillRectangle(lgb, this.ClientRectangle);

            base.OnPaint(e);
        }

        private LinearGradientBrush GetLgb()
        {
            return new LinearGradientBrush(
                            this.ClientRectangle,
                            this.ColorTop,
                            this.ColorBottom,
                            90F
                        );
        }
    }
}
