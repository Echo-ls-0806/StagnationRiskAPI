using System;
using System.Collections.Generic;
using System.Windows.Forms;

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
                var items = new List<StagnantItem>
                {
                    new StagnantItem { AccCode = "001", WarehouseName = "STD", MaterialCode = "001", MaterialName = "A", StagnantQty = 60m, ThisTransfer = 60m },
                    new StagnantItem { AccCode = "002", WarehouseName = "STB", MaterialCode = "002", MaterialName = "B", StagnantQty = 20m, ThisTransfer = 10m }
                };

                var materialCodes = new List<string> { "01021102", "010204" };
                Application.Run(new StagnantWarningForm(materialCodes));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\r\n" + ex.StackTrace, "Æô¶¯´íÎó", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
