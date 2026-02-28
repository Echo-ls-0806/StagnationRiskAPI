using Dapper;
using ICSharpCode.SharpZipLib.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StagnationRiskAPI.Helpers;
using StagnationRiskAPI.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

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
        public DzReportControllerbak(ILogger<DzReportController> logger, IConfiguration configuration, Tools tools) : base(configuration) // 关键：调用基类构造函数传递IConfiguration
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
            string sql = "";
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @accCode", new { accCode }).FirstOrDefault();
                string p8 = "InvAge_" + Guid.NewGuid().ToString("N");

                string strFilter = "1=1 ";
                if (!string.IsNullOrWhiteSpace(warehouseCode))
                    strFilter += $" and (W.cWhCode like''%{warehouseCode}%'' or W.cWhName like''%{warehouseCode}%'')";
                if (!string.IsNullOrWhiteSpace(materialCode))
                    strFilter += $" and (I.cInvCode like''%{materialCode}%'' or I.cInvName like''%{materialCode}%'')";

                await conn.OpenAsync();
                sql = $@"           
            DECLARE 
			@DateNow nvarchar(10)=CONVERT(nvarchar(20), GETDATE(), 120),
			@p8 nvarchar(100)='{p8}';          
		    EXEC {dbName}..ST_InventoryAge_u2 
                @DateNow,
                '2016-07-01 00:00:00',
                '{strFilter}', null, 1, 1, 1, 
                @p8 OUTPUT, 0, 0, 0;
INSERT INTO tempdb..{p8}
(
    cWhCode,   -- 仓库编码
    cWhName,   -- 仓库名称
    cInvCode,  -- 存货编码
    cInvName,  -- 存货名称
    iAge,       -- 库存账龄
	cbatchia,dDate,cCode
)
SELECT 
    TransVouch.cIWhCode AS cWhCode,
    ISNULL(IWh.cWhName, '') AS cWhName,  -- 关联出库仓库名称
    inv.cInvCode AS cInvCode,
    inv.cInvName AS cInvName,
    0  ,'','',''
FROM {dbName}..TransVouchs 
LEFT JOIN {dbName}..TransVouch ON TransVouch.ID = TransVouchs.ID
LEFT JOIN {dbName}..Inventory inv ON inv.cInvCode = TransVouchs.cInvCode
-- 关联出库仓库表，获取仓库名称
LEFT JOIN {dbName}..Warehouse WWh ON WWh.cWhCode = TransVouch.cOWhCode
-- 关联入库仓库表（仅用于关联，不影响核心逻辑）
LEFT JOIN {dbName}..Warehouse IWh ON IWh.cWhCode = TransVouch.cIWhCode
WHERE dnmaketime > '2026-03-01' 
  AND dnverifytime IS NOT NULL
  -- 条件1：cOWhCode + cInvCode 组合存在于目标表
  AND EXISTS (
      SELECT 1 
      FROM tempdb..{p8} a
      WHERE a.cWhCode = TransVouch.cOWhCode 
        AND a.cInvCode = TransVouchs.cInvCode
  )
  -- 条件2：cIWhCode + cInvCode 组合不存在于目标表
  AND NOT EXISTS (
      SELECT 1 
      FROM tempdb..{p8} a
      WHERE a.cWhCode = TransVouch.cIWhCode 
        AND a.cInvCode = TransVouchs.cInvCode
  )
