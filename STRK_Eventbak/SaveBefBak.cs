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

namespace STRK_Event
{
    public class SaveBefBak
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
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    bool IsBlank(string value)
                    {
                        return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
                    }
                    var headitem = head.selectSingleNode("//z:row").attributes;


                    var filters = new List<FilterItem>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        var item = xn_body.ChildNodes[i].Attributes;
                        var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;

                        if (!IsBlank(cinvcode))
                        {
                            filters.Add(new FilterItem { MaterialCode = cinvcode.Trim() });
                        }
                    }

                    if (filters.Count == 0)
                        return true;

                    // call remote API to get report data
                    try
                    {
                        var apiUrl = "http://172.16.0.66:9055/api/DzReport/DzData";
                        // build payload as List<string>[] where each inner list contains one material code
                        var payload = filters.Select(f => new List<string> { f.MaterialCode }).ToArray();
                        var reqJson = JsonConvert.SerializeObject(payload);

                        var request = (HttpWebRequest)WebRequest.Create(apiUrl);
                        request.Method = "POST";
                        request.ContentType = "application/json";
                        request.Timeout = 60000; // 60s timeout

                        using (var reqStream = request.GetRequestStream())
                        using (var sw = new StreamWriter(reqStream, Encoding.UTF8))
                        {
                            sw.Write(reqJson);
                        }

                        List<InventoryStagnantReportItem> reportData = new List<InventoryStagnantReportItem>();

                        using (var resp = (HttpWebResponse)request.GetResponse())
                        using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        {
                            var respJson = sr.ReadToEnd();
                            var apiResp = JsonConvert.DeserializeObject<ApiResponse<List<InventoryStagnantReportItem>>>(respJson);
                            if (apiResp != null && apiResp.success && apiResp.data != null)
                            {
                                reportData = apiResp.data;
                            }
                        }

                        if (reportData == null) reportData = new List<InventoryStagnantReportItem>();

                        if (reportData.Count > 0)
                        {
                            var header = string.Format("{0,-8}{1,-12}{2,-18}{3,-18}{4,12}", "账套", "仓库", "存货编码", "存货名称", "呆滞数量");
                            var separator = new string('-', 70);
                            var rows = reportData.Select(r =>
                                string.Format("{0,-8}{1,-12}{2,-18}{3,-18}{4,12}", r.AccCode, r.WarehouseName, r.MaterialCode, r.MaterialName, r.StagnantQty)).ToArray();
                            var detailMsg = header + "\r\n" + separator + "\r\n" + string.Join("\r\n", rows);

                            string refuseReason;
                            var allow = ShowStagnantDialog(reportData, out refuseReason);
                            if (allow)
                            {
                                return true;
                            }
                            if (refuseReason.ToString() == "用户取消操作")
                            {
                                errmsg = "取消保存";
                                return false;
                            }

                            string DefReason= conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='请购理由'", "").FirstOrDefault().ToLower();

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
                        MessageBox.Show("获取远程呆滞数据失败: " + exApi.Message);
                        return true; // do not block save on API failure
                    }

                    return true;
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }

        }
        public bool QGDSaveBeforeBak(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    bool IsBlank(string value)
                    {
                        return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
                    }
                    var headitem = head.selectSingleNode("//z:row").attributes;

                    var kfFiedName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='库房'", "").FirstOrDefault().ToLower();

                    var cwhname = headitem.getNamedItem(kfFiedName) is null ? string.Empty : headitem.getNamedItem(kfFiedName).text;

                    var filters = new List<FilterItem>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        var item = xn_body.ChildNodes[i].Attributes;
                        var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;

                        if (!IsBlank(cinvcode))
                        {
                            filters.Add(new FilterItem { cwhname = cwhname.Trim(), MaterialCode = cinvcode.Trim() });
                        }
                    }

                    if (filters.Count == 0)
                        return true;

                    string Quote(string value)
                    {
                        return "N''''" + value.Replace("'", "''''") + "''''";
                    }

                    var pairFilter = string.Empty;
                    var invListSingleWh = string.Join(",", filters.Select(x => Quote(x.MaterialCode)).Distinct().ToArray());
                    if (!IsBlank(invListSingleWh))
                    {
                        pairFilter = " (i.cInvCode IN (" + invListSingleWh + "))";
                    }
                    var sqlTemplate = @"SET NOCOUNT ON;
