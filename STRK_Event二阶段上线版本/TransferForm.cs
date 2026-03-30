
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace STRK_Event
{
    public partial class TransferForm : Form
    {
        private readonly List<StagnantDataModel> _mainItems;
        private readonly List<DetailItem> _detailItems;
        private readonly List<TransferRetrun> _outTransferReturns;
        private ThisU8Login _U8Login;
        private bool _loaded;
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        public const int WM_SYSCOMMAND = 0x0112;
        public const int SC_MOVE = 0xF010;
        public const int HTCAPTION = 0x0002;
        // 【正确构造函数 - 外部调用】
        public TransferForm(ThisU8Login U8Login, List<StagnantDataModel> items, List<DetailItem> detailItems, out List<TransferRetrun> TransferRetrun)
        {
            InitializeComponent();
            SetTitleButtonsPosition();
            ApplyGridStyle(dgvMain);
            ApplyGridStyle(dgvDetail);
            pnlTitle.MouseDown += pnlTitle_MouseDown;

            _U8Login = U8Login;
            _mainItems = items ?? new List<StagnantDataModel>();
            _detailItems = detailItems ?? new List<DetailItem>();
            _outTransferReturns = new List<TransferRetrun>();
            TransferRetrun = _outTransferReturns;
            this.Shown += TransferForm_Shown;
            //this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
        }

        private void pnlTitle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_SYSCOMMAND, SC_MOVE + HTCAPTION, 0);
            }
        }

        private void TransferForm_Shown(object sender, EventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            dgvMain.DataSource = new BindingList<StagnantDataModel>(_mainItems);
            dgvDetail.DataSource = new BindingList<DetailItem>(_detailItems);
            dgvMain.ClearSelection();
            dgvDetail.ClearSelection();
        }
        // 设计器用
        public TransferForm()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
        }

        private void TransferForm_Load(object sender, EventArgs e)
        {
            try
            {
                dgvMain.DataSource = new BindingList<StagnantDataModel>(_mainItems);
                dgvDetail.DataSource = new BindingList<DetailItem>(_detailItems);
                dgvMain.ClearSelection();
                dgvDetail.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载数据失败：" + ex.Message);
            }
        }

        private void dgvMain_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvMain.CurrentRow == null || dgvMain.CurrentRow.Index < 0) return;

            var invCode = dgvMain.CurrentRow.Cells["cInvCode"].Value?.ToString();
            if (string.IsNullOrEmpty(invCode)) return;

            foreach (DataGridViewRow row in dgvDetail.Rows)
            {
                if (row.IsNewRow) continue;
                row.Selected = row.Cells["存货编码"].Value?.ToString() == invCode;
            }
        }

        private void dgvDetail_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            var col = dgvDetail.Columns[e.ColumnIndex].Name;
            if (col != "本次调拨数量") e.Cancel = true;
        }

        private void dgvDetail_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dgvDetail.Columns[e.ColumnIndex].Name == "本次调拨数量")
            {
                var sumDict = _detailItems
                    .GroupBy(x => x.存货编码)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.本次调拨数量));

                foreach (var m in _mainItems)
                {
                    m.ThisTransferQtySum = sumDict.TryGetValue(m.cInvCode, out var qty) ? qty : 0;
                }
                dgvMain.Refresh();
            }
        }


        // 用来存储 数量+调拨单号 的辅助类（替代ValueTuple）
        public class RowTransferData
        {
            public decimal TotalQty { get; set; }
            public string DbCodes { get; set; }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            btnTransfer.Enabled = false;
            btnTransfer.Text = "提交中...";

            try
            {
                var submitDetails = _detailItems.Where(x => x.本次调拨数量 > 0).ToList();
                if (submitDetails == null || submitDetails.Count == 0)
                {
                    MessageBox.Show("请输入调拨数量！");
                    btnTransfer.Enabled = true;
                    btnTransfer.Text = "调拨";
                    return;
                }

                // 关联主表（这里已经带出 iRow 了）
                var query =
                    from d in submitDetails
                    join m in _mainItems on d.存货编码 equals m.cInvCode
                    select new
                    {
                        请购单行号 = m.iRow,   // ✅ 行号在这里
                        转出仓库 = d.仓库编码,
                        转出仓库名称 = d.仓库名称,
                        转入仓库 = m.cIWhCode,
                        转入仓库名称 = m.cIWhName,
                        存货编码 = d.存货编码,
                        本次调拨数量 = d.本次调拨数量
                    };

                // ✅ 按仓库合并（正确分组）
                var groups = query.GroupBy(x => new
                {
                    x.转出仓库,
                    x.转出仓库名称,
                    x.转入仓库,
                    x.转入仓库名称
                }).ToList();

                int success = 0;
                string msg = "";

                foreach (var g in groups)
                {
                    string outWh = g.Key.转出仓库;
                    string outWhName = g.Key.转出仓库名称;
                    string inWh = g.Key.转入仓库;
                    string inWhName = g.Key.转入仓库名称;

                    var head = new Head
                    {
                        ctvcode = $"DB{DateTime.Now:yyyyMMddHHmmss}",
                        dtvdate = DateTime.Parse(_U8Login.sDate).ToString("yyyy-MM-dd"),
                        ciwhcode = inWh ,
                        cowhcode = outWh,
                        Bodys = g.Select(x => new Bodys
                        {
                            cinvcode = x.存货编码,
                            itvquantity = x.本次调拨数量.ToString()
                        }).ToList()
                    };

                    var req = new
                    {
                        accId = _U8Login?.accId,
                        user = _U8Login?.user,
                        pwd = _U8Login?.pwd,
                        sDate = _U8Login?.sDate,
                        Heads = head
                    };
                    string json = JsonConvert.SerializeObject(req);
                    string serverUrl = System.Configuration.ConfigurationSettings.AppSettings["ServerUrl"];

                    HttpWebRequest http = (HttpWebRequest)WebRequest.Create("/api/TransVouch/AddNew");
                    http.Method = "POST";
                    http.ContentType = "application/json; charset=utf-8";

                    using (StreamWriter sw = new StreamWriter(http.GetRequestStream()))
                        sw.Write(json);

                    using (HttpWebResponse resp = (HttpWebResponse)http.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                    {
                        string result = sr.ReadToEnd();
                        TransVouchResponse res = JsonConvert.DeserializeObject<TransVouchResponse>(result);

                        if (res.Status)
                        {
                            success++;
                            string dbCode = res.Data.ToString();
                            msg += "✅ 转出：" + outWhName + " → 转入：" + inWhName + " → 单号：" + dbCode + "\r\n";

                            // ==============================================
                            // ✅ 核心：循环每一行，把 iRow + 存货编码 + 数量 全部带回
                            // ==============================================
                            foreach (var item in g)
                            {
                                _outTransferReturns.Add(new TransferRetrun
                                {
                                    cInvCode = item.存货编码,    // 存货编码
                                    iRow = item.请购单行号,      // ✅ 请购单行号（你要的）
                                    DbQty = item.本次调拨数量,   // 数量
                                    DBcode = dbCode              // 调拨单号
                                });
                            }
                        }
                        else
                        {
                            msg += "❌ 转出：" + outWhName + " → 转入：" + inWhName + " → 失败：" + res.Message + "\r\n";
                        }
                    }
                }

                MessageBox.Show(msg + "\r\n共成功生成 " + success + " 张调拨单");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("提交异常：" + ex.Message);
            }
            finally
            {
                btnTransfer.Enabled = true;
                btnTransfer.Text = "调拨";
            }
        }
        private void BtnClose_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.Load += new System.EventHandler(this.TransferForm_Load);
            dgvMain.SelectionChanged += dgvMain_SelectionChanged;
            dgvDetail.CellBeginEdit += dgvDetail_CellBeginEdit;
            dgvDetail.CellValueChanged += dgvDetail_CellValueChanged;
            //btnTransfer.Click += btnSave_Click;
        }
        private void dgvMain_CellContentClick(object sender, DataGridViewCellEventArgs e) { }



        private void BindGrid(List<JObject> data, DataGridView dgvData)
        {
            dgvData.Columns.Clear();
            List<string> columnNames = data[0].Properties().Select(p => p.Name).ToList();
            foreach (string colName in columnNames)
            {
                DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
                column.Name = colName;
                column.HeaderText = colName;
                column.DataPropertyName = colName;
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.MinimumWidth = 100;
                column.FillWeight = 1;
                dgvData.Columns.Add(column);
            }

            dgvData.DataSource = ConvertJObjectListToDataTable(data);
        }

        private void ApplyGridStyle(DataGridView dgvData)
        {
            dgvData.EnableHeadersVisualStyles = false;
            dgvData.GridColor = Color.FromArgb(214, 224, 236);
            dgvData.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(220, 236, 252);
            dgvData.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 30, 30);
            dgvData.ColumnHeadersDefaultCellStyle.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            dgvData.DefaultCellStyle.BackColor = Color.White;
            dgvData.DefaultCellStyle.ForeColor = Color.FromArgb(45, 45, 45);
            dgvData.DefaultCellStyle.SelectionBackColor = Color.FromArgb(203, 224, 245);
            dgvData.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 20, 20);
            dgvData.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 250, 255);
            dgvData.DefaultCellStyle.Font = new Font("微软雅黑", 9F, FontStyle.Regular);
            dgvData.RowTemplate.Height = 23;
        }
        private static DataTable ConvertJObjectListToDataTable(List<JObject> jObjects)
        {
            DataTable dt = new DataTable();
            if (jObjects == null || jObjects.Count == 0)
            {
                return dt;
            }

            foreach (JProperty prop in jObjects[0].Properties())
            {
                dt.Columns.Add(prop.Name, typeof(string));
            }

            foreach (JObject jo in jObjects)
            {
                DataRow row = dt.NewRow();
                foreach (JProperty prop in jo.Properties())
                {
                    if (dt.Columns.Contains(prop.Name))
                    {
                        row[prop.Name] = prop.Value.Type == JTokenType.Null ? (object)DBNull.Value : prop.Value.ToString();
                    }
                }
                dt.Rows.Add(row);
            }

            return dt;
        }
        // 最小化
        private void btnMinimize_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        // 全屏 / 还原
        private void btnMaximize_Click(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Maximized)
            {
                this.WindowState = FormWindowState.Normal;
                btnMaximize.Text = "☐"; // 正常：方框
            }
            else
            {
                this.WindowState = FormWindowState.Maximized;
                btnMaximize.Text = "■"; // 最大化：黑方块（绝不会变？）
            }
        }
        private void dgvDetail_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
        // 新加方法
        private void SetTitleButtonsPosition()
        {
            int btnWidth = 55;
            int titleHeight = 63;

            // 从右到左：关闭 → 最大化 → 最小化
            btnClose.Location = new Point(pnlTitle.Width - btnWidth, 0);
            btnMaximize.Location = new Point(pnlTitle.Width - btnWidth * 2, 0);
            btnMinimize.Location = new Point(pnlTitle.Width - btnWidth * 3, 0);
        }

        // 再绑定 Resize 事件：最大化/还原时重新定位
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            SetTitleButtonsPosition();
        }
    }
}