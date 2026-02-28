using System.Windows.Forms;
using UFIDA.U8.Portal.Proxy.editors;
using UFIDA.U8.Portal.Framework.MainFrames;
using UFIDA.U8.Portal.Proxy.Actions;
using UFIDA.U8.Portal.Framework.Actions;
using UFSoft.U8.Framework.Login.UI;
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web;
using System.Data.SqlClient;
using System.Data;
using Dapper;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using System.Security.Policy;
using System.Xml.Linq;

namespace STRK_Event
{
    public class MyNetUserControl : INetUserControl
    {

        UserControl usercontrol = null;
        private IEditorInput _editInput = null;
        private IEditorPart _editPart = null;
        private string _title;

        /// <summary>
        /// EditorInput
        /// </summary>
        public IEditorInput EditorInput
        {
            get
            {
                return _editInput;
            }
            set
            {
                _editInput = value;
            }
        }

        /// <summary>
        /// EditorPart
        /// </summary>
        public IEditorPart EditorPart
        {
            get
            {
                return _editPart;
            }
            set
            {
                _editPart = value;
            }
        }

        /// <summary>
        /// 页签标题
        /// </summary>
        public string Title
        {
            get
            {
                return this._title;
            }
            set
            {
                this._title = value;
            }
        }
        public bool CloseEvent()
        {
            //throw new Exception("The method or operation is not implemented.");
            return true;
        }
        public string ConStr;
        private string cMenuName;

        public MyNetUserControl(string cMenuName)
        {
            this.cMenuName = cMenuName;
        }

        public NetAction[] CreateToolbar(clsLogin login)
        {
            IActionDelegate nsd = new NetSampleDelegate();
            NetAction[] aclist = new NetAction[0];
            return aclist;

        }

        public Control CreateControl(clsLogin login, string MenuID, string Paramters)
        {
            try
            {
                U8Login.clsLogin u8login = new U8Login.clsLogin();
                if (login != null)
                {
                    u8login.ConstructLogin(login.userToken);
                    string taskId = login.GetTaskID("DP");
                    u8login.set_TaskId(ref taskId);
                }
                if (cMenuName == "呆滞设置")
                {
                    OpenUrlWithParameters("http://172.16.0.66:9055/stagnant-setting", new Dictionary<string, string>
                    {
                        {"AccCode",u8login.get_cAcc_Id()},
                        {"cUser_Id",u8login.cUserId},
                    });
                }
                else if (cMenuName == "呆滞报表") {
                    OpenUrlWithParameters("http://172.16.0.66:9055/inventory-age-report", new Dictionary<string, string>
                    {                    
                        {"AccCode",u8login.get_cAcc_Id()},
                        {"cUser_Id",u8login.cUserId},
                    });
                }


                    return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("CreateControl 异常：" + ex.Message.ToString()+":"+ex.StackTrace.ToString());
            }
            return usercontrol;
        }
        // 简化的核心方法：打开默认浏览器并携带参数
        private bool OpenUrlWithParameters(string baseUrl, Dictionary<string, string> parameters = null)
        {
            try
            {
                // 处理参数
                string query = "";
                if (parameters != null && parameters.Count > 0)
                {
                    var queryParams = HttpUtility.ParseQueryString("");
                    foreach (var param in parameters)
                    {
                        queryParams.Add(param.Key, param.Value ?? "");
                    }
                    query = "?" + queryParams.ToString();
                }
                // 组合完整URL并打开
                Process.Start(new ProcessStartInfo(baseUrl+ query) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
