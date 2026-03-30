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
                //下面是原有代码示例，可根据需要切换

                // ========== 方式1：分步声明（推荐，易调试/扩展） ==========
                // 1. 先定义基础数据列表（直接用对象初始化，无需手写JSON）
                var materialList = new List<StagnantDataModel>()
        {
            new StagnantDataModel
            {
                AccCode = "999",
                iRow = "1",
                cInvCode = "SJZB01",
                cInvName = "风扇",
                cInvStd = "ADDA 8038/12V/1.2A/4Pin/300MM/5500RPM",
                qgQty = "100.00",
                cIWhCode = "yonyou门店"
            },
            new StagnantDataModel
            {   
                AccCode = "999",
                iRow = "2",
                cInvCode = "SJDC01",
                cInvName = "三星手机T2",
                cInvStd = "",
                qgQty = "20.000000",
                cIWhCode = "yonyou门店"
            }
        };

                // 2. 测试增加值（一行代码即可添加）
                materialList.Add(new StagnantDataModel
                {
                    AccCode = "999",
                    iRow = "3",          // 新增行号
                    cInvCode = "0330",   // 新增编码
                    cInvName = "华为充电器",
                    cInvStd = "66W/Type-C",
                    qgQty = "50.00",
                    cIWhCode = "yonyou门店"
                });

                // 2. 测试增加值（一行代码即可添加）
                materialList.Add(new StagnantDataModel
                {
                    AccCode = "999",
                    iRow = "3",          // 新增行号
                    cInvCode = "01030701150",   // 新增编码
                    cInvName = "华为充电器",
                    cInvStd = "66W/Type-C",
                    qgQty = "50.00",
                    cIWhCode = "yonyou门店"
                });

                List<TransferRetrun> outRetrun = new List<TransferRetrun>();
                ThisU8Login u8Login = new ThisU8Login();
                u8Login.accId = "999";
                u8Login.sDate = DateTime.Now.ToString();
                u8Login.user = "demo";
                u8Login.pwd = "";
                u8Login.userName = "demo";
                Application.Run(new StagnantWarningForm(materialList, u8Login, out outRetrun));
                var json = JsonConvert.SerializeObject(outRetrun);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\r\n" + ex.StackTrace, "启动错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
