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
    /// 权限配置
    /// </summary>
    [ApiController]
    [Route("api/[controller]")] // 统一添加api前缀，规范接口路由
    [Produces("application/json")] // 明确返回JSON格式
    //[Authorize] //是否启用认证
    public class PowerConfigController : BaseApiController
    {
        private readonly ILogger<PowerConfigController> _logger;
        private readonly string _baseU8ConnectionString; // 预加载基础连接字符串，避免重复解析
        private readonly Tools _tools; // 预加载基础连接字符串，避免重复解析
        private readonly IConfiguration _configuration;

        /// <summary>
        /// 构造函数依赖注入
        /// </summary>
        /// <param name="logger">日志服务</param>
        /// <param name="configuration">配置服务</param>
        public PowerConfigController(ILogger<PowerConfigController> logger,IConfiguration configuration,Tools tools) : base(configuration) // 关键：调用基类构造函数传递IConfiguration
        {
            _tools = tools;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger)); // 空值校验
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            // 预解析基础连接字符串，避免重复调用ToString()和Replace()
            _baseU8ConnectionString = _configuration["ConfigValues:U8ConStr"]
                ?? throw new InvalidOperationException("未配置U8数据库连接字符串（ConfigValues:U8ConStr）");
            _baseU8ConnectionString = _baseU8ConnectionString.Replace("DBName", "UFSystem");
        }

        [AllowAnonymous] // 允许未认证用户访问
        [HttpGet("GetDepartments")]
        public async Task<IActionResult> GetDepartments(string AccCode)
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_configuration["ConfigValues:U8ConStr"].ToString().Replace("DBName", "UFSystem"));
                var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = AccCode }).FirstOrDefault();
                var Data = conn.Query($"select cDepCode,cDepName from {dbName}..Department where isnull(dDepEndDate,'')='' and" +
                    "  cDepName not like '%停用%'").ToArray();
                return Success(Data,"获取部门信息成功");
            }
            catch (Exception ex)
            {
                _logger.LogInformation("获取部门数据err：" + ex.Message + ex.StackTrace);
                return Fail( "获取部门数据err" + ex.Message + ex.StackTrace);

            }
        }

        /// <summary>
        /// 获取指定账套对应的仓库列表
        /// </summary>
        /// <remarks>
        /// 查询指定账套下未配置的仓库列表，用于新增仓库配置。
        /// </remarks>
        /// <param name="AccCode">账套编码</param>
        /// <returns>仓库列表</returns>
        [HttpGet("GetWarehouse")] 
        public async Task<IActionResult> GetWarehouse([FromQuery, Required] string AccCode) // 显式指定参数来源+必填校验
        {
            try
            {
                using IDbConnection conn = new SqlConnection(_baseU8ConnectionString);
                var dbName =  conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccID", new { AccID = AccCode }).FirstOrDefault();
                var warehouses =  conn.Query(@$"SELECT cWhCode as warehouseCode,cWhName as warehouseName 
                                                  FROM {dbName}..[Warehouse] ", new {  AccCode }).ToList();
                return Success(warehouses, "获取仓库信息成功");
            }
            catch (SqlException ex)
            {
                return Fail(ex.Message);
            }           
        }
        [HttpPost("SaveDeptWarehousePermission")]
        public async Task<IActionResult> SaveDeptWarehousePermission([FromBody] DeptWarehousePermissionDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.AccCode) ||
                string.IsNullOrWhiteSpace(dto.DeptCode) ||
                dto.WarehouseCodes.Count == 0)
                return BadRequest("账套/部门/仓库不能为空");

            try
            {
                using var conn = new SqlConnection(_configuration["ConfigValues:U8ConStr"]
                    .ToString().Replace("DBName", "UFSystem"));
                await conn.OpenAsync();
                using var tran = conn.BeginTransaction();

                const string deleteSql = @"DELETE FROM UFSystem..DeptWarehousePermission
                                   WHERE AccCode = @AccCode AND DeptCode = @DeptCode";

                const string insertSql = @"INSERT INTO UFSystem..DeptWarehousePermission
            (AccCode, DeptCode, WarehouseCode, Remark, UpdatedBy, UpdatedAt)
            VALUES (@AccCode, @DeptCode, @WarehouseCode, @Remark, @UpdatedBy, GETDATE())";

                await conn.ExecuteAsync(deleteSql, new { dto.AccCode, dto.DeptCode }, tran);

                var rows = await conn.ExecuteAsync(insertSql,
                    dto.WarehouseCodes.Select(w => new {
                        AccCode = dto.AccCode,
                        DeptCode = dto.DeptCode,
                        WarehouseCode = w,
                        Remark = dto.Remark,
                        UpdatedBy = dto.UpdatedBy ?? "system"
                    }), tran);

                tran.Commit();
                return Ok(new { success = true, message = $"保存成功，记录数 {rows}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存部门仓库权限失败");
                return StatusCode(500, new { success = false, message = "保存失败：" + ex.Message });
            }
        }
        [HttpPost("UpdateDeptWarehousePermission")]
        public async Task<IActionResult> UpdateDeptWarehousePermission([FromBody] DeptWarehousePermissionDto dto)
        {
            // 这里沿用 Save 的逻辑（先删后插），如需更细粒度更新可自行调整
            return await SaveDeptWarehousePermission(dto);
        }


        [HttpGet("GetDeptConfiguredWarehouses")]
        public async Task<IActionResult> GetDeptConfiguredWarehouses(string AccCode, string DeptCode)
        {
            if (string.IsNullOrWhiteSpace(AccCode) || string.IsNullOrWhiteSpace(DeptCode))
                return BadRequest("AccCode/DeptCode 不能为空");

            const string sql = @"
        SELECT WarehouseCode
        FROM UFSystem..DeptWarehousePermission
        WHERE AccCode = @AccCode AND DeptCode = @DeptCode
        ORDER BY WarehouseCode";

            try
            {
                using var conn = new SqlConnection(_configuration["ConfigValues:U8ConStr"]
                    .ToString().Replace("DBName", "UFSystem"));
                var data = (await conn.QueryAsync<string>(sql, new { AccCode, DeptCode })).ToList();
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取部门权限失败 AccCode={AccCode}, DeptCode={DeptCode}", AccCode, DeptCode);
                return StatusCode(500, new { success = false, message = "获取失败：" + ex.Message });
            }
        }


    }
}