DECLARE @AccCode nvarchar(10),
        @datenow nvarchar(20),
        @cDatabase nvarchar(50),
        @table nvarchar(120),
        @sql nvarchar(max);

SET @datenow = CONVERT(nvarchar(20), GETDATE(), 120);

CREATE TABLE #AllAccData (
    账套号 nvarchar(10),
    仓库编码 nvarchar(30),
    仓库名称 nvarchar(100),
    存货编码 nvarchar(30),
    存货名称 nvarchar(100),
    呆滞数量 decimal(18,4),
    冻结数量 decimal(18,4),
    释放数量 decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet;

WHILE @AccCode IS NOT NULL
BEGIN
    SELECT @cDatabase = cDatabase 
    FROM UFSystem..UA_AccountDatabase 
    WHERE cAcc_Id = @AccCode;

    IF @cDatabase IS NOT NULL
    BEGIN
        SET @table = N'InvAge_' + @AccCode + REPLACE(CONVERT(nvarchar(36), newid()), '-', '');

        SET @sql = N'
            DECLARE @p8 nvarchar(120) = N'''+ @table + N''';
            EXEC ' + QUOTENAME(@cDatabase) + N'..ST_InventoryAge_u2 
                ''' + @datenow + N''',
                ''2014-01-01 00:00:00'',
                ''__PAIRFILTER__'',null, 1, 1, 1, 
                @p8 OUTPUT, 0, 0, 0;

            INSERT INTO #AllAccData (
                账套号, 仓库编码, 仓库名称, 存货编码, 存货名称, 呆滞数量, 冻结数量, 释放数量
            )
            SELECT 
                ''' + @AccCode + N''' AS 账套号,
                a.cWhCode AS 仓库编码,
                a.cWhName AS 仓库名称,
                a.cInvCode AS 存货编码,
                a.cInvName AS 存货名称,
                SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END)-isnull(需求量,0) AS 呆滞数量,
                dzch.FrozenQty AS 冻结数量,
                dzch.ReleaseQty AS 释放数量
            FROM tempdb..' + QUOTENAME(@table) + N' a
            left JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode = ''' + @AccCode + N'''
            left JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
            left JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
            left join ' + QUOTENAME(@cDatabase) + N'..[_lrpreport] lrp on a.cWhName=lrp.仓库名称 
			and a.cInvCode=lrp.存货编码
            WHERE b.AccCode = ''' + @AccCode + N'''
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量;
        ';

        EXEC sp_executesql @sql;
    END

    SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet WHERE AccCode > @AccCode;
END

SELECT 账套号 AS AccCode,
       仓库编码 AS WarehouseCode,
       仓库名称 AS WarehouseName,
       存货编码 AS MaterialCode,
       存货名称 AS MaterialName,
       isnull(呆滞数量,0)-isnull(冻结数量,0)+isnull(释放数量,0) AS StagnantQty,
       冻结数量 AS FrozenQty,
       释放数量 AS ReleaseQty
FROM #AllAccData
where isnull(呆滞数量,0)-isnull(冻结数量,0)+isnull(释放数量,0)>0

