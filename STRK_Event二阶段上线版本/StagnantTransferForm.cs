using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Net;
using System.IO;
using Newtonsoft.Json;
using System.Runtime.InteropServices;

namespace STRK_Event
{
    public partial class StagnantTransferForm : Form
    {
        private readonly List<StagnantDataModel> _mainItems;
        private readonly List<DetailItem> _detailItems;
        private StagnantDataModel _currentMain;
        private readonly List<TransferRetrun> _outTransferReturns; // reference provided to caller
        // track value being edited so we can revert on validation failure
        private decimal _editingOldValue = 0m;
        private int _editingRowIndex = -1;
        private ThisU8Login _U8Login;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        public StagnantTransferForm(ThisU8Login U8Login, List<StagnantDataModel> items, List<DetailItem> detailItems, out List<TransferRetrun> TransferRetrun)
        {
            InitializeComponent();
            _U8Login = U8Login;
            _mainItems = items ?? new List<StagnantDataModel>();
            _detailItems = detailItems ?? new List<DetailItem>();

            // provide an initially empty list back to the caller; we will populate it on Save
            _outTransferReturns = new List<TransferRetrun>();
            TransferRetrun = _outTransferReturns;
        }

        private void StagnantTransferForm_Load(object sender, EventArgs e)
        {
            // 1. 绑定主表和明细表
            dgvMain.DataSource = new BindingList<StagnantDataModel>(_mainItems);
            dgvDetail.DataSource = new BindingList<DetailItem>(_detailItems);
            dgvMain.ClearSelection();
            dgvDetail.ClearSelection();
        }

        private void dgvMain_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvMain.CurrentRow == null) return;
            var invCode = dgvMain.CurrentRow.Cells["cInvCode"].Value?.ToString();
            if (string.IsNullOrEmpty(invCode)) return;
            // 高亮明细表对应存货编码的行
            foreach (DataGridViewRow row in dgvDetail.Rows)
            {
                row.Selected = row.Cells["存货编码"].Value?.ToString() == invCode;
            }
        }

        private void dgvDetail_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            // 只允许“本次调拨数量”列可编辑
            var colName = dgvDetail.Columns[e.ColumnIndex].Name;
            if (colName != "本次调拨数量")
            {
                e.Cancel = true;
            }
        }

        private void dgvDetail_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // 合计本次调拨数量并同步到主表
            if (dgvDetail.Columns[e.ColumnIndex].Name == "本次调拨数量")
            {
                var dict = _detailItems.GroupBy(x => x.存货编码)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.本次调拨数量));
                foreach (var main in _mainItems)
                {
                    if (dict.TryGetValue(main.cInvCode, out var sum))
                        main.ThisTransferQtySum = sum;
                    else
                        main.ThisTransferQtySum = 0;
                }
                dgvMain.Refresh();
            }
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            // 组装接口数据
            var heads = _mainItems.Select(main => new Head
            {
                ctvcode = main.cInvCode, // 示例，实际应为单据号
                dtvdate = DateTime.Now.ToString("yyyy-MM-dd"),
                ciwhcode = main.cIWhCode,
                cowhcode = "", // 需补充
                Bodys = _detailItems.Where(d => d.存货编码 == main.cInvCode && d.本次调拨数量 > 0)
                    .Select(d => new Bodys { cinvcode = d.存货编码, itvquantity = d.本次调拨数量.ToString() }).ToList()
            }).ToList();
            var req = new
            {
                accId = _U8Login.accId,
                user = _U8Login.user,
                pwd = _U8Login.pwd,
                sDate = _U8Login.sDate,
                Heads = heads.FirstOrDefault() // 只传一个主表
            };
            var json = JsonConvert.SerializeObject(req);
            var http = (HttpWebRequest)WebRequest.Create("http://localhost:51882/api/TransVouch/AddNew");
            http.Method = "POST";
            http.ContentType = "application/json";
            using (var sw = new StreamWriter(http.GetRequestStream()))
                sw.Write(json);
            try
            {
                using (var resp = (HttpWebResponse)await http.GetResponseAsync())
                using (var sr = new StreamReader(resp.GetResponseStream()))
                {
                    var respStr = sr.ReadToEnd();
                    var result = JsonConvert.DeserializeObject<TransVouchResponse>(respStr);
                    if (result.Status == true)
                        MessageBox.Show($"生成成功，单号：{result.Message}");
                    else
                        MessageBox.Show($"生成失败：{result.Message}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"接口调用异常：{ex.Message}");
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.Load += StagnantTransferForm_Load;
            dgvMain.SelectionChanged += dgvMain_SelectionChanged;
            dgvDetail.CellBeginEdit += dgvDetail_CellBeginEdit;
            dgvDetail.CellValueChanged += dgvDetail_CellValueChanged;
            btnSave.Click += btnSave_Click;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void pnlTitle_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlBottom_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlTitle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }
    }

    public class TransVouchResponse
    {
        public bool Status { get; set; }
        public string Message { get; set; }
    }
}

