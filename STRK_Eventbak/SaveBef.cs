using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Xml;
using UFIDA.U8.MomServiceCommon;
using Dapper;
using System.Windows.Forms;
using U8Login;
using System.Reflection;
using Newtonsoft.Json;
using System.Drawing;
using System.Net;
using System.IO;
using Newtonsoft.Json.Linq;

namespace STRK_Event
{
    public class SaveBef
    {
        public bool QGDSaveBefore(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);

                    // .NET 3.5 兼容：自定义空值判断
                    bool IsBlank(string value)
                    {
                        return value == null || value.Trim().Length == 0;
                    }

                    var headitem = head.selectSingleNode("//z:row").attributes;
                   
                    string KFFieldName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='库房'", "").FirstOrDefault().ToLower();
                    string KFname = headitem.getNamedItem(KFFieldName).text;
                    if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse left join Warehouse on Warehouse.cWhCode=Whcode and AccCode=@AccCode", new { AccCode = login .get_cAcc_Id()}).Any())
                    {
                        return true;
                    } 
                    List<FilterItem> filters = new List<FilterItem>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string cinvcode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;

                        if (!IsBlank(cinvcode))
                        {
                            filters.Add(new FilterItem { MaterialCode = cinvcode.Trim() });
                        }
                    }

                    if (filters.Count == 0)
                        return true;

                    // 调用远程API
                    try
                    {
                        string apiUrl = "http://172.16.0.66:9055/api/DzReport/DzData";
                        List<string>[] payload = filters.Select(f => new List<string> { f.MaterialCode }).ToArray();
                        string reqJson = JsonConvert.SerializeObject(payload);

                        HttpWebRequest request = (HttpWebRequest)WebRequest.Create(apiUrl);
                        request.Method = "POST";
                        request.ContentType = "application/json";
                        request.Timeout = 60000; // 60秒超时

                        using (Stream reqStream = request.GetRequestStream())
                        using (StreamWriter sw = new StreamWriter(reqStream, Encoding.UTF8))
                        {
                            sw.Write(reqJson);
                        }

                        List<JObject> reportData = new List<JObject>();
                        using (HttpWebResponse resp = (HttpWebResponse)request.GetResponse())
                        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        {
                            string respJson = sr.ReadToEnd();
                            ApiResponse<List<JObject>> apiResp = JsonConvert.DeserializeObject<ApiResponse<List<JObject>>>(respJson);
                            if (apiResp != null && apiResp.success && apiResp.data != null)
                            {
                                reportData = apiResp.data;
                            }
                        }

                        if (reportData == null)
                            reportData = new List<JObject>();

                        if (reportData.Count > 0)
                        {
                            string refuseReason;
                            bool allow = ShowStagnantDialog(reportData, out refuseReason);
                            if (allow)
                            {
                                return true;
                            }
                            if (refuseReason == "用户取消操作")
                            {
                                errmsg = "取消保存";
                                return false;
                            }

                            string DefReason = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='请购理由'", "").FirstOrDefault().ToLower();

                            var chdefine5Node = headitem.getNamedItem(DefReason);
                            if (chdefine5Node == null)
                            {
                                var newAttr = head.createAttribute(DefReason);
                                newAttr.text = refuseReason;
                                headitem.setNamedItem(newAttr);
                            }
                            else
                            {
                                chdefine5Node.text = refuseReason;
                            }
                            return true;
                        }
                    }
                    catch (Exception exApi)
                    {
                        MessageBox.Show("获取远程呆滞数据失败: " + exApi.Message + "\r\n" + exApi.StackTrace);
                        return true; // 接口失败不阻塞保存
                    }

