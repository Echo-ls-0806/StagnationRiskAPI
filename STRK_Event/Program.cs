using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Web.UI.WebControls;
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
               var _materialItems = JsonConvert.DeserializeObject<List<StagnantDataModel>>("[\r\n    {\r\n        \"iRow\": \"1\",\r\n        \"cInvCode\": \"0330\",\r\n        \"cInvName\": \"风扇\",\r\n        \"cInvStd\": \"ADDA 8038/12V/1.2A/4Pin/300MM/5500RPM\",\r\n        \"qgQty\": \"100.00\",\r\n        \"StagnantQty\": 0.0,\r\n        \"cbdefine1\":\"yonyou门店\"\r\n    },\r\n    {\r\n        \"iRow\": \"2\",\r\n        \"cInvCode\": \"0331\",\r\n        \"cInvName\": \"三星手机T2\",\r\n        \"cInvStd\": \"\",\r\n        \"qgQty\": \"20.000000\",\r\n        \"StagnantQty\": 0.0,\r\n        \"cbdefine1\":\"yonyou门店\"\r\n    }\r\n]");
                List<TransferRetrun> outRetrun = new List<TransferRetrun>();
                ThisU8Login u8Login=new ThisU8Login();
                u8Login.accId = "999";
                u8Login.sDate = DateTime.Now.ToString();
                u8Login.user = "demo";
                u8Login.pwd = "";
                u8Login.userName ="demo";
                Application.Run(new StagnantWarningForm(_materialItems, u8Login, out outRetrun));
                var json = JsonConvert.SerializeObject(outRetrun);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\r\n" + ex.StackTrace, "启动错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
