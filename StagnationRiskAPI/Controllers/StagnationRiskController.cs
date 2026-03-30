using Microsoft.AspNetCore.Mvc;
using StagnationRiskAPI.Helpers;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Dapper;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using StagnationRiskAPI.Models;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using Newtonsoft.Json;
using System.Security.Claims;
using System.IO;
using Microsoft.AspNetCore.Http;

namespace StagnationRiskAPI.Controllers
{
    /// <summary>
    /// 呆滞风险相关接口（账套、仓库管理）
    /// </summary>
    [ApiController]
    [Route("api/[controller]")] // 统一添加api前缀，规范接口路由
    [Produces("application/json")] // 明确返回JSON格式
    //[Authorize] //是否启用认证
    public class StagnationRiskController : BaseApiController
    {
        private readonly ILogger<StagnationRiskController> _logger;
        private readonly string _baseU8ConnectionString; // 预加载基础连接字符串，避免重复解析
        private readonly Tools _tools; // 预加载基础连接字符串，避免重复解析
        private readonly IConfiguration _configuration;

        /// <summary>
        /// 构造函数依赖注入
        /// </summary>
        /// <param name="logger">日志服务</param>
        /// <param name="configuration">配置服务</param>
        public StagnationRiskController(ILogger<StagnationRiskController> logger,IConfiguration configuration,Tools tools) : base(configuration) // 关键：调用基类构造函数传递IConfiguration
        {
            _tools = tools;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger)); // 空值校验
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            // 预解析基础连接字符串，避免重复调用ToString()和Replace()
            _baseU8ConnectionString = _configuration["ConfigValues:U8ConStr"]
                ?? throw new InvalidOperationException("未配置U8数据库连接字符串（ConfigValues:U8ConStr）");
            _baseU8ConnectionString = _baseU8ConnectionString.Replace("DBName", "UFSystem");
        }

        
        /// <summary>
        /// 获取所有账套信息（cAcc_Id=账套编码，cAcc_Name=账套名称）
        /// </summary>
        /// <remarks>
        /// 查询U8系统所有账套及呆滞天数设置。用于前端账套选择和配置展示。
        /// </remarks>
        /// <returns>账套列表</returns>
        [AllowAnonymous] // 允许未认证用户访问
        [HttpGet("GetAccount")] 
        public async Task<IActionResult> GetAccount(string? NowAccID)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                if (NowAccID == "100" || NowAccID == "102" || NowAccID == "105")
                {
                    var accountList = conn.Query("SELECT cAcc_Id, cAcc_Name,stagnant_day FROM UA_Account left join STRK_AccSet on AccCode=cAcc_Id where cAcc_Id in('100','102','105')").ToList();
                    return Success(accountList, "获取账套信息成功");
                }
                else {
                    var accountList = conn.Query("SELECT cAcc_Id, cAcc_Name,stagnant_day FROM UA_Account left join STRK_AccSet on AccCode=cAcc_Id").ToList();
                    return Success(accountList, "获取账套信息成功");
                }
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
        }
        /// <summary>
        /// 保存账套呆滞天数设置
        /// </summary>
        /// <remarks>
        /// 新增或更新指定账套的呆滞天数。用于风险参数配置。
        /// </remarks>
        /// <param name="input">账套编码和呆滞天数</param>
        /// <returns>操作结果</returns>
        [HttpPost("AccSet")]
        public async Task<IActionResult> AccSet(SaveAccConfigM input)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                if (conn.Query("select 1 from STRK_AccSet where AccCode=@AccCode ", input).Any())
                {
                    conn.Execute($"update STRK_AccSet set stagnant_day=@stagnant_day where AccCode=@AccCode", input);
                }
                else
                {
                    conn.Execute($"insert into STRK_AccSet values(@AccCode,@stagnant_day)", input);
                }
                return Success();
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
        }
        /// <summary>
        /// 获取账套仓库配置信息
        /// </summary>
        /// <remarks>
        /// 查询指定账套下已配置的仓库列表。
        /// </remarks>
        /// <param name="AccCode">账套编码</param>
        /// <returns>仓库配置信息</returns>
        [HttpGet("GetAccWarehouse")]
        public async Task<IActionResult> GetAccWarehouse([FromQuery, Required] string AccCode)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);

                // 获取当前用户信息
                var user = GetCurrentUser();
                // 1) 账套数据库
                var dbName = conn.QueryFirstOrDefault<string>(
                    "SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccCode",
                    new { AccCode });
                //var deptCode = user?.DeptCode;
                // 2) 人员信息（账套库）
                var person = conn.QueryFirstOrDefault<dynamic>(
                    @$"SELECT cPsn_Num, cPsn_Name, cDept_num
                       FROM {dbName}..hr_hi_person
                       WHERE cPsn_Num = @UserId",
                    new { user.UserId });
                if (person == null)
                {
                    person = conn.QueryFirstOrDefault<dynamic>(
                   @$"SELECT cPsn_Num, cPsn_Name, cDept_num
                       FROM {dbName}..hr_hi_person
                       WHERE cPsn_Name = @UserName",
                   new { user.UserName });
                    if (person == null)
                    {
                        return Unauthorized("人员在所选账套不存在");
                    }
                }

                if (string.IsNullOrEmpty(person.cDept_num))
                    return Fail("未分配部门，无法获取仓库权限");

                // 查询当前账套下该部门有权限的仓库编码
                var permittedWarehouseCodes = conn.Query<string>(
                    @"SELECT WarehouseCode FROM UFSystem..DeptWarehousePermission 
                      WHERE AccCode = @AccCode AND DeptCode = @DeptCode",
                    new { AccCode, DeptCode = person.cDept_num }
                ).ToList();

                if (permittedWarehouseCodes == null || permittedWarehouseCodes.Count == 0)
                    return Success(new List<object>(), "当前部门无可用仓库权限");

                //var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = AccCode }).FirstOrDefault();

                var Whs = conn.Query(
                    @$"SELECT Whcode as warehouseCode, cWhName as warehouseName 
                       FROM STRK_AccWarehouse
                       LEFT JOIN {dbName}..Warehouse ON Whcode = cWhcode
                       WHERE AccCode = @AccCode AND Whcode IN @PermittedCodes",
                    new { AccCode, PermittedCodes = permittedWarehouseCodes }
                ).ToList();

                return Success(Whs);
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
        }

        /// <summary>
        /// 删除账套仓库配置信息
        /// </summary>
        /// <remarks>
        /// 删除指定账套下的仓库配置及相关物料明细。
        /// </remarks>
        /// <param name="AccCode">账套编码</param>
        /// <param name="Whcode">仓库编码</param>
        /// <returns>操作结果</returns>
        [HttpGet("DelAccWarehouse")]
        public async Task<IActionResult> DelAccWarehouse([FromQuery, Required] string AccCode, string Whcode)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();

                var id = conn.Query<int>("select id FROM STRK_AccWarehouse WHERE AccCode = @AccCode and Whcode=@Whcode", new { AccCode, Whcode }, tran).FirstOrDefault();
                if (id == 0)
                {
                    tran.Rollback();
                    return Fail("仓库配置不存在");
                }

                // 预取将被删除的物料，用于日志记录
                var invRows = conn.Query<dynamic>(
                    @"SELECT InvCode,isnull(FrozenQty,0) FrozenQty,isnull(ReleaseQty,0) as ReleaseQty
                      FROM STRK_InvList 
                      WHERE STRK_AccWarehouseID = @id", new { id }, tran).ToList();

                // 先删除物料明细
                conn.Execute("delete FROM STRK_InvList WHERE STRK_AccWarehouseID=@id", new { id }, tran);
                // 再删除仓库配置
                conn.Execute("delete FROM STRK_AccWarehouse WHERE id = @id ", new { id }, tran);

                // 写操作日志（参照 DeleteMaterial）
                var user = GetCurrentUser();
                foreach (var row in invRows)
                {
                    var logModel = new OperLogModel
                    {
                        AccCode = AccCode,
                        WarehouseCode = Whcode,
                        MaterialCode = row.InvCode,
                        OldFreezeNum = (decimal)row.FrozenQty,
                        OldReleaseNum = (decimal)row.ReleaseQty,
                        NewFreezeNum = 0m,
                        NewReleaseNum = 0m,
                        OperUserCode = user?.UserId ?? string.Empty,
                        OperUserName = user?.UserName ?? string.Empty,
                        OperType = "删除",
                        OperRemark = "删除仓库级联删除物料"
                    };
                    WriteOperLog(conn, tran, logModel);
                }

                tran.Commit();
                return Success();
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
            catch (Exception ex)
            {
                return Fail(ex.Message);
            }
        }

        /// <summary>
        /// 获取指定账套对应的仓库列表（根据DeptWarehousePermission权限过滤）
        /// </summary>
        /// <remarks>
        /// 查询指定账套下当前用户有权限的仓库列表。
        /// </remarks>
        /// <param name="AccCode">账套编码</param>
        /// <returns>仓库列表</returns>
        [HttpGet("GetWarehouse")]
        public async Task<IActionResult> GetWarehouse([FromQuery, Required] string AccCode)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);

                // 获取当前用户信息
                var user = GetCurrentUser();
       
                // 获取账套数据库名
                var dbName = conn.Query<string>(
                    "SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID",
                    new { AccID = AccCode }
                ).FirstOrDefault();
                var cDept_num = conn.Query<string>(
                  @$"SELECT  cDept_num
                       FROM {dbName}..hr_hi_person
                       WHERE cPsn_Name = @cPsn_Name",
                  new { cPsn_Name= user?.UserName }).FirstOrDefault();

                if (string.IsNullOrEmpty(cDept_num))
                    return Fail("未分配部门，无法获取仓库权限");

                // 查询当前账套下该部门有权限的仓库编码
                var permittedWarehouseCodes = conn.Query<string>(
                    @"SELECT WarehouseCode FROM UFSystem..DeptWarehousePermission 
                              WHERE AccCode = @AccCode AND DeptCode = @DeptCode",
                    new { AccCode, DeptCode = cDept_num }
                ).ToList();

                if (permittedWarehouseCodes == null || permittedWarehouseCodes.Count == 0)
                    return Success(new List<object>(), "当前部门无可用仓库权限");




                // 查询有权限的仓库
                var warehouses = conn.Query(
                    @$"SELECT cWhCode as warehouseCode, cWhName as warehouseName
                               FROM {dbName}..[Warehouse]
                               WHERE cWhCode IN @PermittedCodes",
                    new { PermittedCodes = permittedWarehouseCodes }
                ).ToList();

                return Success(warehouses, "获取仓库信息成功");
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
        }

        /// <summary>
        /// 新增仓库
        /// </summary>
        [HttpPost("AddAccWarehouse")]
        public async Task<IActionResult> AddAccWarehouse([FromBody] AddAccWarehouse input)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = input.AccCode }, tran).FirstOrDefault();
                    // 获取STRK_AccWarehouseID
                    var strkAccWarehouseID = conn.QueryFirstOrDefault<int>(
                        "SELECT ID FROM STRK_AccWarehouse WHERE AccCode = @AccCode AND Whcode = @WarehouseCode",
                        new { input.AccCode, input.WarehouseCode }, tran);

                    if (strkAccWarehouseID == 0)
                    {
                        strkAccWarehouseID = conn.ExecuteScalar<int>(
                            @"INSERT INTO STRK_AccWarehouse ([AccCode], [Whcode]) OUTPUT INSERTED.Id VALUES (@AccCode, @WarehouseCode)",
                            new { input.AccCode, input.WarehouseCode }, tran);
                    }
                    else {
                        return Fail("仓库已存在");

                    }
                    tran.Commit();
                    return Success("新增成功");
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    return Fail($"新增失败: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                return Fail($"系统异常: {ex.Message}");
            }
        }
         
        /// <summary>
        /// 修改物料冻结释放数据
        /// </summary>
        [HttpPost("UpdateMaterial")]
        public async Task<IActionResult> UpdateMaterial([FromBody] UpdateMaterialDto input)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = input.AccCode }, tran).FirstOrDefault();
                    var strkAccWarehouseID = conn.QueryFirstOrDefault<int>(
                        "SELECT ID FROM STRK_AccWarehouse WHERE AccCode = @AccCode AND Whcode = @WarehouseCode",
                        new { input.AccCode, input.WarehouseCode }, tran);

                    if (strkAccWarehouseID == 0)
                    {
                        tran.Rollback();
                        return Fail("仓库配置不存在");
                    }

                    var exists = conn.QueryFirstOrDefault<int>(
                        "SELECT COUNT(1) FROM STRK_InvList WHERE STRK_AccWarehouseID = @strkAccWarehouseID AND InvCode = @MaterialCode",
                        new { strkAccWarehouseID, input.MaterialCode }, tran);

                    if (exists == 0)
                    {
                        tran.Rollback();
                        return Fail("物料不存在，请先新增");
                    }
                    // 检查现存量
                    var existsqty = conn.QueryFirstOrDefault<int>(
                        $"select COUNT(1) from {dbName}..CurrentStock where  cWhCode=@WarehouseCode and cInvCode =@MaterialCode and iQuantity>=@FreezeNum+@XTFreezeNum and iQuantity>=@ReleaseNum ",
                        new { input.WarehouseCode, input.MaterialCode, input.FreezeNum, input.ReleaseNum, input.XTFreezeNum }, tran);

                    if (existsqty == 0)
                    {
                        var iQuantity = conn.QueryFirstOrDefault<int>(
                       $"select top 1 iQuantity from {dbName}..CurrentStock where  cWhCode=@WarehouseCode and cInvCode =@MaterialCode  ",
                       new { input.WarehouseCode, input.MaterialCode }, tran);
                        tran.Rollback();
                        return Fail($"该现存量不足，现有现存量{iQuantity}");
                    }

                    // 查询旧值
                    var oldRow = conn.QueryFirstOrDefault<dynamic>(
                        @"SELECT  isnull(FrozenQty,0) as FrozenQty, isnull(ReleaseQty,0) as ReleaseQty  FROM STRK_InvList WHERE STRK_AccWarehouseID = @STRK_AccWarehouseID AND InvCode = @InvCode",
                        new { STRK_AccWarehouseID = strkAccWarehouseID, InvCode = input.MaterialCode }, tran);

                    conn.Execute(
                        @"UPDATE STRK_InvList SET FrozenQty = @FrozenQty, ReleaseQty = @ReleaseQty
                          WHERE STRK_AccWarehouseID = @STRK_AccWarehouseID AND InvCode = @InvCode",
                        new
                        {
                            STRK_AccWarehouseID = strkAccWarehouseID,
                            InvCode = input.MaterialCode,
                            FrozenQty = input.FreezeNum,
                            ReleaseQty = input.ReleaseNum
                        }, tran);

                    // ===== 操作日志 =====
                    var user = GetCurrentUser();
                    var logModel = new OperLogModel
                    {
                        AccCode = input.AccCode,
                        WarehouseCode = input.WarehouseCode,
                        MaterialCode = input.MaterialCode,
                        OldFreezeNum = oldRow != null ? (decimal)oldRow.FrozenQty : 0m,
                        OldReleaseNum = oldRow != null ? (decimal)oldRow.ReleaseQty : 0m,
                        NewFreezeNum = input.FreezeNum,
                        //NewReleaseNum = input.ReleaseNum,
                        OperUserCode = user?.UserId ?? "",
                        OperUserName = user?.UserName ?? "",
                        OperType = "修改",
                        OperRemark = "网页操作"
                    };
                    WriteOperLog(conn, tran, logModel);

                    tran.Commit();
                    return Success("物料修改成功");
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    return Fail($"修改失败: {ex.Message+ex.StackTrace}");
                }
            }
            catch (Exception ex)
            {
                return Fail($"系统异常: {ex.Message + ex.StackTrace}");
            }
        }
        /// <summary>
        /// 新增物料冻结释放数据
        /// </summary>
        [HttpPost("AddMaterial")]
        public async Task<IActionResult> AddMaterial([FromBody] AddMaterialDto input)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = input.AccCode }, tran).FirstOrDefault();
                    var strkAccWarehouseID = conn.QueryFirstOrDefault<int>(
                        "SELECT ID FROM STRK_AccWarehouse WHERE AccCode = @AccCode AND Whcode = @WarehouseCode",
                        new { input.AccCode, input.WarehouseCode }, tran);

                    if (strkAccWarehouseID == 0)
                    {
                        tran.Rollback();
                        return Fail("仓库配置不存在");
                    }

                    var exists = conn.QueryFirstOrDefault<int>(
                        "SELECT COUNT(1) FROM STRK_InvList WHERE STRK_AccWarehouseID = @strkAccWarehouseID AND InvCode = @MaterialCode",
                        new { strkAccWarehouseID, input.MaterialCode }, tran);

                    if (exists != 0)
                    {
                        tran.Rollback();
                        return Fail("物料已在，请做修改操作");
                    }




                    // 检查现存量
                    var existsqty = conn.QueryFirstOrDefault<int>(
                        $"select COUNT(1) from {dbName}..CurrentStock where  cWhCode=@WarehouseCode and cInvCode =@MaterialCode and iQuantity>=@FreezeNum+@XTFreezeNum and iQuantity>=@ReleaseNum ",
                        new { input.WarehouseCode, input.MaterialCode, input.FreezeNum, input.ReleaseNum, input.XTFreezeNum }, tran);

                    if (existsqty == 0)
                    {
                        var iQuantity = conn.QueryFirstOrDefault<int>(
                        $"select top 1 iQuantity from {dbName}..CurrentStock where  cWhCode=@WarehouseCode and cInvCode =@MaterialCode  ",
                       new { input.WarehouseCode, input.MaterialCode }, tran);
                        tran.Rollback();
                        return Fail($"该现存量不足，现有现存量{iQuantity}");
                    }

                  
                    // 新增物料记录
                    conn.Execute(@"insert into STRK_InvList (
                               [STRK_AccWarehouseID],[InvCode],[FrozenQty],[ReleaseQty]) 
                               values(@STRK_AccWarehouseID,@InvCode,@FrozenQty,@ReleaseQty)",
                        new
                        {
                            STRK_AccWarehouseID = strkAccWarehouseID,
                            InvCode = input.MaterialCode,
                            FrozenQty = input.FreezeNum,
                            ReleaseQty = input.ReleaseNum
                        }, tran);
                   

                    // ===== 操作日志 =====
                    var user = GetCurrentUser();
                    var logModel = new OperLogModel
                    {
                        AccCode = input.AccCode,
                        WarehouseCode = input.WarehouseCode,
                        MaterialCode = input.MaterialCode,
                        OldFreezeNum = 0,
                        OldReleaseNum = 0,
                        NewFreezeNum = input.FreezeNum,
                        //NewReleaseNum = input.ReleaseNum,
                        OperUserCode = user?.UserId ?? "",
                        OperUserName = user?.UserName ?? "",
                        OperType = "新增",
                        OperRemark = "网页操作"
                    };
                    WriteOperLog(conn, tran, logModel);

                    tran.Commit();
                    return Success("物料新增成功");
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    return Fail($"新增失败: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                return Fail($"系统异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除物料冻结释放数据
        /// </summary>
        [HttpPost("DeleteMaterial")]
        public async Task<IActionResult> DeleteMaterial([FromBody] DeleteMaterialDto input)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    var strkAccWarehouseID = conn.QueryFirstOrDefault<int>(
                        "SELECT ID FROM STRK_AccWarehouse WHERE AccCode = @AccCode AND Whcode = @WarehouseCode",
                        new { input.AccCode, input.WarehouseCode }, tran);

                    if (strkAccWarehouseID == 0)
                    {
                        tran.Rollback();
                        return Fail("仓库配置不存在");
                    }

                    // 查询旧值
                    var oldRow = conn.QueryFirstOrDefault<dynamic>(
                        @"SELECT FrozenQty, ReleaseQty FROM STRK_InvList WHERE STRK_AccWarehouseID = @STRK_AccWarehouseID AND InvCode = @InvCode",
                        new { STRK_AccWarehouseID = strkAccWarehouseID, InvCode = input.MaterialCode }, tran);

                    var affected = conn.Execute(
                        @"DELETE FROM STRK_InvList WHERE STRK_AccWarehouseID = @STRK_AccWarehouseID AND InvCode = @InvCode",
                        new
                        {
                            STRK_AccWarehouseID = strkAccWarehouseID,
                            InvCode = input.MaterialCode
                        }, tran);

                    if (affected == 0)
                    {
                        tran.Rollback();
                        return Fail("物料不存在");
                    }

                    // ===== 操作日志 =====
                    var user = GetCurrentUser();
                    var logModel = new OperLogModel
                    {
                        AccCode = input.AccCode,
                        WarehouseCode = input.WarehouseCode,
                        MaterialCode = input.MaterialCode,
                        //OldFreezeNum = oldRow != null ? (decimal)oldRow.FrozenQty : 0m,
                        //OldReleaseNum = oldRow != null ? (decimal)oldRow.ReleaseQty : 0m,
                        NewFreezeNum = 0m,
                        NewReleaseNum = 0m,
                        OperUserCode = user?.UserId ?? "",
                        OperUserName = user?.UserName ?? "",
                        OperType = "删除",
                        OperRemark = "网页操作"
                    };
                    WriteOperLog(conn, tran, logModel);

                    tran.Commit();
                    return Success("物料删除成功");
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    return Fail($"删除失败: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                return Fail($"系统异常: {ex.Message}");
            }
        }

        [HttpGet("GetMaterialFreezeRelease")]
        public async Task<IActionResult> GetMaterialFreezeRelease(
        [FromQuery] string accCode,
        [FromQuery] string warehouseCode,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string searchKey = null)
        {
            // 1. 入参校验
            if (string.IsNullOrWhiteSpace(accCode))
                return Fail("账套编码不能为空");
            if (string.IsNullOrWhiteSpace(warehouseCode))
                return Fail("仓库编码不能为空！");
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = accCode }).FirstOrDefault();

                // 构建模糊查询条件
                string searchSql = "";
                if (!string.IsNullOrWhiteSpace(searchKey))
                {
                    searchSql = " AND (m.InvCode LIKE @SearchKey OR inv.cInvName LIKE @SearchKey)";
                }

                // 查询总数
                string countSql = $@"
            SELECT COUNT(1)
            FROM [dbo].[STRK_AccWarehouse] w
            LEFT JOIN [dbo].[STRK_InvList] m ON w.Id = m.STRK_AccWarehouseID
            LEFT JOIN {dbName}..Inventory inv ON inv.cInvCode = m.InvCode
            WHERE w.AccCode = @AccCode AND w.Whcode = @WarehouseCode
            AND m.InvCode IS NOT NULL
            {searchSql}";

                int totalCount = conn.ExecuteScalar<int>(countSql, new
                {
                    AccCode = accCode,
                    WarehouseCode = warehouseCode,
                    SearchKey = $"%{searchKey}%"
                });

                // 分页查询
                string pageSql = $@"
            SELECT 
                w.AccCode, w.Whcode as WarehouseCode, cInvName as MaterialName, cInvStd as Spec,
                m.STRK_AccWarehouseID, m.InvCode as MaterialCode, 
                m.XTFrozenQty as XTFrozenQty, m.FrozenQty as FreezeNum, m.ReleaseQty as ReleaseNum
            FROM [dbo].[STRK_AccWarehouse] w
            LEFT JOIN [dbo].[STRK_InvList] m ON w.Id = m.STRK_AccWarehouseID
            LEFT JOIN {dbName}..Inventory inv ON inv.cInvCode = m.InvCode
            WHERE w.AccCode = @AccCode AND w.Whcode = @WarehouseCode
            AND m.InvCode IS NOT NULL
            {searchSql}
            ORDER BY m.InvCode
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var dataList = conn.Query<MaterialFreezeReleaseQueryDto>(
                    pageSql,
                    new
                    {
                        AccCode = accCode,
                        WarehouseCode = warehouseCode,
                        SearchKey = $"%{searchKey}%",
                        Offset = (pageIndex - 1) * pageSize,
                        PageSize = pageSize
                    })?.ToList();

                var resultData = new
                {
                    Total = totalCount,
                    PageIndex = pageIndex,
                    PageSize = pageSize,
                    Rows = dataList ?? new List<MaterialFreezeReleaseQueryDto>()
                };

                return Success(resultData, "查询成功");
            }
            catch (SqlException sqlEx)
            {
                return Fail(sqlEx.Message);
            }
            catch (Exception ex)
            {
                return Fail(ex.Message);
            }
        }

        /// <summary>
        /// 获取指定仓库下冻结释放的存货列表
        /// </summary>
        /// <remarks>
        /// 查询指定仓库下可用存货，支持模糊搜索。
        /// </remarks>
        /// <param name="WhCode">仓库编码</param>
        /// <param name="AccCode">账套编码</param>
        /// <param name="SearchKey">搜索关键字</param>
        /// <returns>存货列表</returns>
        [HttpGet("GetInvList")]
        public async Task<IActionResult> GetInvList([FromQuery, Required] string WarehouseCode, string AccCode, string SearchKey) // 显式指定参数来源+必填校验
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccCode", new {AccCode }).FirstOrDefault();
                var Inventorys = conn.Query($"SELECT cInvCode as code,cInvName as name,cInvStd as spec FROM {dbName}..Inventory where" +
                    $" (cInvCode like'%{SearchKey}%' or cInvName like '%{SearchKey}%') and dEDate  is  null").ToList();
                return Success(Inventorys,"获取存货信息成功" );
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }
        }

        /// <summary>
        /// 上传Excel文件（.xls/.xlsx）并解析数据
        /// </summary>
        /// <remarks>
        /// 支持批量导入物料冻结/释放数据。若有错误（仓库或存货不存在），返回带错误信息的Excel附件，否则提示导入成功。
        /// </remarks>
        /// <param name="file">上传的Excel文件</param>
        /// <param name="accCode">账套编码</param>
        /// <returns>导入结果或错误附件</returns>
        [HttpPost("UploadExcel")]
        public IActionResult UploadExcel(IFormFile file, [FromForm] string accCode)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                conn.Open();
                var tran = conn.BeginTransaction();
                var UserData = GetCurrentUser(); // 从基类获取当前用户

                // 获取账套库名
                var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @accCode", new { accCode }, tran).FirstOrDefault();
                if (string.IsNullOrWhiteSpace(dbName))
                {
                    tran.Rollback();
                    return Fail("账套不存在");
                }

                // 仓库权限校验：获取当前用户部门的可用仓库
                var deptCode = UserData?.DeptCode;
                if (string.IsNullOrEmpty(deptCode))
                {
                    tran.Rollback();
                    return Fail("未分配部门，无法获取仓库权限");
                }
                var permittedWarehouseCodes = conn.Query<string>(
                    @"SELECT WarehouseCode FROM UFSystem..DeptWarehousePermission 
                      WHERE AccCode = @AccCode AND DeptCode = @DeptCode",
                    new { AccCode = accCode, DeptCode = deptCode }, tran).ToList();

                if (permittedWarehouseCodes == null || permittedWarehouseCodes.Count == 0)
                {
                    tran.Rollback();
                    return Fail("当前部门无可用仓库权限");
                }

                // 1. 读取Excel数据
                var excelRawList = _tools.UploadExcel(file);
                var ExcelDatas = JsonConvert.DeserializeObject<List<ExcelDataModel>>(JsonConvert.SerializeObject(excelRawList));

                // 2. 增加错误信息收集
                var errorDict = new Dictionary<int, string>(); // key: 行号, value: 错误信息

                // 3. 处理仓库表
                foreach (var item in ExcelDatas.Select((row, idx) => new { row, idx }))
                {
                    string whCode = item.row.仓库编码;
                    if (string.IsNullOrWhiteSpace(whCode))
                    {
                        continue;
                    }

      

                    if (!conn.Query($"select 1 from {dbName}..Warehouse where cWhCode=@cWhCode ", new { cWhCode = whCode }, tran).Any())
                    {
                        errorDict[item.idx] = AppendError(errorDict.GetValueOrDefault(item.idx), "仓库不存在");
                        continue;
                    }
          
                    if (!conn.Query("select 1 from STRK_AccWarehouse where AccCode=@AccCode and Whcode=@Whcode",
                        new { AccCode = accCode, Whcode = whCode }, tran).Any())
                    {
                        conn.Execute("insert into STRK_AccWarehouse (AccCode,Whcode) values(@AccCode,@Whcode)",
                            new { AccCode = accCode, Whcode = whCode }, tran);
                    }
                }

                // 4. 处理物料表 + 调用基类方法写日志
                foreach (var item in ExcelDatas.Select((row, idx) => new { row, idx }))
                {
                    var whCode = item.row.仓库编码;
                    if (string.IsNullOrWhiteSpace(whCode))
                    {
                        continue;
                    }

                    if (!permittedWarehouseCodes.Contains(whCode))
                    {
                        errorDict[item.idx] = "无仓库权限";
                        continue;
                    }

                    if (!conn.Query($"select 1 from {dbName}..Inventory  where cInvCode =@cInvCode  ", new { cInvCode = item.row.物料编码 }, tran).Any())
                    {
                        errorDict[item.idx] = AppendError(errorDict.GetValueOrDefault(item.idx), "存货不存在");
                        continue;
                    }
                    var WhID = conn.Query<int>(
                        "select id from STRK_AccWarehouse where AccCode=@AccCode and Whcode=@Whcode",
                        new { AccCode = accCode, Whcode = item.row.仓库编码 }, tran).FirstOrDefault();

                    if (WhID == 0)
                    {
                        errorDict[item.idx] = AppendError(errorDict.GetValueOrDefault(item.idx),
                            $"仓库编码【{item.row.仓库编码}】未找到对应的ID");
                        continue;
                    }

                    // 现存量校验
                    var freezeNum = decimal.Parse(item.row.冻结数量);
                    //var releaseNum = decimal.Parse(item.row.释放数量);
                    var releaseNum = 0;

                    var stockEnough = conn.QueryFirstOrDefault<int>(
                        $"select COUNT(1) from {dbName}..CurrentStock where cWhCode=@WarehouseCode and cInvCode=@MaterialCode and iQuantity>=@FreezeNum and iQuantity>=@ReleaseNum",
                        new { WarehouseCode = whCode, MaterialCode = item.row.物料编码, FreezeNum = freezeNum, ReleaseNum = releaseNum }, tran);
                    if (stockEnough == 0)
                    {
                        var iQuantity = conn.QueryFirstOrDefault<decimal?>(
                            $"select top 1 iQuantity from {dbName}..CurrentStock where cWhCode=@WarehouseCode and cInvCode=@MaterialCode",
                            new { WarehouseCode = whCode, MaterialCode = item.row.物料编码 }, tran) ?? 0m;
                        errorDict[item.idx] = AppendError(errorDict.GetValueOrDefault(item.idx),
                            $"现存量不足，当前现存量{iQuantity}");
                        continue;
                    }

                    // 查询旧值
                    var oldRow = conn.QueryFirstOrDefault<dynamic>(
                        @"select FrozenQty, ReleaseQty from STRK_InvList where STRK_AccWarehouseID=@WhID and InvCode=@InvCode",
                        new { WhID, InvCode = item.row.物料编码 }, tran);

                    // 实例化日志实体
                    var logModel = new OperLogModel
                    {
                        AccCode = accCode,
                        WarehouseCode = item.row.仓库编码,
                        MaterialCode = item.row.物料编码,
                        NewFreezeNum = freezeNum,
                        //NewReleaseNum = releaseNum,
                        OperUserCode = UserData.UserId,
                        OperUserName = UserData.UserName
                    };

                    if (oldRow == null)
                    {
                        // 新增物料记录
                        conn.Execute(@"insert into STRK_InvList (
                               [STRK_AccWarehouseID],[InvCode],[FrozenQty],[ReleaseQty]) 
                               values(@WhID,@InvCode,@FrozenQty,@ReleaseQty)",
                            new { WhID, InvCode = item.row.物料编码, FrozenQty = logModel.NewFreezeNum, ReleaseQty = logModel.NewReleaseNum }, tran);

                        // 新增场景：旧值为0
                        logModel.OldFreezeNum = 0m;
                        logModel.OldReleaseNum = 0m;
                        logModel.OperRemark = "Excel导入";
                        logModel.OperType = "新增";
                    }
                    else
                    {
                        // 修改物料记录
                        conn.Execute(@"update STRK_InvList set 
                               FrozenQty=@FrozenQty,ReleaseQty=@ReleaseQty
                               where STRK_AccWarehouseID=@WhID and InvCode=@InvCode",
                            new { WhID, InvCode = item.row.物料编码, FrozenQty = logModel.NewFreezeNum, ReleaseQty = logModel.NewReleaseNum }, tran);

                        // 修改场景：赋值旧值
                        logModel.OldFreezeNum = (decimal)oldRow.FrozenQty;
                        logModel.OldReleaseNum = (decimal)oldRow.ReleaseQty;
                        logModel.OperRemark = "Excel导入";
                        logModel.OperType = "修改";
                    }
                    // 调用基类通用方法写入日志（核心简化点）
                    WriteOperLog(conn, tran, logModel);
                }

                tran.Commit();

                // 5. 写回错误信息到Excel并输出
                if (errorDict.Count == 0)
                {
                    // 没有错误，直接返回成功提示
                    return Success("Excel导入成功，日志已同步记录");
                }
                else
                {
                    var errorList = new string[ExcelDatas.Count];
                    foreach (var kv in errorDict)
                    {
                        errorList[kv.Key] = kv.Value;
                    }
                    // 调用工具类方法写回错误列
                    var outputStream = _tools.WriteExcelWithErrorColumn(file, errorList);

                    outputStream.Position = 0;
                    var outFileName = Path.GetFileNameWithoutExtension(file.FileName) + "_result" + Path.GetExtension(file.FileName);
                    return File(outputStream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", outFileName);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Excel导入失败");
                return Fail(ex.Message);
            }
        }

        private static string AppendError(string existing, string message)
        {
            if (string.IsNullOrEmpty(existing))
            {
                return message;
            }

            return existing + "，" + message;
        }
        /// <summary>
        /// 操作日志查询接口（Dapper实现，分页+条件过滤）
        /// </summary>
        [HttpPost("QueryOperLog")]
        public async Task<IActionResult> QueryOperLog([FromBody] LogQueryDto queryDto)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);

                var sql = @"
                          SELECT *
                          FROM STRK_OperLog
                          WHERE 1=1
                          ";
                var param = new DynamicParameters();

                if (!string.IsNullOrWhiteSpace(queryDto.AccCode))
                {
                    sql += " AND AccCode LIKE @AccCode";
                    param.Add("AccCode", $"%{queryDto.AccCode}%");
                }
                if (!string.IsNullOrWhiteSpace(queryDto.WarehouseCode))
                {
                    sql += " AND WarehouseCode LIKE @WarehouseCode";
                    param.Add("WarehouseCode", $"%{queryDto.WarehouseCode}%");
                }
                if (!string.IsNullOrWhiteSpace(queryDto.MaterialCode))
                {
                    sql += " AND MaterialCode LIKE @MaterialCode";
                    param.Add("MaterialCode", $"%{queryDto.MaterialCode}%");
                }
                if (!string.IsNullOrWhiteSpace(queryDto.OperUser))
                {
                    sql += " AND (OperUserCode LIKE @OperUser OR OperUserName LIKE @OperUser)";
                    param.Add("OperUser", $"%{queryDto.OperUser}%");
                }
                if (!string.IsNullOrWhiteSpace(queryDto.OperType))
                {
                    sql += " AND OperType = @OperType";
                    param.Add("OperType", queryDto.OperType);
                }
                if (queryDto.StartTime.HasValue)
                {
                    sql += " AND OperTime >= @StartTime";
                    param.Add("StartTime", queryDto.StartTime.Value);
                }
                if (queryDto.EndTime.HasValue)
                {
                    sql += " AND OperTime <= @EndTime";
                    param.Add("EndTime", queryDto.EndTime.Value);
                }

                // 查询总数
                var countSql = "SELECT COUNT(1) FROM STRK_OperLog WHERE 1=1" + sql.Substring(sql.IndexOf("AND", StringComparison.Ordinal) >= 0 ? sql.IndexOf("AND", StringComparison.Ordinal) : sql.Length);
                var total = await conn.ExecuteScalarAsync<long>(countSql, param);

                // 分页查询
                sql += " ORDER BY LogID DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                param.Add("Offset", (queryDto.PageNum - 1) * queryDto.PageSize);
                param.Add("PageSize", queryDto.PageSize);

                var rows = (await conn.QueryAsync<OperLogModel>(sql, param)).ToList();

                return Success(new
                {
                    Total = total,
                    Rows = rows
                }, "操作日志查询成功");
            }
            catch (SqlException sqlEx)
            {
                return Fail($"数据库异常：{sqlEx.Message}");
            }
            catch (Exception ex)
            {
                return Fail($"系统异常：{ex.Message}");
            }
        }
    }
}