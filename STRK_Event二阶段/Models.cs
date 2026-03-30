using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace STRK_Event
{
    public class TransVouchResponse
    {
        public bool Status { get; set; }
        public string Message { get; set; }
        public object Data { get; set; }
    }
    public class TransVouch
    {
        public string accId { get; set; }

        /// <summary>
        /// 账套号 
        /// </summary>
        public string sDate { get; set; }
        /// <summary>
        /// 用户名
        /// </summary>
        public string user { get; set; }
        /// <summary>
        /// 密码
        /// </summary>
        public string pwd { get; set; }
        /// <summary>
        /// 子件集合
        /// </summary>
        public List<Head> Heads { get; set; }

    }
    public class Head
    {
        public string cmaker { get; set; }
        public string ciwhcode { get; set; } //转入仓库编码，string类型
        public string cowhcode { get; set; } //转出仓库编码，string类型
        public string codepcode { get; set; }
        public string cidepcode { get; set; }
        public string ctvcode { get; set; } //单据号，string类型
        public string dtvdate { get; set; } //日期，DateTime类型
        public string cbustype { get; set; } //业务类型，string类型
        public List<Bodys> Bodys { get; set; }
    }
    public class Bodys
    {
        public string cinvcode { get; set; } //存货编码，string类型
        public string itvquantity { get; set; } //数量，double类型
    }


    public class ThisU8Login
    {
        public string userName { get; set; }
        public string accId { get; set; }

        /// <summary>
        /// 账套号 
        /// </summary>
        public string sDate { get; set; }
        /// <summary>
        /// 用户名
        /// </summary>
        public string user { get; set; }
        /// <summary>
        /// 密码
        /// </summary>
        public string pwd { get; set; }
        /// <summary>
        /// 子件集合
        /// </summary>
    }

    /// <summary>
    /// 调拨单冻结量请求模型
    /// </summary>
    public class TransVouchFrozenRequest
    {
        public string AccCode { get; set; }

        /// <summary>
        /// 账套号
        /// </summary>
        public string cCode { get; set; }

        /// <summary>
        /// 存货编码
        /// </summary>
        public string InvCode { get; set; }

        public string cowhcode { get; set; }

        public string ciwhcode { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        public decimal Quantity { get; set; }

        /// <summary>
        /// 旧数量（仅修改时使用）
        /// </summary>
        public decimal OldQuantity { get; set; }

       
        public string OperateType { get; set; }
    }
    /// <summary>
    /// 外部传入的呆滞数据模型（预警窗体传递）
    /// </summary>
    public class StagnantDataModel
    {
        [DisplayName("账套号")]
        public string AccCode { get; set; }
        [DisplayName("请购单行号")]
        public string iRow { get; set; } 
        [DisplayName("存货编码")]
        public string cInvCode { get; set; }  
        [DisplayName("存货名称")]
        public string cInvName { get; set; }  
        [DisplayName("规格型号")]
        public string cInvStd { get; set; }
        [DisplayName("转入仓库编码")]
        public string cIWhCode { get; set; }
        [DisplayName("转入仓库名称")]
        public string cIWhName { get; set; }
        [DisplayName("请购数量")]
        public string qgQty { get; set; }
        [DisplayName("呆滞总数")]
        public decimal StagnantQtySum { get; set; }
        [DisplayName("本次调拨总数")]
        public decimal ThisTransferQtySum { get; set; }
    }
    public class TransferRetrun 
    {
        public string cInvCode { get; set; }
        public string iRow { get; set; }
        public decimal DbQty { get; set; }
        public string DBcode { get; set; }
    }
    public class DetailItem
    {
        [DisplayName("账套号")]
        public string 账套号 { get; set; }
        [DisplayName("存货编码")]
        public string 存货编码 { get; set; }
        [DisplayName("存货名称")]
        public string 存货名称 { get; set; }
        [DisplayName("仓库编码")]
        public string 仓库编码 { get; set; }
        [DisplayName("仓库名称")]
        public string 仓库名称 { get; set; }
        [DisplayName("可用呆滞数量")]
        public decimal 可用呆滞数量 { get; set; }
        [DisplayName("本次调拨数量")]
        public decimal 本次调拨数量 { get; set; }
    }

    public class DZData
    {
        public int Seq { get; set; }
    }
}
