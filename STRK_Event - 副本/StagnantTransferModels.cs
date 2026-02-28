namespace STRK_Event
{
    public class StagnantItem
    {
        public string AccCode { get; set; }
        public string WarehouseName { get; set; }
        public string MaterialCode { get; set; }
        public string MaterialName { get; set; }
        public decimal StagnantQty { get; set; }
        public decimal ThisTransfer { get; set; }
    }

    public class DetailItem
    {
        public int Seq { get; set; }
        public decimal ReturnQty { get; set; }
        public string Warehouse { get; set; }
        public decimal ThisTransfer { get; set; }
    }
}
