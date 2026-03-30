using Newtonsoft.Json;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StagnationRiskAPI.Models
{
    public class StagnantDataModel
    {
        [DisplayName("存货编码")]
        public string cInvCode { get; set; }
    }


    /// <summary>
    /// 调拨单冻结量请求模型
    /// </summary>
    public class TransVouchFrozenRequest
    {
        public string cCode { get; set; } = string.Empty;
        /// <summary>
        /// 账套号
        /// </summary>
        public string AccCode { get; set; }=string.Empty;

        /// <summary>
        /// 存货编码
        /// </summary>
        public string InvCode { get; set; } = string.Empty;

        /// <summary>
        /// 仓库编码
        /// </summary>
        public string cowhcode { get; set; } = string.Empty;

        public string ciwhcode { get; set; } = string.Empty;
        /// <summary>
        /// 数量
        /// </summary>
        public decimal Quantity { get; set; }

        /// <summary>
        /// 旧数量（仅修改时使用）
        /// </summary>
        public decimal OldQuantity { get; set; }

        /// <summary>
        /// 操作类型 A=新增 M=修改 D=删除
        /// </summary>
        public string OperateType { get; set; } = string.Empty;
    }

    public record DeptWarehousePermissionDto
    {
        public string AccCode { get; init; } = string.Empty;  // 账套号（必填）
        public string DeptCode { get; init; } = string.Empty;  // 部门编码（必填）
        public List<string> WarehouseCodes { get; init; } = new();
        public string? Remark { get; init; }
        public string? UpdatedBy { get; init; }
    }
    public class SaveAccConfigM
    {
        public string AccCode { get; set; } = string.Empty;
        public int stagnant_day { get; set; }
    }
    public class InvtoryStagnantM
    {
        public string InvCode { get; set; } = string.Empty;
        /// <summary>
        /// 冻结数量
        /// </summary>
        public int FrozenQty { get; set; }
        /// <summary>
        /// 释放数量
        /// </summary>
        public int ReleaseQty { get; set; }
    }

    public class MaterialFreezeReleaseMainDto
    {
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;

        public List<MaterialItemDto> MaterialList { get; set; } 
    }

    public class MaterialItemDto
    {
        public int XTFrozenQty { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Spec { get; set; } = string.Empty;
        public int FreezeNum { get; set; }
        public int ReleaseNum { get; set; }
    }
    /// <summary>
    /// 数据库查询中间实体（适配联表查询结果）
    /// </summary>
    public class MaterialFreezeReleaseQueryDto
    {
        public int XTFrozenQty { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string Spec { get; set; } = string.Empty;
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
        public int STRK_AccWarehouseID { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public int FreezeNum { get; set; }
        public int ReleaseNum { get; set; }
    }



    /// <summary>
    /// 仓库物料冻结/释放数据实体类
    /// 匹配目标JSON结构
    /// </summary>
    public class ExcelDataModel
    {
        /// <summary>
        /// 仓库编码
        /// </summary>
        [JsonProperty("仓库编码")]
        public string 仓库编码 { get; set; } = string.Empty;

        /// <summary>
        /// 仓库名称
        /// </summary>
        [JsonProperty("仓库名称")]
        public string 仓库名称 { get; set; } = string.Empty;

        /// <summary>
        /// 物料编码
        /// </summary>
        [JsonProperty("物料编码")]
        public string 物料编码 { get; set; } = string.Empty;

        /// <summary>
        /// 物料名称
        /// </summary>
        [JsonProperty("物料名称")]
        public string 物料名称 { get; set; } = string.Empty;

        /// <summary>
        /// 规格型号
        /// </summary>
        [JsonProperty("规格")]
        public string 规格 { get; set; } = string.Empty;

        /// <summary>
        /// 冻结数量
        /// </summary>
        [JsonProperty("冻结数量")]
        public string 冻结数量 { get; set; } = string.Empty;

        /// <summary>
        /// 释放数量
        /// </summary>
        [JsonProperty("释放数量")]
        public string 释放数量 { get; set; } = string.Empty;
    }

    /// <summary>
    /// 操作日志实体（与STRK_OperLog表字段对应）
    /// </summary>
    public class OperLogModel
    {       /// <summary>
            /// 日志主键ID
            /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long LogID { get; set; }
        public DateTime OperTime { get; set; }
        
        /// <summary>账套编码</summary>
        public string AccCode { get; set; } = string.Empty;
        /// <summary>仓库编码</summary>
        public string WarehouseCode { get; set; } = string.Empty;
        /// <summary>物料编码</summary>
        public string MaterialCode { get; set; } = string.Empty;
        /// <summary>旧冻结数量</summary>
        public decimal OldFreezeNum { get; set; } = 0m;
        /// <summary>旧释放数量</summary>
        public decimal OldReleaseNum { get; set; } = 0m;
        /// <summary>新冻结数量</summary>
        public decimal NewFreezeNum { get; set; } = 0m;
        /// <summary>新释放数量</summary>
        public decimal NewReleaseNum { get; set; } = 0m;
        /// <summary>操作人编码</summary>
        public string OperUserCode { get; set; } = string.Empty;
        /// <summary>操作人名称</summary>
        public string OperUserName { get; set; } = string.Empty;
        /// <summary>操作类型（固定为Excel导入操作/网页操作）</summary>
        public string OperType { get; set; } = "Excel导入操作";
        /// <summary>操作备注</summary>
        public string OperRemark { get; set; } = string.Empty;
    }

    // 新增：物料新增DTO
    public class AddMaterialDto
    {
        public int XTFreezeNum { get; set; }
        public int FreezeNum { get; set; }
        public int ReleaseNum { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
    }
    public class AddAccWarehouse
    {
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
    }


    // 新增：物料更新DTO
    public class UpdateMaterialDto
    {
        public string AccCode { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string MaterialCode { get; set; } = string.Empty;
        public int XTFreezeNum { get; set; }
        public int FreezeNum { get; set; }
        public int ReleaseNum { get; set; }
    }

    // 新增：物料删除DTO
    public class DeleteMaterialDto
    {
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
        public string MaterialCode { get; set; } = string.Empty;
    }

    // 物料新增 DTO（含冻结/释放数量）
    public class CreateMaterialDto
    {
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
        public string MaterialCode { get; set; } = string.Empty;
        public int XTFreezeNum { get; set; }
        public int FreezeNum { get; set; }
        public int ReleaseNum { get; set; }
    }

    /// <summary>
    /// 日志查询参数
    /// </summary>
    public class LogQueryDto
    {
        /// <summary>
        /// 账套号（模糊查询）
        /// </summary>
        public string? AccCode { get; set; }

        /// <summary>
        /// 仓库编码（模糊查询）
        /// </summary>
        public string? WarehouseCode { get; set; }

        /// <summary>
        /// 物料编码（模糊查询）
        /// </summary>
        public string? MaterialCode { get; set; }

        /// <summary>
        /// 操作人账号/姓名（模糊查询）
        /// </summary>
        public string? OperUser { get; set; }

        /// <summary>
        /// 操作类型（网页操作/Excel导入操作）
        /// </summary>
        public string? OperType { get; set; }

        /// <summary>
        /// 操作开始时间
        /// </summary>
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// 操作结束时间
        /// </summary>
        public DateTime? EndTime { get; set; }

        /// <summary>
        /// 页码（默认1）
        /// </summary>
        [Range(1, int.MaxValue)]
        public int PageNum { get; set; } = 1;

        /// <summary>
        /// 每页条数（默认20）
        /// </summary>
        [Range(1, 100)]
        public int PageSize { get; set; } = 20;
    }

    /// <summary>
    /// 分页返回结果
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class PageResult<T>
    {
        /// <summary>
        /// 总条数
        /// </summary>
        public long Total { get; set; }

        /// <summary>
        /// 当前页数据
        /// </summary>
        public List<T> Rows { get; set; } = new List<T>();
    }

    public class InventoryStagnantReportItem
    {
        public decimal totalStagnantQty { get; set; }
        public decimal XTfrozenQty { get; set; }
        public string xqQty { get; set; } = string.Empty;   
        public string AccCode { get; set; } = string.Empty;
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public decimal StagnantQty { get; set; }
        public decimal FrozenQty { get; set; }
        public decimal ReleaseQty { get; set; }
    }

}
