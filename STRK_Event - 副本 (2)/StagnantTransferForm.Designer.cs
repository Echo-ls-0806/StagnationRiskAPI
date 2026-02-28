using System;
using System.Drawing;
using System.Windows.Forms;

namespace STRK_Event
{
    partial class StagnantTransferForm
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlHeader;
        private Label lblOutDept;
        private Label lblInDept;
        private Label lblRemark;
        private TextBox txtOutDept;
        private TextBox txtInDept;
        private TextBox txtRemark;

        private SplitContainer splitContainer;
        private GroupBox grpMain;
        private GroupBox grpDetail;
        private Panel pnlBottom;

        private DataGridView dgvMain;
        private DataGridView dgvDetail;

        private Button btnSave;
        private Button btnClose;

        private DataGridViewTextBoxColumn colMainSeq;
        private DataGridViewTextBoxColumn colMainCode;
        private DataGridViewTextBoxColumn colMainName;
        private DataGridViewTextBoxColumn colMainSpec;
        private DataGridViewTextBoxColumn colMainReqQty;
        private DataGridViewTextBoxColumn colMainTotalQty;
        private DataGridViewTextBoxColumn colMainTransferQty;

        private DataGridViewTextBoxColumn colDetailSeq;
        private DataGridViewTextBoxColumn colDetailQty;
        private DataGridViewTextBoxColumn colDetailWarehouse;
        private DataGridViewTextBoxColumn colDetailQty2;
        private DataGridViewTextBoxColumn colDetailTransfer;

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
            this.components = new System.ComponentModel.Container();
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblOutDept = new System.Windows.Forms.Label();
            this.lblInDept = new System.Windows.Forms.Label();
            this.lblRemark = new System.Windows.Forms.Label();
            this.txtOutDept = new System.Windows.Forms.TextBox();
            this.txtInDept = new System.Windows.Forms.TextBox();
            this.txtRemark = new System.Windows.Forms.TextBox();
            this.splitContainer = new System.Windows.Forms.SplitContainer();
            this.grpMain = new System.Windows.Forms.GroupBox();
            this.dgvMain = new System.Windows.Forms.DataGridView();
            this.colMainSeq = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainSpec = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainReqQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainTotalQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMainTransferQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.grpDetail = new System.Windows.Forms.GroupBox();
            this.dgvDetail = new System.Windows.Forms.DataGridView();
            this.colDetailSeq = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailWarehouse = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailQty2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailTransfer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlBottom = new System.Windows.Forms.Panel();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            this.pnlHeader.SuspendLayout();
            this.splitContainer.Panel1.SuspendLayout();
            this.splitContainer.Panel2.SuspendLayout();
            this.splitContainer.SuspendLayout();
            this.grpMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).BeginInit();
            this.grpDetail.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDetail)).BeginInit();
            this.pnlBottom.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlHeader
            // 
            this.pnlHeader.Controls.Add(this.txtRemark);
            this.pnlHeader.Controls.Add(this.txtInDept);
            this.pnlHeader.Controls.Add(this.txtOutDept);
            this.pnlHeader.Controls.Add(this.lblRemark);
            this.pnlHeader.Controls.Add(this.lblInDept);
            this.pnlHeader.Controls.Add(this.lblOutDept);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1000, 44);
            this.pnlHeader.TabIndex = 0;
            // 
            // lblOutDept
            // 
            this.lblOutDept.AutoSize = true;
            this.lblOutDept.Location = new System.Drawing.Point(12, 15);
            this.lblOutDept.Name = "lblOutDept";
            this.lblOutDept.Size = new System.Drawing.Size(59, 12);
            this.lblOutDept.TabIndex = 0;
            this.lblOutDept.Text = "转出部门:";
            // 
            // lblInDept
            // 
            this.lblInDept.AutoSize = true;
            this.lblInDept.Location = new System.Drawing.Point(238, 15);
            this.lblInDept.Name = "lblInDept";
            this.lblInDept.Size = new System.Drawing.Size(59, 12);
            this.lblInDept.TabIndex = 1;
            this.lblInDept.Text = "转入部门:";
            // 
            // lblRemark
            // 
            this.lblRemark.AutoSize = true;
            this.lblRemark.Location = new System.Drawing.Point(464, 15);
            this.lblRemark.Name = "lblRemark";
            this.lblRemark.Size = new System.Drawing.Size(35, 12);
            this.lblRemark.TabIndex = 2;
            this.lblRemark.Text = "备注:";
            // 
            // txtOutDept
            // 
            this.txtOutDept.Location = new System.Drawing.Point(74, 12);
            this.txtOutDept.Name = "txtOutDept";
            this.txtOutDept.Size = new System.Drawing.Size(150, 21);
            this.txtOutDept.TabIndex = 3;
            // 
            // txtInDept
            // 
            this.txtInDept.Location = new System.Drawing.Point(300, 12);
            this.txtInDept.Name = "txtInDept";
            this.txtInDept.Size = new System.Drawing.Size(150, 21);
            this.txtInDept.TabIndex = 4;
            // 
            // txtRemark
            // 
            this.txtRemark.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.txtRemark.Location = new System.Drawing.Point(505, 12);
            this.txtRemark.Name = "txtRemark";
            this.txtRemark.Size = new System.Drawing.Size(483, 21);
            this.txtRemark.TabIndex = 5;
            // 
            // splitContainer
            // 
            this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer.Location = new System.Drawing.Point(0, 44);
            this.splitContainer.Name = "splitContainer";
            this.splitContainer.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitContainer.Panel1
            // 
            this.splitContainer.Panel1.Controls.Add(this.grpMain);
            // 
            // splitContainer.Panel2
            // 
            this.splitContainer.Panel2.Controls.Add(this.grpDetail);
            this.splitContainer.Size = new System.Drawing.Size(1000, 564);
            this.splitContainer.SplitterDistance = 300;
            this.splitContainer.SplitterWidth = 6;
            this.splitContainer.TabIndex = 1;
            // 
            // grpMain
            // 
            this.grpMain.Controls.Add(this.dgvMain);
            this.grpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpMain.Location = new System.Drawing.Point(0, 0);
            this.grpMain.Name = "grpMain";
            this.grpMain.Size = new System.Drawing.Size(1000, 300);
            this.grpMain.TabIndex = 0;
            this.grpMain.TabStop = false;
            this.grpMain.Text = "";
            // 
            // dgvMain
            // 
            this.dgvMain.AllowUserToAddRows = false;
            this.dgvMain.AllowUserToDeleteRows = false;
            this.dgvMain.AutoGenerateColumns = false;
            this.dgvMain.BackgroundColor = System.Drawing.Color.White;
            this.dgvMain.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMain.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colMainSeq,
            this.colMainCode,
            this.colMainName,
            this.colMainSpec,
            this.colMainReqQty,
            this.colMainTotalQty,
            this.colMainTransferQty});
            this.dgvMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMain.Location = new System.Drawing.Point(3, 17);
            this.dgvMain.MultiSelect = false;
            this.dgvMain.Name = "dgvMain";
            this.dgvMain.RowHeadersVisible = false;
            this.dgvMain.RowTemplate.Height = 23;
            this.dgvMain.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvMain.Size = new System.Drawing.Size(994, 280);
            this.dgvMain.TabIndex = 0;
            this.dgvMain.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMain_CellDoubleClick);
            // 
            // colMainSeq
            // 
            this.colMainSeq.DataPropertyName = "AccCode";
            this.colMainSeq.HeaderText = "序号";
            this.colMainSeq.Name = "colMainSeq";
            this.colMainSeq.ReadOnly = true;
            this.colMainSeq.Width = 60;
            // 
            // colMainCode
            // 
            this.colMainCode.DataPropertyName = "MaterialCode";
            this.colMainCode.HeaderText = "存货编码";
            this.colMainCode.Name = "colMainCode";
            this.colMainCode.Width = 130;
            // 
            // colMainName
            // 
            this.colMainName.DataPropertyName = "MaterialName";
            this.colMainName.HeaderText = "存货名称";
            this.colMainName.Name = "colMainName";
            this.colMainName.Width = 150;
            // 
            // colMainSpec
            // 
            this.colMainSpec.DataPropertyName = "WarehouseName";
            this.colMainSpec.HeaderText = "规格";
            this.colMainSpec.Name = "colMainSpec";
            this.colMainSpec.Width = 120;
            // 
            // colMainReqQty
            // 
            this.colMainReqQty.DataPropertyName = "StagnantQty";
            this.colMainReqQty.HeaderText = "请购数量";
            this.colMainReqQty.Name = "colMainReqQty";
            this.colMainReqQty.Width = 110;
            // 
            // colMainTotalQty
            // 
            this.colMainTotalQty.DataPropertyName = "StagnantQty";
            this.colMainTotalQty.HeaderText = "采购总数";
            this.colMainTotalQty.Name = "colMainTotalQty";
            this.colMainTotalQty.Width = 110;
            // 
            // colMainTransferQty
            // 
            this.colMainTransferQty.DataPropertyName = "ThisTransfer";
            this.colMainTransferQty.HeaderText = "本次调拨总数";
            this.colMainTransferQty.Name = "colMainTransferQty";
            this.colMainTransferQty.Width = 130;
            // 
            // grpDetail
            // 
            this.grpDetail.Controls.Add(this.dgvDetail);
            this.grpDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpDetail.Location = new System.Drawing.Point(0, 0);
            this.grpDetail.Name = "grpDetail";
            this.grpDetail.Size = new System.Drawing.Size(1000, 258);
            this.grpDetail.TabIndex = 0;
            this.grpDetail.TabStop = false;
            this.grpDetail.Text = "呆滞信息展示";
            // 
            // dgvDetail
            // 
            this.dgvDetail.AllowUserToAddRows = false;
            this.dgvDetail.AllowUserToDeleteRows = false;
            this.dgvDetail.AutoGenerateColumns = false;
            this.dgvDetail.BackgroundColor = System.Drawing.Color.White;
            this.dgvDetail.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDetail.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colDetailSeq,
            this.colDetailQty,
            this.colDetailWarehouse,
            this.colDetailQty2,
            this.colDetailTransfer});
            this.dgvDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDetail.Location = new System.Drawing.Point(3, 17);
            this.dgvDetail.MultiSelect = false;
            this.dgvDetail.Name = "dgvDetail";
            this.dgvDetail.RowHeadersVisible = false;
            this.dgvDetail.RowTemplate.Height = 23;
            this.dgvDetail.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDetail.Size = new System.Drawing.Size(994, 238);
            this.dgvDetail.TabIndex = 0;
            // 
            // colDetailSeq
            // 
            this.colDetailSeq.DataPropertyName = "Seq";
            this.colDetailSeq.HeaderText = "序号";
            this.colDetailSeq.Name = "colDetailSeq";
            this.colDetailSeq.ReadOnly = true;
            this.colDetailSeq.Width = 60;
            // 
            // colDetailQty
            // 
            this.colDetailQty.DataPropertyName = "ReturnQty";
            this.colDetailQty.HeaderText = "采退数量";
            this.colDetailQty.Name = "colDetailQty";
            this.colDetailQty.Width = 120;
            // 
            // colDetailWarehouse
            // 
            this.colDetailWarehouse.DataPropertyName = "Warehouse";
            this.colDetailWarehouse.HeaderText = "采退仓库";
            this.colDetailWarehouse.Name = "colDetailWarehouse";
            this.colDetailWarehouse.Width = 150;
            // 
            // colDetailQty2
            // 
            this.colDetailQty2.DataPropertyName = "ReturnQty";
            this.colDetailQty2.HeaderText = "采退数量";
            this.colDetailQty2.Name = "colDetailQty2";
            this.colDetailQty2.Width = 120;
            // 
            // colDetailTransfer
            // 
            this.colDetailTransfer.DataPropertyName = "ThisTransfer";
            this.colDetailTransfer.HeaderText = "本次调拨数量";
            this.colDetailTransfer.Name = "colDetailTransfer";
            this.colDetailTransfer.Width = 130;
            // 
            // pnlBottom
            // 
            this.pnlBottom.Controls.Add(this.btnClose);
            this.pnlBottom.Controls.Add(this.btnSave);
            this.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlBottom.Location = new System.Drawing.Point(0, 608);
            this.pnlBottom.Name = "pnlBottom";
            this.pnlBottom.Size = new System.Drawing.Size(1000, 52);
            this.pnlBottom.TabIndex = 2;
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(400, 11);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(90, 30);
            this.btnSave.TabIndex = 0;
            this.btnSave.Text = "保存";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnClose
            // 
            this.btnClose.Location = new System.Drawing.Point(510, 11);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(90, 30);
            this.btnClose.TabIndex = 1;
            this.btnClose.Text = "关闭";
            this.btnClose.UseVisualStyleBackColor = true;
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            // 
            // StagnantTransferForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))));
            this.ClientSize = new System.Drawing.Size(1000, 660);
            this.Controls.Add(this.splitContainer);
            this.Controls.Add(this.pnlBottom);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("宋体", 9F);
            this.Name = "StagnantTransferForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "";
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.splitContainer.Panel1.ResumeLayout(false);
            this.splitContainer.Panel2.ResumeLayout(false);
            this.splitContainer.ResumeLayout(false);
            this.grpMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvMain)).EndInit();
            this.grpDetail.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvDetail)).EndInit();
            this.pnlBottom.ResumeLayout(false);
            this.ResumeLayout(false);

        }
    }
}
