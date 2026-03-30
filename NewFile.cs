// FormThemeManager.cs
using System.Drawing;
using System.Windows.Forms;

public static class FormThemeManager
{
    // 定义统一的视觉规范（参考 StagnantWarningForm 的实际样式）
    private static readonly Font DefaultFont = new Font("微软雅黑", 9F);
    private static readonly Font LabelBoldFont = new Font("微软雅黑", 9F, FontStyle.Bold);
    private static readonly Color BackColor = Color.FromArgb(240, 240, 240); // 或 SystemColors.Control
    private static readonly Padding DefaultPadding = new Padding(3);

    public static void ApplyTo(Form form)
    {
        if (form == null) return;

        form.Font = DefaultFont;
        form.BackColor = BackColor;

        foreach (Control ctrl in GetAllControls(form))
        {
            ApplyStyle(ctrl);
        }
    }

    private static void ApplyStyle(Control ctrl)
    {
        ctrl.Font = DefaultFont;
        ctrl.Margin = DefaultPadding;
        ctrl.Padding = DefaultPadding;

        switch (ctrl)
        {
            case Label label:
                label.Font = LabelBoldFont;
                label.ForeColor = Color.FromArgb(64, 64, 64);
                break;

            case TextBox or ComboBox:
                ctrl.BackColor = Color.White;
                ctrl.ForeColor = Color.Black;
                break;

            case Button btn:
                btn.FlatStyle = FlatStyle.Standard;
                btn.Font = DefaultFont;
                btn.UseVisualStyleBackColor = true; // 保持系统默认按钮样式
                break;
        }
    }

    private static IEnumerable<Control> GetAllControls(Control parent)
    {
        var stack = new Stack<Control>();
        stack.Push(parent);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;

            foreach (Control child in current.Controls)
                stack.Push(child);
        }
    }
}