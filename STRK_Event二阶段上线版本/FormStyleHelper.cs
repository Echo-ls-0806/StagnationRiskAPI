using System;
using System.Drawing;
using System.Windows.Forms;

namespace STRK_Event
{
    public static class FormStyleHelper
    {
        public static void SetButtonRound(Button btn, int radius)
        {
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            Rectangle rect = new Rectangle(0, 0, btn.Width, btn.Height);
            path.AddArc(new Rectangle(rect.X, rect.Y, diameter, diameter), 180, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Y, diameter, diameter), 270, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter), 0, 90);
            path.AddArc(new Rectangle(rect.X, rect.Bottom - diameter, diameter, diameter), 90, 90);
            path.CloseAllFigures();
            btn.Region = new Region(path);
        }

        public static void SetFormRound(Form form, int radius)
        {
            int width = form.Width;
            int height = form.Height;
            if (width <= 0 || height <= 0) return;

            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            Rectangle rect = new Rectangle(0, 0, width, height);
            path.AddArc(new Rectangle(rect.X, rect.Y, diameter, diameter), 180, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Y, diameter, diameter), 270, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter), 0, 90);
            path.AddArc(new Rectangle(rect.X, rect.Bottom - diameter, diameter, diameter), 90, 90);
            path.CloseAllFigures();
            form.Region = new Region(path);
        }

        public static void ApplyGridStyle(DataGridView dgv)
        {
            dgv.EnableHeadersVisualStyles = false;
            dgv.GridColor = Color.FromArgb(214, 224, 236);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(220, 236, 252);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 30, 30);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Î¢ÈíÑÅºÚ", 9F, FontStyle.Bold);
            dgv.DefaultCellStyle.BackColor = Color.White;
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(45, 45, 45);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(203, 224, 245);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 20, 20);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 250, 255);
            dgv.DefaultCellStyle.Font = new Font("Î¢ÈíÑÅºÚ", 9F, FontStyle.Regular);
            dgv.RowTemplate.Height = 30;
        }
    }
}