                    return true;
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + "\r\n" + ee.StackTrace);
                return true;
            }
        }

        private class FilterItem
        {
            public string cwhname { get; set; }
            public string MaterialCode { get; set; }
        }

        private static bool ShowReasonDialog(out string reason)
        {
            reason = string.Empty;
            string resultReason = string.Empty;
            using (Form form = new Form())
            using (Label lbl = new Label())
            using (TextBox txt = new TextBox())
            using (Button btnOk = new Button())
            using (Button btnCancel = new Button())
            {
                form.Text = "请购理由";
                form.StartPosition = FormStartPosition.CenterParent;
                form.Size = new Size(460, 260);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = Color.White;

                lbl.AutoSize = false;
                lbl.Text = "请输入不调拨理由：";
                lbl.Location = new Point(16, 16);
                lbl.Size = new Size(420, 20);
                lbl.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);

                txt.Multiline = true;
                txt.Location = new Point(16, 44);
                txt.Size = new Size(420, 120);
                txt.ScrollBars = ScrollBars.Vertical;
                txt.BorderStyle = BorderStyle.FixedSingle;

                btnOk.Text = "确定";
                btnOk.Location = new Point(256, 180);
                btnOk.Size = new Size(80, 30);
                btnOk.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                btnOk.BackColor = Color.FromArgb(52, 152, 219);
                btnOk.ForeColor = Color.White;
                SetButtonRound(btnOk, 6);
                btnOk.Click += delegate (object s, EventArgs e)
                {
                    if (txt.Text == null || txt.Text.Trim().Length == 0)
                    {
                        MessageBox.Show("请填写不调拨理由", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    resultReason = txt.Text.Trim();
                    form.DialogResult = DialogResult.OK;
                    form.Close();
                };

                btnCancel.Text = "取消";
                btnCancel.Location = new Point(356, 180);
                btnCancel.Size = new Size(80, 30);
                btnCancel.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                btnCancel.BackColor = Color.FromArgb(231, 76, 60);
                btnCancel.ForeColor = Color.White;
                SetButtonRound(btnCancel, 6);
                btnCancel.Click += delegate (object s, EventArgs e)
                {
                    form.DialogResult = DialogResult.Cancel;
                    form.Close();
                };

                form.Controls.Add(lbl);
                form.Controls.Add(txt);
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);

                DialogResult dialogResult = form.ShowDialog();
                if (dialogResult == DialogResult.OK)
                {
                    reason = resultReason;
                    return true;
                }

                reason = string.Empty;
                return false;
            }
        }

        private static void SetButtonRound(Button btn, int radius)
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
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
        }

        // .NET 3.5 专属：动态列 + 自适应列宽（无MaxWidth/MinWidth）
        private static bool ShowStagnantDialog(List<JObject> data, out string reason)
        {
            reason = string.Empty;
            using (Form form = new Form())
            using (DataGridView dgv = new DataGridView())
            using (Button btnYes = new Button())
            using (Button btnNo = new Button())
            using (Label lblPrompt = new Label())
            {
                string capturedReason = string.Empty;
                form.Text = "呆滞物料警告";
                form.StartPosition = FormStartPosition.CenterScreen;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;

                // .NET 3.5 兼容：动态调整窗体宽度（手动替代Math.Min）
                int formWidth = 580;
                if (data.Count > 0)
                {
                    formWidth += data.First().Properties().Count() * 30; // 每列多分配30像素，避免拥挤
                }
                formWidth = formWidth > 1200 ? 1200 : formWidth; // 最大宽度1200
                form.ClientSize = new Size(formWidth, 460);

                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = Color.White;

                int margin = 12;

                // 提示标签
                lblPrompt.AutoSize = false;
                lblPrompt.Text = "以上存货涉及呆滞，是否进行调拨处理？";
                lblPrompt.Font = new Font("Microsoft YaHei", 10F, FontStyle.Bold);
                lblPrompt.TextAlign = ContentAlignment.MiddleLeft;
                lblPrompt.BackColor = Color.Transparent;
                lblPrompt.Height = 36;
                lblPrompt.Dock = DockStyle.Top;
                lblPrompt.Padding = new Padding(margin, 6, margin, 6);

                // DataGridView 基础配置（纯.NET 3.5 支持）
                dgv.ReadOnly = true;
                dgv.AllowUserToAddRows = false;
                dgv.AllowUserToDeleteRows = false;
                dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgv.MultiSelect = false;
                dgv.AutoGenerateColumns = false;
                dgv.RowHeadersVisible = false;
                dgv.AllowUserToResizeRows = false;
                dgv.RowTemplate.Height = 26;
                dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);
                dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
                dgv.DefaultCellStyle.SelectionForeColor = Color.White;
                dgv.DefaultCellStyle.Font = new Font("Microsoft YaHei", 9F, FontStyle.Regular);
                dgv.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
                dgv.GridColor = Color.FromArgb(220, 220, 220);
                dgv.BorderStyle = BorderStyle.FixedSingle;

                // 表头样式
                dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
                dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
                dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgv.ColumnHeadersHeight = 28;

                // 动态创建列（适配.NET 3.5）
                if (data.Count > 0)
                {
                    List<string> columnNames = data.First().Properties().Select(p => p.Name).ToList();
                    int columnCount = columnNames.Count;
                    int baseFillWeight = 100 / Math.Max(1, columnCount); // 均分填充权重

                    foreach (string colName in columnNames)
                    {
                        DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
                        column.Name = colName;
                        column.HeaderText = colName;
                        column.DataPropertyName = colName;
                        column.MaxInputLength = 500; // .NET 3.5 支持（仅DataGridViewTextBoxColumn有）

                        // 数字列右对齐，文本列左对齐
                        if (IsNumericColumn(data, colName))
                        {
                            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                            column.DefaultCellStyle.Format = "F4";
                            column.FillWeight = baseFillWeight;
                        }
                        else
                        {
                            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                            column.FillWeight = baseFillWeight;
                        }

                        dgv.Columns.Add(column);
                    }

                    // 转换数据源
                    DataTable dt = ConvertJObjectListToDataTable(data);
                    dgv.DataSource = dt;

                    // ========== .NET 3.5 列宽自适应核心逻辑（替代MaxWidth/MinWidth） ==========
                    // 1. 先让列自动适配内容
                    dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                    // 2. 手动遍历列，限制宽度范围（替代MaxWidth/MinWidth）
                    foreach (DataGridViewColumn col in dgv.Columns)
                    {
                        // 计算表头最小宽度（保证表头文字完整）
                        Size headerSize = TextRenderer.MeasureText(col.HeaderText, col.HeaderCell.Style.Font);
                        int minWidth = headerSize.Width + 20; // 加20像素边距

                        // 手动限制宽度：最小80，最大300
                        if (col.Width < 80)
                        {
                            col.Width = 80;
                        }
                        else if (col.Width > 300)
                        {
                            col.Width = 300;
                        }

                        // 兜底：如果列数过多，强制填充模式
                        if (columnCount > 8 && col.AutoSizeMode != DataGridViewAutoSizeColumnMode.Fill)
                        {
                            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        }
                    }
                }

                // 设置DataGridView位置和大小
                dgv.Dock = DockStyle.Top;
                dgv.Height = form.ClientSize.Height - lblPrompt.Height - 80;

                // 添加控件
                form.Controls.Add(lblPrompt);
                form.Controls.Add(dgv);

                // 按钮样式
                btnYes.Text = "调拨";
                btnYes.Size = new Size(110, 36);
                btnYes.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                btnYes.BackColor = Color.FromArgb(52, 152, 219);
                btnYes.ForeColor = Color.White;
                btnYes.FlatStyle = FlatStyle.Flat;
                btnYes.FlatAppearance.BorderSize = 0;
                btnYes.Anchor = AnchorStyles.Bottom;
                SetButtonRound(btnYes, 6);
                btnYes.Click += delegate (object s, EventArgs e)
                {
                    StagnantTransferForm form1 = new StagnantTransferForm();
                    form1.ShowDialog();
                    //form.DialogResult = DialogResult.Yes;
                    //form.Close();
                };

                btnNo.Text = "不调拨";
                btnNo.Size = new Size(110, 36);
                btnNo.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                btnNo.BackColor = Color.FromArgb(231, 76, 60);
                btnNo.ForeColor = Color.White;
                btnNo.FlatStyle = FlatStyle.Flat;
                btnNo.FlatAppearance.BorderSize = 0;
                btnNo.Anchor = AnchorStyles.Bottom;
                SetButtonRound(btnNo, 6);
                btnNo.Click += delegate (object s, EventArgs e)
                {
                    string input;
                    if (!ShowReasonDialog(out input)) return;
                    capturedReason = input;
                    form.DialogResult = DialogResult.No;
                    form.Close();
                };

                // 按钮居中
                int btnSpacing = 16;
                int buttonsTotal = btnYes.Width + btnNo.Width + btnSpacing;
                int startX = (form.ClientSize.Width - buttonsTotal) / 2;
                int btnY = form.ClientSize.Height - margin - btnYes.Height;
                btnYes.Location = new Point(startX, btnY);
                btnNo.Location = new Point(startX + btnYes.Width + btnSpacing, btnY);

                form.Controls.Add(btnYes);
                form.Controls.Add(btnNo);

                // .NET 3.5 双缓冲（减少闪烁）
                PropertyInfo doubleBufferedProp = typeof(DataGridView).GetProperty("DoubleBuffered",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (doubleBufferedProp != null)
                {
                    doubleBufferedProp.SetValue(dgv, true, null);
                }

                // 显示窗体并处理结果
                DialogResult res = form.ShowDialog();
                if (res == DialogResult.Yes)
                {
                    reason = string.Empty;
                    return true;
                }
                if (res == DialogResult.No)
                {
                    reason = capturedReason.Trim();
                    return false;
                }
                reason = "用户取消操作";
                return false;
            }
        }

        // 辅助方法：判断是否为数字列（.NET 3.5 兼容）
        private static bool IsNumericColumn(List<JObject> data, string columnName)
        {
            //foreach (JObject item in data)
            //{
            //    if (item[columnName] != null)
            //    {
            //        JTokenType type = item[columnName].Type;
            //        if (type == JTokenType.Float || type == JTokenType.Integer)
            //        {
            //            return true;
            //        }
            //        else if (type == JTokenType.String)
            //        {
            //            decimal num;
            //            if (decimal.TryParse(item[columnName].ToString(), out num))
            //            {
            //                return true;
            //            }
            //        }
            //        break;
            //    }
            //}
            return false;
        }

        // 辅助方法：JObject转DataTable（.NET 3.5 兼容）
        private static DataTable ConvertJObjectListToDataTable(List<JObject> jObjects)
        {
            DataTable dt = new DataTable();
            if (jObjects == null || jObjects.Count == 0)
                return dt;

            // 创建列
            foreach (JProperty prop in jObjects.First().Properties())
            {
                Type colType = typeof(string);
                if (IsNumericColumn(jObjects, prop.Name))
                {
                    colType = typeof(decimal);
                }
                else if (prop.Value.Type == JTokenType.Boolean)
                {
                    colType = typeof(bool);
                }
                else if (prop.Value.Type == JTokenType.Date)
                {
                    colType = typeof(DateTime);
                }
                dt.Columns.Add(prop.Name, colType);
            }

            // 填充数据
            foreach (JObject jo in jObjects)
            {
                DataRow row = dt.NewRow();
                foreach (JProperty prop in jo.Properties())
                {
                    if (dt.Columns.Contains(prop.Name))
                    {
                        if (prop.Value.Type == JTokenType.Null)
                        {
                            row[prop.Name] = DBNull.Value;
                        }
                        else if (IsNumericColumn(jObjects, prop.Name))
                        {
                            decimal num;
                            if (decimal.TryParse(prop.Value.ToString(), out num))
                            {
                                row[prop.Name] = num;
                            }
                            else
                            {
                                row[prop.Name] = prop.Value.ToString();
                            }
                        }
                        else
                        {
                            row[prop.Name] = prop.Value.ToString();
                        }
                    }
                }
                dt.Rows.Add(row);
            }

            return dt;
        }

        // API响应模型（.NET 3.5 兼容）
        private class ApiResponse<T>
        {
            public bool success { get; set; }
            public string message { get; set; }
            public T data { get; set; }
            public DateTime timestamp { get; set; }
        }
    }
}