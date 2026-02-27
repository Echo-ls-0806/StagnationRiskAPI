using Microsoft.AspNetCore.Mvc;
using StagnationRiskAPI.Helpers;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Dapper;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System;
using System.Threading.Tasks;
using StagnationRiskAPI.Models;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using Newtonsoft.Json;
using System.Security.Claims;
using System.IO;
using Microsoft.AspNetCore.Http;
using System.Linq;

namespace StagnationRiskAPI.Controllers
{
    /// <summary>
    /// 权限配置
    /// </summary>
    [ApiController]
    [Route("api/[controller]")] // 统一添加api前缀，规范接口路由
    [Produces("application/json")] // 明确返回JSON格式
    //[Authorize] //是否启用认证
    public class DzReportController : BaseApiController
    {
        private readonly ILogger<DzReportController> _logger;
        private readonly string _baseU8ConnectionString; // 预加载基础连接字符串，避免重复解析
        private readonly Tools _tools; // 预加载基础连接字符串，避免重复解析
        private readonly IConfiguration _configuration;

        /// <summary>
        /// 构造函数依赖注入
        /// </summary>
        /// <param name="logger">日志服务</param>
        /// <param name="configuration">配置服务</param>
        public DzReportController(ILogger<DzReportController> logger,IConfiguration configuration,Tools tools) : base(configuration) // 关键：调用基类构造函数传递IConfiguration
        {
            _tools = tools;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger)); // 空值校验
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            // 预解析基础连接字符串，避免重复调用ToString()和Replace()
            _baseU8ConnectionString = _configuration["ConfigValues:U8ConStr"]
                ?? throw new InvalidOperationException("未配置U8数据库连接字符串（ConfigValues:U8ConStr）");
            _baseU8ConnectionString = _baseU8ConnectionString.Replace("DBName", "UFSystem");
        }

        [AllowAnonymous]
        [HttpGet("InventoryAgeReport")]
        public async Task<IActionResult> GetInventoryAgeReport([FromQuery] string? accCode = null,
            [FromQuery] string? warehouseCode = null,
            [FromQuery] string? materialCode = null)
        {
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                var sql = @"SET NOCOUNT ON;
DECLARE @AccCode nvarchar(10),
        @datenow nvarchar(20),
        @cDatabase nvarchar(50),
        @table nvarchar(120),
        @sql nvarchar(max);

SET @datenow = CONVERT(nvarchar(20), GETDATE(), 120);

CREATE TABLE #AllAccData (
    账套号 nvarchar(10),
    仓库编码 nvarchar(30),
    仓库名称 nvarchar(100),
    存货编码 nvarchar(30),
    存货名称 nvarchar(100),
    呆滞数量 decimal(18,4),
    冻结数量 decimal(18,4),
    释放数量 decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM STRK_AccSet;

WHILE @AccCode IS NOT NULL
BEGIN
    SELECT @cDatabase = cDatabase 
    FROM UA_AccountDatabase 
    WHERE cAcc_Id = @AccCode;

    IF @cDatabase IS NOT NULL
    BEGIN
        SET @table = N'InvAge_' + @AccCode;

        SET @sql = N'
		    DECLARE 
@InvCodeList NVARCHAR(MAX),  -- 存储拼接后的存货编码列表（多值）
@FilterCondition NVARCHAR(MAX) -- 存储最终的筛选条件字符串
-- 替换STRING_AGG：用FOR XML PATH拼接双单引号包裹的存货编码（适配低版本）
SELECT @InvCodeList = STUFF(
    (
        SELECT '','''''' + InvCode + '''''''' 
        FROM STRK_InvList
        WHERE InvCode IS NOT NULL AND InvCode <> ''''  
        FOR XML PATH(''''), TYPE
    ).value(''.'', ''NVARCHAR(MAX)''),
    1, 1, ''''  -- 去掉开头多余的逗号
);

SET @FilterCondition = N''i.cinvcode IN ('' + @InvCodeList + N'')'';

            DECLARE @p8 nvarchar(120) = N''' + @table + N''';
            EXEC ' + QUOTENAME(@cDatabase) + N'..ST_InventoryAge_u2 
                ''' + @datenow + N''',
                ''2016-07-01 00:00:00'',
                @FilterCondition, null, 1, 1, 1, 
                @p8 OUTPUT, 0, 0, 0;

            INSERT INTO #AllAccData (
                账套号, 仓库编码, 仓库名称, 存货编码, 存货名称, 呆滞数量, 冻结数量, 释放数量
            )
            SELECT 
                ''' + @AccCode + N''' AS 账套号,
                a.cWhCode AS 仓库编码,
                a.cWhName AS 仓库名称,
                a.cInvCode AS 存货编码,
                a.cInvName AS 存货名称,
                SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END) AS 呆滞数量,
                dzch.FrozenQty AS 冻结数量,
                dzch.ReleaseQty AS 释放数量
            FROM tempdb..' + QUOTENAME(@table) + N' a
            JOIN STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode
            JOIN STRK_AccSet b ON b1.AccCode = b.AccCode
            JOIN STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
            WHERE b.AccCode = ''' + @AccCode + N'''
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty;
        ';
		print @sql
        EXEC sp_executesql @sql;
    END

    SELECT @AccCode = MIN(AccCode) FROM STRK_AccSet WHERE AccCode > @AccCode;
END

SELECT 账套号 AS AccCode,
       仓库编码 AS WarehouseCode,
       仓库名称 AS WarehouseName,
       存货编码 AS MaterialCode,
       存货名称 AS MaterialName,
       isnull(呆滞数量,0)-isnull(需求量,0) AS StagnantQty,
       冻结数量 AS FrozenQty,
       释放数量 AS ReleaseQty
FROM #AllAccData
left join [_lrpreport] lrp on #AllAccData.仓库名称=lrp.仓库名称 
and #AllAccData.存货编码=lrp.存货编码;

DROP TABLE #AllAccData;";

                var reportData = (await conn.QueryAsync<InventoryStagnantReportItem>(sql)).ToList();
                if (!string.IsNullOrWhiteSpace(accCode))
                    reportData = reportData.Where(item => item.AccCode.Contains(accCode, StringComparison.OrdinalIgnoreCase)).ToList();
                if (!string.IsNullOrWhiteSpace(warehouseCode))
                    reportData = reportData.Where(item => item.WarehouseCode.Contains(warehouseCode, StringComparison.OrdinalIgnoreCase)).ToList();
                if (!string.IsNullOrWhiteSpace(materialCode))
                    reportData = reportData.Where(item => item.MaterialCode.Contains(materialCode, StringComparison.OrdinalIgnoreCase)).ToList();
                return Success(reportData, "获取呆滞数据成功");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取呆滞数据失败");
                return Fail("获取呆滞数据失败：" + ex.Message);
            }
        }
    }
}