using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace STRK_Event
{
    public partial class StagnantWarningForm : Form
    {
        private System.ComponentModel.IContainer components = null;
        private Panel pnlTitle;
        private Label lblTitle;
        private Button btnClose;
        private Label lblPrompt;
        private DataGridView dgvData;
        private Panel pnlBottom;
        private Button btnTransfer;
        private Button btnNoTransfer;
        private  List<StagnantDataModel> _materialItems;
        private bool _loaded;
        List<DetailItem> _DetailItems;
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;
        private ThisU8Login _ThisU8Login;
        private  List<TransferRetrun> _outTransferReturns; // reference provided to caller

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public bool ApiCallFailed { get; private set; }
        public bool HasData { get; private set; }
        public string RefuseReason { get; private set; }

        public StagnantWarningForm(List<StagnantDataModel> materialItems, ThisU8Login u8Login, out List<TransferRetrun> outRetrun)
        {
            InitializeComponent();
            _ThisU8Login = u8Login;
            _materialItems = materialItems ;
            RefuseReason = string.Empty;
            _outTransferReturns = new List<TransferRetrun>();
            outRetrun = _outTransferReturns;
            this.Shown += StagnantWarningForm_Shown;
            this.pnlBottom.Resize += (s, e) => CenterBottomButtons();
            this.SizeChanged += (s, e) => SetFormRound(this, 3);
            // 确保 SetButtonRound 调用在控件初始化之后
            this.Load += (s, e) =>
            {
                SetButtonRound(this.btnTransfer, 5);
                SetButtonRound(this.btnNoTransfer, 5);
                ApplyGridStyle();
                CenterBottomButtons();
                SetFormRound(this, 3);
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            this.pnlTitle = new System.Windows.Forms.Panel();
            this.btnClose = new System.Windows.Forms.Button();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblPrompt = new System.Windows.Forms.Label();
            this.dgvData = new System.Windows.Forms.DataGridView();
            this.pnlBottom = new System.Windows.Forms.Panel();
            this.btnNoTransfer = new System.Windows.Forms.Button();
            this.btnTransfer = new System.Windows.Forms.Button();
            this.pnlTitle.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).BeginInit();
            this.pnlBottom.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlTitle
            // 
            this.pnlTitle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))), ((int)(((byte)(91)))), ((int)(((byte)(122)))));
            this.pnlTitle.Controls.Add(this.btnClose);
            this.pnlTitle.Controls.Add(this.lblTitle);
            this.pnlTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTitle.Location = new System.Drawing.Point(0, 0);
            this.pnlTitle.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.pnlTitle.Name = "pnlTitle";
            this.pnlTitle.Size = new System.Drawing.Size(1797, 63);
            this.pnlTitle.TabIndex = 0;
            this.pnlTitle.MouseDown += new System.Windows.Forms.MouseEventHandler(this.TitleArea_MouseDown);
            // 
            // btnClose
            // 
            this.btnClose.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))), ((int)(((byte)(91)))), ((int)(((byte)(122)))));
            this.btnClose.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnClose.FlatAppearance.BorderSize = 0;
            this.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClose.ForeColor = System.Drawing.Color.White;
            this.btnClose.Location = new System.Drawing.Point(1720, 0);
            this.btnClose.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(77, 63);
            this.btnClose.TabIndex = 1;
            this.btnClose.Text = "×";
            this.btnClose.UseVisualStyleBackColor = false;
            this.btnClose.Click += new System.EventHandler(this.BtnClose_Click);
            // 
            // lblTitle
            // 
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Left;
            this.lblTitle.Font = new System.Drawing.Font("微软雅黑", 9F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Padding = new System.Windows.Forms.Padding(18, 0, 0, 0);
            this.lblTitle.Size = new System.Drawing.Size(513, 63);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "呆滞物料警告";
            this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblTitle.MouseDown += new System.Windows.Forms.MouseEventHandler(this.TitleArea_MouseDown);
            // 
            // lblPrompt
            // 
            this.lblPrompt.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPrompt.Font = new System.Drawing.Font("微软雅黑", 10F, System.Drawing.FontStyle.Bold);
            this.lblPrompt.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(52)))), ((int)(((byte)(69)))));
            this.lblPrompt.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(248)))), ((int)(((byte)(252)))));
            this.lblPrompt.Location = new System.Drawing.Point(0, 63);
            this.lblPrompt.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblPrompt.Name = "lblPrompt";
            this.lblPrompt.Padding = new System.Windows.Forms.Padding(22, 0, 0, 0);
            this.lblPrompt.Size = new System.Drawing.Size(1797, 66);
            this.lblPrompt.TabIndex = 1;
            this.lblPrompt.Text = "正在加载呆滞数据...";
            this.lblPrompt.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // dgvData
            // 
            this.dgvData.AllowUserToAddRows = false;
            this.dgvData.AllowUserToDeleteRows = false;
            this.dgvData.AllowUserToResizeColumns = false;
            this.dgvData.AllowUserToResizeRows = false;
            this.dgvData.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvData.BackgroundColor = System.Drawing.Color.FromArgb(((int)(((byte)(250)))), ((int)(((byte)(252)))), ((int)(((byte)(255)))));
            this.dgvData.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvData.ClipboardCopyMode = System.Windows.Forms.DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText;
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle1.Font = new System.Drawing.Font("宋体", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            dataGridViewCellStyle1.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvData.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dgvData.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvData.ColumnHeadersHeight = 36;
            this.dgvData.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvData.Location = new System.Drawing.Point(0, 129);
            this.dgvData.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.dgvData.Name = "dgvData";
            this.dgvData.ReadOnly = true;
            this.dgvData.RowHeadersVisible = false;
            this.dgvData.RowHeadersWidth = 72;
            this.dgvData.RowTemplate.Height = 23;
            this.dgvData.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvData.Size = new System.Drawing.Size(1797, 753);
            this.dgvData.TabIndex = 2;
            this.dgvData.KeyDown += new System.Windows.Forms.KeyEventHandler(this.DgvData_KeyDown);
            // 
            // pnlBottom
            // 
            this.pnlBottom.Controls.Add(this.btnNoTransfer);
            this.pnlBottom.Controls.Add(this.btnTransfer);
            this.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlBottom.Location = new System.Drawing.Point(0, 882);
            this.pnlBottom.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.pnlBottom.Name = "pnlBottom";
            this.pnlBottom.Size = new System.Drawing.Size(1797, 98);
            this.pnlBottom.TabIndex = 3;
            // 
            // btnNoTransfer
            // 
            this.btnNoTransfer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(84)))), ((int)(((byte)(76)))));
            this.btnNoTransfer.FlatAppearance.BorderSize = 0;
            this.btnNoTransfer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNoTransfer.ForeColor = System.Drawing.Color.White;
            this.btnNoTransfer.Location = new System.Drawing.Point(903, 8);
            this.btnNoTransfer.Name = "btnNoTransfer";
            this.btnNoTransfer.Size = new System.Drawing.Size(132, 54);
            this.btnNoTransfer.Anchor = AnchorStyles.None;
            this.btnNoTransfer.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            this.btnNoTransfer.TabIndex = 1;
            this.btnNoTransfer.Text = "不调拨";
            this.btnNoTransfer.UseVisualStyleBackColor = false;
            this.btnNoTransfer.Click += new System.EventHandler(this.BtnNoTransfer_Click);
            // 
            // btnTransfer
            // 
            this.btnTransfer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(69)))), ((int)(((byte)(110)))), ((int)(((byte)(145)))));
            this.btnTransfer.FlatAppearance.BorderSize = 0;
            this.btnTransfer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTransfer.ForeColor = System.Drawing.Color.White;
            this.btnTransfer.Location = new System.Drawing.Point(662, 8);
            this.btnTransfer.Name = "btnTransfer";
            this.btnTransfer.Size = new System.Drawing.Size(138, 54);
            this.btnTransfer.Anchor = AnchorStyles.None;
            this.btnTransfer.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            this.btnTransfer.TabIndex = 0;
            this.btnTransfer.Text = "调拨";
            this.btnTransfer.UseVisualStyleBackColor = false;
            this.btnTransfer.Click += new System.EventHandler(this.BtnTransfer_Click);
            // 
            // StagnantWarningForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 21F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(248)))), ((int)(((byte)(252)))));
            this.ClientSize = new System.Drawing.Size(1797, 980);
            this.Controls.Add(this.dgvData);
            this.Controls.Add(this.pnlBottom);
            this.Controls.Add(this.lblPrompt);
            this.Controls.Add(this.pnlTitle);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "StagnantWarningForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.pnlTitle.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).EndInit();
            this.pnlBottom.ResumeLayout(false);
            this.ResumeLayout(false);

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
        }

        private static void SetFormRound(Form form, int radius)
        {
            int width = form.Width;
            int height = form.Height;
            if (width <= 0 || height <= 0) return;

            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            Rectangle rect = new Rectangle(0, 0, width, height);
            path.AddArc(new Rectangle(rect.X, rect.Y, diameter, diameter), 180, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Y, diameter, diameter), 270, 90);
            path.AddArc(new Rectangle(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter), 0, 90);
            path.AddArc(new Rectangle(rect.X, rect.Bottom - diameter, diameter, diameter), 90, 90);
            path.CloseAllFigures();
            form.Region = new Region(path);
        }

        private void TitleArea_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        private void StagnantWarningForm_Shown(object sender, EventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            LoadRemoteData();
        }

        private void LoadRemoteData()
        {
            try
            {
                string apiUrl = "http://172.16.0.66:9055/api/DzReport/DzDataNew";
                //string apiUrl = "http://172.16.0.66:9055/api/DzReport/DzDataNew";
                //string apiUrl = "https://localhost:8443/api/DzReport/DzDataDemo";
                string reqJson = JsonConvert.SerializeObject(_materialItems);
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(apiUrl);
                request.Method = "POST";
                request.ContentType = "application/json";
                request.Timeout = 60000;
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
                        _DetailItems = JsonConvert.DeserializeObject<List<DetailItem>>(JsonConvert.SerializeObject(reportData));
                        
                        _materialItems = _materialItems
                            .Where(item => _DetailItems.Any(m => m.存货编码 == item.cInvCode))
                            .ToList();
                        var detailQtyGroup = _DetailItems
                            .GroupBy(d => d.存货编码)
                            .ToDictionary(
                                g => g.Key,  // 键：存货编码（MaterialCode）
                                g => g.Sum(d => d.可用呆滞数量) // 值：该编码的可用呆滞数量合计
                            );

                        // 5. 第三步：给_materialItems的StagnantQtySum赋值
                        foreach (var item in _materialItems)
                        {
                            // 匹配编码，存在则赋值合计值，否则赋值0
                            if (detailQtyGroup.TryGetValue(item.cInvCode, out decimal totalQty))
                            {
                                item.StagnantQtySum = totalQty;
                            }
                        }
                    }
                }
                if (reportData == null || reportData.Count == 0)
                {
                    HasData = false;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                    return;
                }

                BindGrid(reportData);
                HasData = true;
                lblPrompt.Text = "以下存货涉及呆滞，是否进行调拨处理？";
            }
            catch (Exception ex)
            {
                ApiCallFailed = true;
                MessageBox.Show("获取远程呆滞数据失败: " + ex.Message + "\r\n" + ex.StackTrace);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void BindGrid(List<JObject> data)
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

        private void ApplyGridStyle()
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
            dgvData.RowTemplate.Height = 30;
        }

        private void CenterBottomButtons()
        {
            int spacing = 24;
            int totalWidth = btnTransfer.Width + btnNoTransfer.Width + spacing;
            int startX = (pnlBottom.ClientSize.Width - totalWidth) / 2;
            int y = (pnlBottom.ClientSize.Height - btnTransfer.Height) / 2;

            if (startX < 0) startX = 0;
            if (y < 0) y = 0;

            btnTransfer.Location = new Point(startX, y);
            btnNoTransfer.Location = new Point(btnTransfer.Right + spacing, y);
        }

        private void DgvData_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A)
            {
                dgvData.ClearSelection();
                dgvData.SelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.Control && e.KeyCode == Keys.C)
            {
                CopyGridToClipboard();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CopyGridToClipboard()
        {
            try
            {
                DataObject dataObject = dgvData.GetClipboardContent();
                if (dataObject != null)
                {
                    Clipboard.SetDataObject(dataObject, true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制表格内容失败: " + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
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

        /// <summary>
        /// 调拨按钮点击事件（核心逻辑）
        /// </summary>
        private void BtnTransfer_Click(object sender, EventArgs e)
        {
            try
            {
                this.DialogResult = DialogResult.No;
                this.Close();
                return;
                // 2. 封装选中的表格数据为List<StagnantDataModel>
                List<StagnantDataModel> selectedData = new List<StagnantDataModel>();
                foreach (DataGridViewRow row in dgvData.SelectedRows)
                {
                    // 跳过表头行
                    if (row.IsNewRow) continue;
                }
                // 3. 打开调拨窗体并传递数据
                List<TransferRetrun> outRetrun;
                using (TransferForm transferForm = new TransferForm(_ThisU8Login, _materialItems, _DetailItems, out outRetrun))
                {
                    // 显示模态窗体（阻塞式，等待窗体关闭后继续）
                    DialogResult result = transferForm.ShowDialog();
                    // 可选：处理调拨窗体返回结果（如调拨成功后的刷新逻辑）
                    if (result == DialogResult.OK)
                    {
                        //MessageBox.Show("调拨操作完成！", "成功", MessageBoxButtons.OK);
                        // 刷新预警表格（示例：清空选中行/重新加载数据）
                        //dgvData.ClearSelection();
                        // update the original list instance so the caller (SaveBef) sees the changes
                        _outTransferReturns.Clear();
                        if (outRetrun != null && outRetrun.Count > 0)
                        {
                            _outTransferReturns.AddRange(outRetrun);
                        }
                        this.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"调拨窗体打开失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnNoTransfer_Click(object sender, EventArgs e)
        {
            string reason;
            if (!ShowReasonDialog(out reason))
            {
                return;
            }
            RefuseReason = reason;
            this.DialogResult = DialogResult.No;
            this.Close();
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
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
                form.Size = new System.Drawing.Size(460, 260);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;

                lbl.AutoSize = false;
                lbl.Text = "请输入不调拨理由：";
                lbl.Location = new System.Drawing.Point(16, 16);
                lbl.Size = new System.Drawing.Size(420, 20);

                txt.Multiline = true;
                txt.Location = new System.Drawing.Point(16, 44);
                txt.Size = new System.Drawing.Size(420, 120);
                txt.ScrollBars = ScrollBars.Vertical;

                btnOk.Text = "确定";
                btnOk.Location = new System.Drawing.Point(256, 180);
                btnOk.Size = new System.Drawing.Size(80, 30);
                btnOk.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
                btnOk.FlatStyle = FlatStyle.Flat;
                btnOk.FlatAppearance.BorderSize = 0;
                btnOk.ForeColor = Color.White;
                btnOk.BackColor = Color.FromArgb(69, 110, 145);
                SetButtonRound(btnOk, 6);
                btnOk.Click += delegate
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
                btnCancel.Location = new System.Drawing.Point(356, 180);
                btnCancel.Size = new System.Drawing.Size(80, 30);
                btnCancel.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
                btnCancel.FlatStyle = FlatStyle.Flat;
                btnCancel.FlatAppearance.BorderSize = 0;
                btnCancel.ForeColor = Color.White;
                btnCancel.BackColor = Color.FromArgb(160, 160, 160);
                SetButtonRound(btnCancel, 6);
                btnCancel.Click += delegate
                {
                    form.DialogResult = DialogResult.Cancel;
                    form.Close();
                };

                form.Controls.Add(lbl);
                form.Controls.Add(txt);
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);

                if (form.ShowDialog() == DialogResult.OK)
                {
                    reason = resultReason;
                    return true;
                }
            }

            return false;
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
