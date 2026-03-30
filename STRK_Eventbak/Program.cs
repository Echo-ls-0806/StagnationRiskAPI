using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

namespace STRK_Event
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                // sample data for debugging
                var items = new List<StagnantItem>
                {
                    new StagnantItem { AccCode = "001", WarehouseName = "科利仓", MaterialCode = "A001", MaterialName = "零件A", StagnantQty = 60m, ThisTransfer = 0m },
                    new StagnantItem { AccCode = "001", WarehouseName = "原材料仓", MaterialCode = "B002", MaterialName = "零件B", StagnantQty = 10m, ThisTransfer = 0m }
                };

                // Host the UserControl inside a Form for Application.Run
                using (var mainForm = new Form())
                using (var ctrl = new StagnantTransferForm(items))
                {
                    mainForm.Text = "调拨维护";
                    mainForm.StartPosition = FormStartPosition.CenterScreen;
                    mainForm.FormBorderStyle = FormBorderStyle.FixedSingle;
                    mainForm.MaximizeBox = false;
                    mainForm.MinimizeBox = false;
                    mainForm.ClientSize = new Size(900, 640);

                    ctrl.Dock = DockStyle.Fill;
                    mainForm.Controls.Add(ctrl);

                    // forward save/close events to close the form
                    //ctrl.SaveClicked += (s, e) => { try { mainForm.DialogResult = DialogResult.OK; } catch { } mainForm.Close(); };
                    //ctrl.CloseClicked += (s, e) => { try { mainForm.DialogResult = DialogResult.Cancel; } catch { } mainForm.Close(); };

                    Application.Run(mainForm);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\r\n" + ex.StackTrace, "启动错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
