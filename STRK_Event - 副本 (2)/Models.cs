using System.ComponentModel;

namespace STRK_Event
{
    public class StagnantItem
    {
        [DisplayName("序号")]
        public string AccCode { get; set; }

        [DisplayName("仓库")]
        public string WarehouseName { get; set; }

        [DisplayName("存货编码")]
        public string MaterialCode { get; set; }

        [DisplayName("存货名称")]
        public string MaterialName { get; set; }

        [DisplayName("呆滞数量")]
        public decimal StagnantQty { get; set; }

        [DisplayName("本次调拨数量")]
        public decimal ThisTransfer { get; set; }
    }

    public class DetailItem
    {
        [DisplayName("序号")]
        public int Seq { get; set; }

        [DisplayName("采退数量")]
        public decimal ReturnQty { get; set; }

        [DisplayName("采退仓库")]
        public string Warehouse { get; set; }

        [DisplayName("本次调拨数量")]
        public decimal ThisTransfer { get; set; }
    }

    public class DZData
    {
        public int Seq { get; set; }
    }
}