DROP TABLE #AllAccData;";

                    var sql = sqlTemplate.Replace("__PAIRFILTER__", pairFilter);

                    var reportData = conn.Query<InventoryStagnantReportItem>(new CommandDefinition(sql, null, null, null, CommandType.Text, CommandFlags.Buffered)).ToList();

                    if (reportData.Count > 0)
                    {
                        var header = string.Format("{0,-8}{1,-12}{2,-18}{3,-18}{4,12}", "账套", "仓库", "存货编码", "存货名称", "呆滞数量");
                        var separator = new string('-', 70);
                        var rows = reportData.Select(r =>
                            string.Format("{0,-8}{1,-12}{2,-18}{3,-18}{4,12}", r.AccCode, r.WarehouseName, r.MaterialCode, r.MaterialName, r.StagnantQty)).ToArray();
                        var detailMsg = header + "\r\n" + separator + "\r\n" + string.Join("\r\n", rows);

                        string refuseReason;
                        var allow = ShowStagnantDialog(reportData, out refuseReason);
                        if (allow)
                        {
                            return true;
                        }
                        if (refuseReason.ToString() == "用户取消操作")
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

                    return true;
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }

        }

        private class InventoryStagnantReportItem
        {
            public string MaterialName { get; set; } = string.Empty;           
            public string AccCode { get; set; } = string.Empty;
            public string WarehouseName { get; set; } = string.Empty;
            public string MaterialCode { get; set; } = string.Empty;
            public decimal StagnantQty { get; set; }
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
                btnOk.Click += (s, e) =>
                {
                    if (string.IsNullOrEmpty(txt.Text.Trim()))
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
                btnCancel.Click += (s, e) =>
                {
                    form.DialogResult = DialogResult.Cancel;
                    form.Close();
                };

                form.Controls.Add(lbl);
                form.Controls.Add(txt);
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);

                var dialogResult = form.ShowDialog();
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
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            var rect = new Rectangle(0, 0, btn.Width, btn.Height);
            path.AddArc(new Rectangle(rect.X, rect.Y, diameter, diameter), 180, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Y, diameter, diameter), 270, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter), 0, 90);
            path.AddArc(new Rectangle(rect.X, rect.Bottom - diameter, diameter, diameter), 90, 90);
            path.CloseAllFigures();
            btn.Region = new Region(path);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
        }

        private static bool ShowStagnantDialog(List<InventoryStagnantReportItem> data, out string reason)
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
                form.ClientSize = new Size(780, 460);
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = Color.White;

                int margin = 12;

                // Prompt label
                lblPrompt.AutoSize = false;
                lblPrompt.Text = "以上存货涉及呆滞，是否进行调拨处理？";
                lblPrompt.Font = new Font("Microsoft YaHei", 10F, FontStyle.Bold);
                lblPrompt.TextAlign = ContentAlignment.MiddleLeft;
                lblPrompt.BackColor = Color.Transparent;
                lblPrompt.Height = 36;
                lblPrompt.Dock = DockStyle.Top;
                lblPrompt.Padding = new Padding(margin, 6, margin, 6);

                // DataGridView setup
                dgv.ReadOnly = true;
                dgv.AllowUserToAddRows = false;
                dgv.AllowUserToDeleteRows = false;
                dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgv.MultiSelect = false;
                dgv.AutoGenerateColumns = true;
                dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgv.EnableHeadersVisualStyles = false;
                dgv.GridColor = Color.FromArgb(220, 220, 220);
                dgv.BorderStyle = BorderStyle.FixedSingle;
                dgv.RowHeadersVisible = false;
                dgv.AllowUserToResizeRows = false;
                dgv.RowTemplate.Height = 26;
                dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);
                dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 152, 219);
                dgv.DefaultCellStyle.SelectionForeColor = Color.White;
                dgv.DefaultCellStyle.Font = new Font("Microsoft YaHei", 9F, FontStyle.Regular);
                dgv.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

                // place dgv below the label
                dgv.Dock = DockStyle.Top;
                dgv.Height = form.ClientSize.Height - lblPrompt.Height - 80;
                dgv.DataSource = new System.ComponentModel.BindingList<InventoryStagnantReportItem>(data);

                // Header style
                dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
                dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
                dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgv.ColumnHeadersHeight = 28;

                // column formatting and Chinese headers
                // columns will be available after DataSource set
                // add controls in order: label then dgv so label stays on top
                form.Controls.Add(lblPrompt);
                form.Controls.Add(dgv);

                if (dgv.Columns["AccCode"] != null)
                {
                    dgv.Columns["AccCode"].HeaderText = "账套";
                    dgv.Columns["AccCode"].FillWeight = 10;
                    dgv.Columns["AccCode"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                if (dgv.Columns["WarehouseName"] != null)
                {
                    dgv.Columns["WarehouseName"].HeaderText = "仓库";
                    dgv.Columns["WarehouseName"].FillWeight = 18;
                }
                if (dgv.Columns["MaterialCode"] != null)
                {
                    dgv.Columns["MaterialCode"].HeaderText = "存货编码";
                    dgv.Columns["MaterialCode"].FillWeight = 20;
                }
                if (dgv.Columns["MaterialName"] != null)
                {
                    dgv.Columns["MaterialName"].HeaderText = "存货名称";
                    dgv.Columns["MaterialName"].FillWeight = 30;
                }
                if (dgv.Columns["StagnantQty"] != null)
                {
                    dgv.Columns["StagnantQty"].HeaderText = "呆滞数量";
                    dgv.Columns["StagnantQty"].FillWeight = 12;
                    dgv.Columns["StagnantQty"].DefaultCellStyle.Format = "F4";
                    dgv.Columns["StagnantQty"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                // Buttons unified style
                btnYes.Text = "调拨";
                btnYes.Size = new Size(110, 36);
                btnYes.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);
                btnYes.BackColor = Color.FromArgb(52, 152, 219);
                btnYes.ForeColor = Color.White;
                btnYes.FlatStyle = FlatStyle.Flat;
                btnYes.FlatAppearance.BorderSize = 0;
                btnYes.Anchor = AnchorStyles.Bottom;
                SetButtonRound(btnYes, 6);
                btnYes.Click += (s, e) =>
                {
                    form.DialogResult = DialogResult.Yes;
                    form.Close();
                    //    // 打开调拨维护窗体，传入当前报表数据
                    //    var items = data.Select(r => new StagnantItem
                    //    {
                    //        AccCode = r.AccCode,
                    //        WarehouseName = r.WarehouseName,
                    //        MaterialCode = r.MaterialCode,
                    //        MaterialName = r.MaterialName,
                    //        StagnantQty = r.StagnantQty,
                    //        ThisTransfer = 0m
                    //    }).ToList();

                    //    using (var tf = new StagnantTransferForm(items))
                    //    {
                    //        var dr = tf.ShowDialog(form);
                    //        if (dr == DialogResult.OK)
                    //        {
                    //            // 如果用户在调拨窗体保存，获取结果（如需后续处理可在此使用）
                    //            var resultMain = tf.ResultMainItems;
                    //            var resultDetail = tf.ResultDetailItems;

                    //            form.DialogResult = DialogResult.Yes;
                    //            form.Close();
                    //        }
                    //        else
                    //        {
                    //            // 用户取消或关闭调拨窗体，保持警告窗打开
                    //        }
                    //    }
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
                btnNo.Click += (s, e) =>
                {
                    string input;
                    if (!ShowReasonDialog(out input)) return; // stay if user cancels
                    capturedReason = input;
                    form.DialogResult = DialogResult.No;
                    form.Close();
                };

                // position buttons centered
                int btnSpacing = 16;
                int buttonsTotal = btnYes.Width + btnNo.Width + btnSpacing;
                int startX = (form.ClientSize.Width - buttonsTotal) / 2;
                int btnY = form.ClientSize.Height - margin - btnYes.Height;
                btnYes.Location = new Point(startX, btnY);
                btnNo.Location = new Point(startX + btnYes.Width + btnSpacing, btnY);

                form.Controls.Add(btnYes);
                form.Controls.Add(btnNo);

                // enable double buffering to reduce flicker
                typeof(DataGridView).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(dgv, true, null);

                var res = form.ShowDialog();
                if (res == DialogResult.Yes) { reason = string.Empty; return true; }
                if (res == DialogResult.No) { reason = capturedReason.Trim(); return false; }
                reason = "用户取消操作";
                return false;
            }
        }

        private class ApiResponse<T>
        {
            public bool success { get; set; }
            public string message { get; set; }
            public T data { get; set; }
            public DateTime timestamp { get; set; }
        }
    }
}
