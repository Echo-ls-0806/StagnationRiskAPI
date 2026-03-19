using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Net;
using System.IO;
using Newtonsoft.Json;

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
        public StagnantTransferForm(ThisU8Login U8Login, List<StagnantDataModel> items, List<DetailItem> detailItems, out List<TransferRetrun> TransferRetrun)
        {
            InitializeComponent();
            _U8Login = U8Login;
            _mainItems = items ?? new List<StagnantDataModel>();
            _detailItems = detailItems ?? new List<DetailItem>();

            // provide an initially empty list back to the caller; we will populate it on Save
            _outTransferReturns = new List<TransferRetrun>();
            TransferRetrun = _outTransferReturns;

            if (!IsInDesignMode())
            {
                BindSources();
                AttachEvents();
            }
        }

        private bool IsInDesignMode()
        {
            return LicenseManager.UsageMode == LicenseUsageMode.Designtime || (this.Site != null && this.Site.DesignMode);
        }

        private void BindSources()
        {
            dgvMain.AutoGenerateColumns = true;
            dgvDetail.AutoGenerateColumns = true;

            dgvMain.DataSource = _mainItems;
            dgvDetail.DataSource = _detail_items_for_bind();

            // allow selecting multiple detail rows when highlighting
            dgvDetail.MultiSelect = true;

            if (_mainItems.Count > 0)
            {
                SelectMain(0);
            }
        }

        // Provide a binding list wrapper so that edits on dgvDetail update underlying list
        private BindingList<DetailItem> _detailBindingList = null;
        private BindingList<DetailItem> _detail_items_for_bind()
        {
            if (_detailBindingList == null)
                _detailBindingList = new BindingList<DetailItem>(_detail_items_clone());
            return _detailBindingList;
        }
        // Clone underlying list to binding list so that we can keep original list reference too
        private List<DetailItem> _detail_items_clone()
        {
            // shallow copy - DetailItem is a simple DTO
            return _detail_items_copy_list(_detail_items_source());
        }
        private List<DetailItem> _detail_items_source()
        {
            return _detail_items_field();
        }
        private List<DetailItem> _detail_items_field()
        {
            return _detail_items_internal();
        }
        // actual storage
        private List<DetailItem> _detail_items_internal()
        {
            return _detail_items_internal_ref();
        }
        private List<DetailItem> _detail_items_internal_ref()
        {
            return _detailItems;
        }
        private List<DetailItem> _detail_items_copy_list(List<DetailItem> src)
        {
            var list = new List<DetailItem>();
            foreach (var d in src)
            {
                // copy values
                list.Add(new DetailItem
                {
                    账套号 = d.账套号,
                    存货编码 = d.存货编码,
                    存货名称 = d.存货名称,
                    仓库编码 = d.仓库编码,
                    仓库名称 = d.仓库名称,
                    可用呆滞数量 = d.可用呆滞数量,
                    本次调拨数量 = d.本次调拨数量
                });
            }
            return list;
        }

        private void AttachEvents()
        {
            dgvMain.CellClick += dgvMain_CellClick;
            dgvMain.SelectionChanged += dgvMain_SelectionChanged;
            dgvDetail.CellEndEdit += dgvDetail_CellEndEdit;
            dgvDetail.CellBeginEdit += dgvDetail_CellBeginEdit;
            dgvDetail.DataBindingComplete += dgvDetail_DataBindingComplete;
        }

        private void dgvMain_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvMain.CurrentRow != null)
            {
                int idx = dgvMain.CurrentRow.Index;
                if (idx >= 0 && idx < _mainItems.Count)
                {
                    SelectMain(idx);
                }
            }
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            SelectMain(e.RowIndex);
        }

        private void SelectMain(int index)
        {
            if (index < 0 || index >= _mainItems.Count) return;
            _currentMain = _mainItems[index];
            // populate / ensure detail grid reflects current selection
            HighlightDetailsForMain(_currentMain);
            ConfigureDetailGridColumns();
            UpdateMainTransferSum();
        }

        private void HighlightDetailsForMain(StagnantDataModel main)
        {
            if (main == null) return;
            string key = (main.cInvCode ?? string.Empty).Trim();

            dgvDetail.ClearSelection();

            // iterate rows and highlight those with matching 存货编码
            foreach (DataGridViewRow row in dgvDetail.Rows)
            {
                var item = row.DataBoundItem as DetailItem;
                if (item == null)
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                    continue;
                }
                string detailCode = (item.存货编码 ?? string.Empty).Trim();
                if (string.Equals(detailCode, key, StringComparison.OrdinalIgnoreCase))
                {
                    row.Selected = true;
                    row.DefaultCellStyle.BackColor = Color.FromArgb(255, 250, 205); // light highlight
                }
                else
                {
                    row.Selected = false;
                    row.DefaultCellStyle.BackColor = Color.White;
                }
            }
        }



        private void ConfigureDetailGridColumns()
        {
            // Wait until columns are generated
            if (dgvDetail.Columns.Count == 0) return;

            // make all detail columns readonly except the column that represents '本次调拨数量'
            foreach (DataGridViewColumn col in dgvDetail.Columns)
            {
                col.ReadOnly = true;
                // align numeric-looking columns to right
                if (string.Equals(col.DataPropertyName, "可用呆滞数量", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(col.DataPropertyName, "本次调拨数量", StringComparison.OrdinalIgnoreCase))
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }

            var transferCol = dgvDetail.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => string.Equals(c.DataPropertyName, "本次调拨数量", StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, "本次调拨数量", StringComparison.OrdinalIgnoreCase));
            if (transferCol != null)
            {
                transferCol.ReadOnly = false;
            }
        }

        private void dgvDetail_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            ConfigureDetailGridColumns();
            // re-highlight based on current main selection
            if (_currentMain != null) HighlightDetailsForMain(_currentMain);
        }

        private void dgvDetail_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0) return;
                var col = dgvDetail.Columns[e.ColumnIndex];
                if (col == null) return;
                if (!string.Equals(col.DataPropertyName, "本次调拨数量", StringComparison.OrdinalIgnoreCase) && !string.Equals(col.Name, "本次调拨数量", StringComparison.OrdinalIgnoreCase))
                    return;

                _editingRowIndex = e.RowIndex;
                var item = _detailBindingList != null && e.RowIndex < _detailBindingList.Count ? _detailBindingList[e.RowIndex] : null;
                _editingOldValue = item != null ? item.本次调拨数量 : 0m;
            }
            catch { /* ignore */ }
        }

        private void dgvDetail_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = dgvDetail.Columns[e.ColumnIndex];
            if (col == null) return;

            // Only handle edits in 本次调拨数量 column
            if (!string.Equals(col.DataPropertyName, "本次调拨数量", StringComparison.OrdinalIgnoreCase) && !string.Equals(col.Name, "本次调拨数量", StringComparison.OrdinalIgnoreCase))
                return;

            var rowItem = _detailBindingList[e.RowIndex];
            object value = dgvDetail.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            decimal parsed = 0m;
            if (value != null && decimal.TryParse(value.ToString(), out parsed))
            {
                rowItem.本次调拨数量 = parsed;
            }
            else
            {
                // invalid input - reset to previous
                dgvDetail.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = rowItem.本次调拨数量;
            }

            // propagate change back to original _detail_items list: find matching item by identity (账套号, 存货编码, 仓库编码, 仓库名称)
            var orig = _detail_items_internal().FirstOrDefault(d => d.账套号 == rowItem.账套号 && string.Equals((d.存货编码 ?? string.Empty).Trim(), (rowItem.存货编码 ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase) && string.Equals((d.仓库编码 ?? string.Empty).Trim(), (rowItem.仓库编码 ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
            if (orig != null)
            {
                orig.本次调拨数量 = rowItem.本次调拨数量;
            }

            // After edit, update sum on main for matching 存货编码
            // validate against 请购数量 (qgQty) if available
            if (_currentMain != null)
            {
                decimal qgQty = 0m;
                if (!string.IsNullOrEmpty(_currentMain.qgQty))
                    decimal.TryParse(_currentMain.qgQty, out qgQty);

                // compute new sum
                string key = (_currentMain.cInvCode ?? string.Empty).Trim();
                decimal sum = _detail_items_internal().Where(d => string.Equals((d.存货编码 ?? string.Empty).Trim(), key, StringComparison.OrdinalIgnoreCase)).Sum(d => d.本次调拨数量);

                if (qgQty > 0 && sum > qgQty)
                {
                    MessageBox.Show("本次调拨总数不能大于请购数量。", "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    // revert this edit
                    if (orig != null)
                    {
                        orig.本次调拨数量 = _editingOldValue;
                    }
                    if (_detailBindingList != null && _editingRowIndex >= 0 && _editingRowIndex < _detailBindingList.Count)
                    {
                        _detailBindingList[_editingRowIndex].本次调拨数量 = _editingOldValue;
                        dgvDetail.Rows[_editingRowIndex].Cells[e.ColumnIndex].Value = _editingOldValue;
                    }
                    // recompute sum to previous value
                    UpdateMainTransferSum();
                    _editingRowIndex = -1;
                    return;
                }

                UpdateMainTransferSum();
            }
            else
            {
                UpdateMainTransferSum();
            }

            _editingRowIndex = -1;
        }

        private void UpdateMainTransferSum()
        {
            if (_currentMain == null) return;
            string key = (_currentMain.cInvCode ?? string.Empty).Trim();
            decimal sum = 0m;
            foreach (var d in _detail_items_internal())
            {
                if (string.Equals((d.存货编码 ?? string.Empty).Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    sum += d.本次调拨数量;
                }
            }
            _currentMain.ThisTransferQtySum = sum;

            // refresh main grid to show updated value
            dgvMain.Refresh();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // build payload grouped by (转出仓 -> 转入仓) where 转入仓 determined from main items matched by 存货编码
                var heads = new List<object>();

                // helper to get destination warehouse for a given inventory
                Func<string, string> getDestWh = invCode =>
                {
                    var m = _mainItems.FirstOrDefault(x => string.Equals((x.cInvCode ?? string.Empty).Trim(), (invCode ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
                    return m != null ? (m.cbdefine1 ?? string.Empty) : string.Empty;
                };

                var grouped = _detail_items_internal()
                    .GroupBy(d => new { OutWh = (d.仓库编码 ?? string.Empty).Trim(), InWh = getDestWh(d.存货编码) })
                    .ToList();

                int idx = 1;
                foreach (var g in grouped)
                {
                    var bodys = g
                        .GroupBy(x => (x.存货编码 ?? string.Empty).Trim())
                        .Select(gr => new {
                            cinvcode = gr.Key,
                            itvquantity = gr.Sum(x => x.本次调拨数量)
                        })
                        .Where(x => x.itvquantity != 0)
                        .ToList();

                    if (bodys.Count == 0) continue;

                    var head = new {
                        ctvcode = "1",
                        dtvdate = DateTime.Parse(_U8Login.sDate).ToString("yyyy-MM-dd"),
                        codepcode = txtOutDept.Text ?? string.Empty,
                        cidepcode = txtInDept.Text ?? string.Empty,
                        ciwhcode = g.Key.InWh,
                        cowhcode = g.Key.OutWh,
                        Bodys = bodys
                    };
                    heads.Add(head);
                    idx++;
                }

                var payload = new {
                    _U8Login.accId ,
                     _U8Login.user,
                     _U8Login.pwd ,
                    _U8Login.sDate,
                    Heads = heads
                };

                string apiUrl = "http://localhost:51882/api/TransVouch/AddNewN";
                //string apiUrl = "http://172.16.0.66:9055/api/TransVouch/AddNewN";
                string reqJson = JsonConvert.SerializeObject(payload);
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(apiUrl);
                request.Method = "POST";
                request.ContentType = "application/json";
                request.Timeout = 60000;
                using (Stream reqStream = request.GetRequestStream())
                using (StreamWriter sw = new StreamWriter(reqStream, System.Text.Encoding.UTF8))
                {
                    sw.Write(reqJson);
                }

                string respJson;
                using (HttpWebResponse resp = (HttpWebResponse)request.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), System.Text.Encoding.UTF8))
                {
                    respJson = sr.ReadToEnd();
                }

                // parse response
                var apiResp = JsonConvert.DeserializeObject<ApiResponse>(respJson ?? "{}");

                // prepare out transfer returns
                _outTransferReturns.Clear();
                foreach (var m in _mainItems)
                {
                    decimal sum = _detail_items_internal()
                        .Where(d => string.Equals((d.存货编码 ?? string.Empty).Trim(), (m.cInvCode ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                        .Sum(d => d.本次调拨数量);

                    _outTransferReturns.Add(new TransferRetrun { iRow = m.iRow, DbQty = sum,cInvCode= m.cInvCode });
                }

                MessageBox.Show(apiResp?.Message ?? "调用完成", apiResp != null && apiResp.Status ? "成功" : "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // close form
                this.DialogResult = apiResp != null && apiResp.Status ? DialogResult.OK : DialogResult.None;
                if (apiResp != null && apiResp.Status) this.Close();
            }
            catch (WebException wex)
            {
                string msg = wex.Message;
                try
                {
                    if (wex.Response != null)
                    using (var sr = new StreamReader(wex.Response.GetResponseStream()))
                    {
                        msg += "\r\n" + sr.ReadToEnd();
                    }
                }
                catch { }
                MessageBox.Show("调用接口失败: " + msg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("发生错误: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private class ApiResponse
        {
            public bool Status { get; set; }
            public string Message { get; set; }
            public object Data { get; set; }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