GROUP BY TransVouch.cIWhCode, IWh.cWhName, inv.cInvCode, inv.cInvName;

            SELECT 
                '{accCode}' AS accCode,
                a.cWhCode AS warehouseCode,
                a.cWhName AS warehouseName,
                a.cInvCode AS materialCode,
                a.cInvName AS materialName,
                SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END)--呆滞数量
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				-IIF(isnull(cOWhCode,'')= cWhCode , isnull(dbd.dbqty,0), 0)
				+isnull(ReleaseQty,0)  AS stagnantQty,
                isnull(dzch.FrozenQty,0) as frozenQty,			
				CASE 
				when (ISNULL(cOWhCode,'') = cWhCode AND ISNULL(dnverifytime,'') = '') 
				 OR (ISNULL(cIWhCode,'') = cWhCode AND ISNULL(dnverifytime,'') != '') 
				 THEN ISNULL(dbd.dbqty, 0)
				 ELSE 0 END AS XTfrozenQty,
                dzch.ReleaseQty AS releaseQty,
                isnull(需求量,0) AS xqQty
                into #linkTable
            FROM tempdb..{p8} a
            LEFT JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode='{accCode}'
            LEFT JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
            LEFT JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
			LEFT JOIN {dbName}..[_lrpreport] lrp on a.cWhName=lrp.仓库名称 and a.cInvCode=lrp.存货编码
			LEFT JOIN (select dnverifytime,sum(iTVQuantity)as dbqty ,cInvCode,cOWhCode,cIWhCode  from 
			{dbName}..TransVouchs left join {dbName}..TransVouch on TransVouch.ID=TransVouchs.ID
			where  dnmaketime>'2026-03-01'--dnverifytime is  null and
			group by cInvCode ,cOWhCode,cIWhCode,dnverifytime ) dbd on dbd.cInvCode=a.cInvCode and 
			(a.cWhCode = dbd.cOWhCode or a.cWhCode = dbd.cIWhCode)
            where b1.WhCode is not null
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量,dbd.dbqty,dnverifytime,cOWhCode,cIWhCode
            having SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END)--呆滞数量
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				-IIF(isnull(cOWhCode,'')= cWhCode , isnull(dbd.dbqty,0), 0)
				+isnull(ReleaseQty,0)>0 or 
				(isnull(dzch.FrozenQty,0)+			
				CASE 
				when (ISNULL(cOWhCode,'') = cWhCode AND ISNULL(dnverifytime,'') = '') 
				 OR (ISNULL(cIWhCode,'') = cWhCode AND ISNULL(dnverifytime,'') != '') 
				 THEN ISNULL(dbd.dbqty, 0)
				 ELSE 0 END )!=0


				 select * into #outBill from(
				 select cWhCode,cInvCode,sum(iQuantity) as iQuantity from {dbName}..rdrecords11 rds     --材料出库
				 left join {dbName}..rdrecord11 rd on rds.ID=rd.ID
				 where dVeriDate is not null and dVeriDate>=''  
				 group by cWhCode,cInvCode 
				 union all
				 select cWhCode,cInvCode,sum(iQuantity) as iQuantity from {dbName}..rdrecords32  rds    --销售出库
				 left join {dbName}..rdrecord32 rd on rds.ID=rd.ID
				 where dVeriDate is not null and dVeriDate>=''  
				 group by cWhCode,cInvCode
				 union all
				 select cWhCode,cInvCode,sum(iQuantity) as iQuantity  from {dbName}..rdrecords09  rds    --销售出库
				 left join {dbName}..rdrecord09 rd on rds.ID=rd.ID
				 where dVeriDate is not null and dVeriDate>=''  
				 group by cWhCode,cInvCode) as t
				 select  accCode, warehouseCode,warehouseName,materialCode,materialName,stagnantQty,
				 iif(XTfrozenQty-iQuantity>0,iif(frozenQty-XTfrozenQty-iQuantity,0),0) as frozenQty,
				 iif(XTfrozenQty-iQuantity>0,XTfrozenQty-iQuantity,0) as XTfrozenQty
				 ,releaseQty,xqQty from #linkTable left join #outBill on warehouseCode=cWhCode and materialCode=cInvCode";
                _logger.LogError(sql, "获取呆滞数据失败");

                var reportData = (await conn.QueryAsync<InventoryStagnantReportItem>(sql,
            commandTimeout: 90)).ToList();

                return Success(reportData, "获取呆滞数据成功");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取呆滞数据失败");
                return Fail("获取呆滞数据失败：" + ex.Message + sql);
            }
        }

        [AllowAnonymous]
        [HttpPost("DzData")]
        public async Task<IActionResult> DzData(List<string>[] InvCodes)
        {
            string sql = "";
            try
            {
                string Quote(string value)
                {
                    return "N''''" + value.Replace("'", "''''") + "''''";
                }
                bool IsBlank(string value)
                {
                    return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
                }
                string pairFilter = "";
                // Flatten incoming array of lists into individual codes, trim and remove empties/distinct
                var flattenedCodes = (InvCodes ?? Array.Empty<List<string>>())
                    .SelectMany(list => list ?? Enumerable.Empty<string>())
                    .Select(s => s?.Trim())
                    .Where(s => !IsBlank(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var invListSingleWh = string.Join(",", flattenedCodes.Select(c => Quote(c)).ToArray());
                if (!IsBlank(invListSingleWh))
                {
                    pairFilter = " (i.cInvCode IN (" + invListSingleWh + "))";
                }
                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                var sqlTemplate = @"SET NOCOUNT ON;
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
    系统冻结数量 decimal(18,4),
    释放数量 decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet;

WHILE @AccCode IS NOT NULL
BEGIN
    SELECT @cDatabase = cDatabase 
    FROM UFSystem..UA_AccountDatabase 
    WHERE cAcc_Id = @AccCode;

    IF @cDatabase IS NOT NULL
    BEGIN
        SET @table = N'InvAge_' + @AccCode + REPLACE(CONVERT(nvarchar(36), newid()), '-', '');

        SET @sql = N'
            DECLARE @p8 nvarchar(120) = N'''+ @table + N''';
            EXEC ' + QUOTENAME(@cDatabase) + N'..ST_InventoryAge_u2 
                ''' + @datenow + N''',
                ''2014-01-01 00:00:00'',
                ''__PAIRFILTER__'',null, 1, 1, 1, 
                @p8 OUTPUT, 0, 0, 0;
            INSERT INTO #AllAccData (
                账套号, 仓库编码, 仓库名称, 存货编码, 存货名称, 呆滞数量, 冻结数量,系统冻结数量, 释放数量
            )
            SELECT 
                ''' + @AccCode + N''' AS 账套号,
                a.cWhCode AS 仓库编码,
                a.cWhName AS 仓库名称,
                a.cInvCode AS 存货编码,
                a.cInvName AS 存货名称,
                 SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END)--呆滞数量
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				-IIF(isnull(cOWhCode,'''')= cWhCode , isnull(dbd.dbqty,0), 0)
				+isnull(ReleaseQty,0) AS 呆滞数量,
                dzch.FrozenQty AS 冻结数量,
                CASE 
				when (ISNULL(cOWhCode,'''') = cWhCode AND ISNULL(dnverifytime,'''') = '''') 
				 OR (ISNULL(cIWhCode,'''') = cWhCode AND ISNULL(dnverifytime,'''') != '''') 
				 THEN ISNULL(dbd.dbqty, 0)
				 ELSE 0 END AS 系统冻结数量,
                dzch.ReleaseQty AS 释放数量
            FROM tempdb..' + QUOTENAME(@table) + N' a
            left JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode = ''' + @AccCode + N'''
            left JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
            left JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
            left join ' + QUOTENAME(@cDatabase) + N'..[_lrpreport] lrp on a.cWhName=lrp.仓库名称  and a.cInvCode=lrp.存货编码
LEFT JOIN (select dnverifytime,sum(iTVQuantity)as dbqty ,cInvCode,cOWhCode,cIWhCode  from 
			' + QUOTENAME(@cDatabase) + N'..TransVouchs left join ' + QUOTENAME(@cDatabase) + N'..TransVouch on TransVouch.ID=TransVouchs.ID
			where  dnmaketime>''2026-03-01''--dnverifytime is  null and
			group by cInvCode ,cOWhCode,cIWhCode,dnverifytime ) dbd on dbd.cInvCode=a.cInvCode and 
			(a.cWhCode = dbd.cOWhCode or a.cWhCode = dbd.cIWhCode)
            where b1.WhCode is not null and b.AccCode = ''' + @AccCode + N'''
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量,dbd.dbqty,dnverifytime,cOWhCode,cIWhCode
            having SUM(CASE WHEN a.iAge > ISNULL(b.stagnant_day, 0) THEN a.iQtty ELSE 0 END)--呆滞数量
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				-IIF(isnull(cOWhCode,'''')= cWhCode , isnull(dbd.dbqty,0), 0)
				+isnull(ReleaseQty,0)>0 or 
				(isnull(dzch.FrozenQty,0)+			
				CASE 
				when (ISNULL(cOWhCode,'''') = cWhCode AND ISNULL(dnverifytime,'''') = '''') 
				 OR (ISNULL(cIWhCode,'''') = cWhCode AND ISNULL(dnverifytime,'''') != '''') 
				 THEN ISNULL(dbd.dbqty, 0)
				 ELSE 0 END )!=0'
				 print @sql
        EXEC sp_executesql @sql;
    END

    SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet WHERE AccCode > @AccCode;
END

SELECT 账套号 ,
       仓库编码 ,
       仓库名称 ,
       存货编码 ,
       存货名称,
       isnull(呆滞数量,0) 呆滞数量,
       冻结数量 ,
       系统冻结数量 ,
       释放数量 
FROM #AllAccData
where isnull(呆滞数量,0)>0
DROP TABLE #AllAccData;";

                _logger.LogError(sql, "获取呆滞数据Sql");
                sql = sqlTemplate.Replace("__PAIRFILTER__", pairFilter);
                var reportData = (await conn.QueryAsync(sql,
                         commandTimeout: 90)).ToList(); 
                return Success(reportData, "获取呆滞数据成功");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex + JsonConvert.SerializeObject(InvCodes), "获取呆滞数据失败");
                return Fail("获取呆滞数据失败：" + ex.Message);
            }
        }
        public class AdjustFrozenRequest
        {
            public string AccCode { get; set; }
            public string CInvCode { get; set; }
            public decimal Quantity { get; set; }
            public string WarehouseCode { get; set; }
        }
        [AllowAnonymous]
        [HttpPost("AdjustFrozenBatch")]
        public async Task<IActionResult> AdjustFrozenBatch([FromBody] List<AdjustFrozenRequest> reqs)
        {
            if (reqs == null || reqs.Count == 0) return Fail("请求参数不能为空");
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var sql = @"
UPDATE inv
SET inv.XTfrozenQty = CASE 
                         WHEN ISNULL(inv.XTfrozenQty, 0) >= @iquantity THEN ISNULL(inv.XTfrozenQty, 0) - @iquantity
                         ELSE 0 END,
    inv.FrozenQty = CASE 
                        WHEN ISNULL(inv.XTfrozenQty, 0) >= @iquantity THEN ISNULL(inv.FrozenQty, 0)
                        ELSE CASE WHEN ISNULL(inv.FrozenQty,0) - (@iquantity - ISNULL(inv.XTfrozenQty,0)) < 0 THEN 0 ELSE ISNULL(inv.FrozenQty,0) - (@iquantity - ISNULL(inv.XTfrozenQty,0)) END
                    END
FROM UFSystem..STRK_InvList inv
LEFT JOIN UFSystem..STRK_AccWarehouse wh ON inv.STRK_AccWarehouseID = wh.ID
WHERE wh.AccCode = @AccCode
  AND inv.InvCode = @cinvcode
  AND wh.Whcode = @cwhcode;";

                        long totalAffected = 0;
                        foreach (var req in reqs)
                        {
                            if (req == null) continue;
                            var parameters = new { AccCode = req.AccCode, cinvcode = req.CInvCode, iquantity = req.Quantity, cwhcode = req.WarehouseCode };
                            var affected = await conn.ExecuteAsync(sql, parameters, tran);
                            totalAffected += affected;
                        }
                       tran.Commit();
                       return Success("", $"批量调整冻结数量成功，影响行数：{totalAffected}");
                    }
                    catch (Exception exInner)
                    {
                        tran.Rollback();
                        _logger.LogError(exInner, "批量调整冻结数量失败（已回滚）");
                        return Fail("批量调整冻结数量失败：" + exInner.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量调整冻结数量失败");
                return Fail("批量调整冻结数量失败：" + ex.Message);
            }
        }



        [AllowAnonymous]
        [HttpPost("unAdjustFrozenBatch")]
        public async Task<IActionResult> unAdjustFrozenBatch([FromBody] List<AdjustFrozenRequest> reqs)
        {
            if (reqs == null || reqs.Count == 0) return Fail("请求参数不能为空");
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var sql = @"
                        UPDATE inv
                        SET inv.XTfrozenQty =isnull(inv.XTfrozenQty,0)+ @iquantity
                        FROM UFSystem..STRK_InvList inv
                        LEFT JOIN UFSystem..STRK_AccWarehouse wh ON inv.STRK_AccWarehouseID = wh.ID
                        WHERE wh.AccCode = @AccCode
                          AND inv.InvCode = @cinvcode
                          AND wh.Whcode = @cwhcode;";
                        long totalAffected = 0;
                        foreach (var req in reqs)
                        {
                            if (req == null) continue;
                            var parameters = new { AccCode = req.AccCode, cinvcode = req.CInvCode, iquantity = req.Quantity, cwhcode = req.WarehouseCode };
                            var affected = await conn.ExecuteAsync(sql, parameters, tran);
                            totalAffected += affected;
                        }
                        tran.Commit();
                        return Success("", $"批量调整冻结数量成功，影响行数：{totalAffected}");
                    }
                    catch (Exception exInner)
                    {
                        tran.Rollback();
                        _logger.LogError(exInner, "批量调整冻结数量失败（已回滚）");
                        return Fail("批量调整冻结数量失败：" + exInner.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量调整冻结数量失败");
                return Fail("批量调整冻结数量失败：" + ex.Message);
            }
        }
    }
}
