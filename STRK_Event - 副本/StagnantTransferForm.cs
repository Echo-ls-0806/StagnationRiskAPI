using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace STRK_Event
{
    public partial class StagnantTransferForm : Form
    {
        private readonly BindingList<StagnantItem> _mainItems;
        private readonly BindingList<DetailItem> _detailItems;

        public StagnantTransferForm()
        {
            InitializeComponent();
            _mainItems = new BindingList<StagnantItem>(new List<StagnantItem>());
            _detailItems = new BindingList<DetailItem>();

            if (!IsInDesignMode())
            {
                BindSources();
            }
        }

        public StagnantTransferForm(List<StagnantItem> items)
        {
            InitializeComponent();
            _mainItems = new BindingList<StagnantItem>(items ?? new List<StagnantItem>());
            _detailItems = new BindingList<DetailItem>();

            if (!IsInDesignMode())
            {
                BindSources();
            }
        }

        private void BindSources()
        {
            dgvMain.DataSource = _mainItems;
            dgvDetail.DataSource = _detailItems;

            if (_mainItems.Count > 0)
            {
                BindDetailByMain(_mainItems[0]);
            }
        }

        private bool IsInDesignMode()
        {
            return LicenseManager.UsageMode == LicenseUsageMode.Designtime || (this.Site != null && this.Site.DesignMode);
        }

        private void dgvMain_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _mainItems.Count) return;
            BindDetailByMain(_mainItems[e.RowIndex]);
        }

        private void btnAddMain_Click(object sender, EventArgs e)
        {
            _mainItems.Add(new StagnantItem
            {
                AccCode = (_mainItems.Count + 1).ToString("000"),
                MaterialCode = string.Empty,
                MaterialName = string.Empty,
                WarehouseName = string.Empty,
                StagnantQty = 0m,
                ThisTransfer = 0m
            });
        }

        private void btnAddDetail_Click(object sender, EventArgs e)
        {
            _detailItems.Add(new DetailItem
            {
                Seq = _detailItems.Count + 1,
                ReturnQty = 0m,
                Warehouse = string.Empty,
                ThisTransfer = 0m
            });
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            MessageBox.Show("保存成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void BindDetailByMain(StagnantItem main)
        {
            _detailItems.Clear();
            _detailItems.Add(new DetailItem
            {
                Seq = 1,
                ReturnQty = main.StagnantQty,
                Warehouse = "科利仓",
                ThisTransfer = main.ThisTransfer
            });
            _detailItems.Add(new DetailItem
            {
                Seq = 2,
                ReturnQty = main.StagnantQty > 0 ? main.StagnantQty / 2 : 0m,
                Warehouse = "原材料仓",
                ThisTransfer = main.ThisTransfer > 0 ? main.ThisTransfer / 2 : 0m
            });
        }
    }
}
