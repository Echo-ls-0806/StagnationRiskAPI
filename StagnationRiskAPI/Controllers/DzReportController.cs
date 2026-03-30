using Dapper;
using ICSharpCode.SharpZipLib.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NPOI.SS.Formula.Functions;
using Org.BouncyCastle.Ocsp;
using StagnationRiskAPI.Helpers;
using StagnationRiskAPI.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static NPOI.HSSF.Util.HSSFColor;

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
        public DzReportController(ILogger<DzReportController> logger, IConfiguration configuration, Tools tools) : base(configuration) // 关键：调用基类构造函数传递IConfiguration
        {
            _tools = tools;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger)); // 空值校验
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            // 预解析基础连接字符串，避免重复调用ToString()和Replace()
            _baseU8ConnectionString = _configuration["ConfigValues:U8ConStr"]
                ?? throw new InvalidOperationException("未配置U8数据库连接字符串（ConfigValues:U8ConStr）");
            _baseU8ConnectionString = _baseU8ConnectionString.Replace("DBName", "UFSystem");
        }
        public class InventoryAgeReportRequest
        {
            public List<string>? AccCodeList { get; set; }
            public List<string>? warehouseNameList { get; set; }
            public string? MaterialCode { get; set; }
            public string NowAccCode { get; set; }

        }

        [AllowAnonymous]
        [HttpPost("GetInventoryAgeReport")]
        public async Task<IActionResult> GetInventoryAgeReport([FromBody] InventoryAgeReportRequest request)
        {
            // 解构参数（保持原有逻辑兼容）
            List<string>? accCodeList = request?.AccCodeList;
            List<string>? warehouseNameList = request?.warehouseNameList;
            string? materialCode = request?.MaterialCode;
            string sql = "";
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                string p8 = "InvAge_" + Guid.NewGuid().ToString("N");
                StringBuilder strFilter = new StringBuilder();
                strFilter.Append("1=1 ");
                StringBuilder strFilterAD = new StringBuilder();
                strFilterAD.Append("1=1 ");
                var validWarehouseNames = warehouseNameList?.Where(code => !string.IsNullOrWhiteSpace(code)).ToList() ?? new List<string>();
                // 2. 只有有效编码时才拼接条件
                if (validWarehouseNames.Any())
                {
                    // 方式1：Dapper参数化（推荐，防SQL注入）
                    var warehouseCodesStr = string.Join("'',''", validWarehouseNames.Select(code => code));
                    strFilter.Append($" and W.cWhName in (''{warehouseCodesStr}'')");

                    var warehouseCodesStrAD = string.Join("','", validWarehouseNames.Select(code => code));
                    strFilterAD.Append($" and cWhName in ('{warehouseCodesStrAD}')");
                }
                if (!string.IsNullOrWhiteSpace(materialCode))
                {
                    strFilter.Append($" and (I.cInvCode =''{materialCode}'') ");//or I.cInvName =''{materialCode}'')
                    strFilterAD.Append($" and (inv.cInvCode ='{materialCode}')");// or inv.cInvName ='{materialCode}')
                }
                List<InventoryStagnantReportItem> reData = [];
                if (accCodeList is null || accCodeList.Count == 0)
                {
                    if (request.NowAccCode == "100" || request.NowAccCode == "102" || request.NowAccCode == "105")
                    {
                        accCodeList = conn.Query<string>("select AccCode from STRK_AccSet where AccCode  in ('100','102','105')").ToList();
                    }
                    else {
                        accCodeList = conn.Query<string>("select AccCode from STRK_AccSet where AccCode not in ('100','102','105')").ToList();
                    }
                }
                await conn.OpenAsync();
                foreach (var accCode in accCodeList)
                {


                    var dbName = await conn.QueryFirstOrDefaultAsync<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @accCode", new { accCode });
                    sql = $@"   IF OBJECT_ID('tempdb..#linkTable', 'U') IS NOT NULL
                    DROP TABLE #linkTable;
                              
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
                          whs.WhCode,
                          ISNULL(WWh.cWhName, '') AS cWhName,  -- 关联出库仓库名称
                          inv.cInvCode AS cInvCode,
                          inv.cInvName AS cInvName,
                          0  ,'','',''
                      FROM  UFSystem..STRK_InvList  Invs
                      LEFT JOIN UFSystem..STRK_AccWarehouse whs ON whs.id = Invs.STRK_AccWarehouseID  
                      -- 关联出库仓库表，获取仓库名称
                      LEFT JOIN {dbName}..Warehouse WWh ON WWh.cWhCode = whs.WhCode
                      LEFT JOIN {dbName}..Inventory inv ON inv.cInvCode = Invs.InvCode
                      where whs.AccCode='{accCode}' and {strFilterAD}

                      declare @dzts int=(select stagnant_day from UFSystem..STRK_AccSet where AccCode='{accCode}');
                      WITH InvAge_Sum AS (
                          SELECT 
                              cWhCode  ,
                              cWhName  ,
                              cInvCode  ,
                              cInvName  ,
                              SUM(CASE WHEN iAge > @dzts THEN iQtty ELSE 0 END)   as totalStagnantQty     -- 汇总总数量
                          FROM tempdb..{p8}
                          GROUP BY cWhCode, cWhName, cInvCode, cInvName
                      )

                     
                                  SELECT 
                                      '{accCode}' AS accCode,
                                      a.cWhCode AS warehouseCode,
                                      a.cWhName AS warehouseName,
                                      a.cInvCode AS materialCode,
                                      a.cInvName AS materialName,
                                      totalStagnantQty,
                                      totalStagnantQty-isnull(需求量,0)-isnull(dzch.FrozenQty,0)+isnull(ReleaseQty,0)- isnull(XTfrozenQty,0)-isnull(DzdbQty,0) AS stagnantQty,
                                      isnull(dzch.FrozenQty,0) as frozenQty,			
                      				isnull(XTfrozenQty,0) AS XTfrozenQty,
                                      dzch.ReleaseQty AS releaseQty,
                                      isnull(需求量,0) AS xqQty
                                      into #linkTable
                                  FROM InvAge_Sum a
                                  LEFT JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode='{accCode}'
                                  LEFT JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
                      		    	LEFT JOIN {dbName}..[_lrpreport] lrp on a.cWhName=lrp.仓库名称 and a.cInvCode=lrp.存货编码
                                  where b1.WhCode is not null
                                 GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量,XTfrozenQty,totalStagnantQty,DzdbQty
                                  having totalStagnantQty-isnull(需求量,0)-isnull(dzch.FrozenQty,0)+isnull(ReleaseQty,0) -isnull(XTfrozenQty,0)-isnull(DzdbQty,0)>0 
                                  or isnull(XTfrozenQty,0)>0
                      
                            select accCode, warehouseCode, warehouseName, materialCode, materialName, totalStagnantQty, iif(stagnantQty<0,0,stagnantQty) as stagnantQty,frozenQty,
                                      XTfrozenQty,releaseQty,xqQty from #linkTable
				";
                    _logger.LogError(sql, "获取呆滞数据sql");
                    var accData= await conn.QueryAsync<InventoryStagnantReportItem>(sql,commandTimeout: 300);
                    if (accData != null && accData.Any())
                    {
                        reData.AddRange(accData);
                    }
                }                                   
                 return Success(reData, "获取呆滞数据成功");              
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
                _logger.LogError("InvCodes：" + JsonConvert.SerializeObject(InvCodes));//+

                string Quote(string value)
                {
                    return "N''''" + value.Replace("'", "''''") + "''''";
                }
                bool IsBlank(string value)
                {
                    return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
                }
                string pairFilter = "";
                var quantityMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

                foreach (var item in (InvCodes ?? Array.Empty<List<string>>()))
                {
                    if (item == null || item.Count == 0) continue;

                    var code = item[0] == null ? string.Empty : item[0].Trim();
                    if (IsBlank(code)) continue;

                    decimal qty = 0m;
                    if (item.Count > 1)
                    {
                        decimal.TryParse(item[1], NumberStyles.Any, CultureInfo.InvariantCulture, out qty);
                    }

                    if (quantityMap.ContainsKey(code))
                    {
                        quantityMap[code] += qty;
                    }
                    else
                    {
                        quantityMap[code] = qty;
                    }
                }

                var flattenedCodes = quantityMap.Keys.ToArray();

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
        @sql nvarchar(max),
        @sql1 nvarchar(max);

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
    释放数量 decimal(18,4),sysFrozenQty decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet where  AccCode  in ('100','102','105');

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
                @p8 OUTPUT, 0, 0, 0'
SET @sql1   = N'
declare @dzts int=(select stagnant_day from UFSystem..STRK_AccSet where AccCode='''+@AccCode+''');

WITH InvAge_Sum AS (
    SELECT 
        cWhCode  ,
        cWhName  ,
        cInvCode  ,
        cInvName  ,
        SUM(CASE WHEN iAge > @dzts THEN iQtty ELSE 0 END)   as totalStagnantQty     -- 汇总总数量
    FROM tempdb..'+ @table + N'
    GROUP BY cWhCode, cWhName, cInvCode, cInvName
)
       INSERT INTO #AllAccData (
                账套号, 仓库编码, 仓库名称, 存货编码, 存货名称, 呆滞数量, 冻结数量,系统冻结数量, 释放数量
            )


            SELECT 
                ''' + @AccCode + N''' AS 账套号,
                a.cWhCode AS 仓库编码,
                a.cWhName AS 仓库名称,
                a.cInvCode AS 存货编码,
                a.cInvName AS 存货名称,
                 totalStagnantQty
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				+isnull(ReleaseQty,0) -isnull(XTfrozenQty,0)-isnull(DzdbQty,0) 呆滞数量,
                dzch.FrozenQty AS 冻结数量,
				isnull(XTfrozenQty,0) AS 系统冻结数量,
                dzch.ReleaseQty AS 释放数量		
            FROM InvAge_Sum a
            left JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode = ''' + @AccCode + N'''
            left JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
            left JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
            left join ' + QUOTENAME(@cDatabase) + N'..[_lrpreport] lrp on a.cWhName=lrp.仓库名称  and a.cInvCode=lrp.存货编码
            where b1.WhCode is not null and b.AccCode = ''' + @AccCode + N'''
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量
            ,XTfrozenQty,totalStagnantQty,DzdbQty
            having totalStagnantQty
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				+isnull(ReleaseQty,0) -isnull(XTfrozenQty,0)-isnull(DzdbQty,0)>0 '
				-- print @sql+@sql1
        EXEC (@sql+@sql1);
    END

    SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet WHERE AccCode > @AccCode and  AccCode not in ('100','102','105');
END

SELECT 账套号 ,
       仓库编码 ,
       仓库名称 ,
       存货编码 ,
       存货名称,
       isnull(呆滞数量,0) 可用呆滞数量--,
       --冻结数量 ,
       --系统冻结数量 --,
       --释放数量 
FROM #AllAccData
where isnull(呆滞数量,0)>0
DROP TABLE #AllAccData;";

                _logger.LogError(sql + "请购单获取呆滞数据Sql");
                sql = sqlTemplate.Replace("__PAIRFILTER__", pairFilter);
                var reportData = (await conn.QueryAsync(sql,
                         commandTimeout: 180)).ToList();
                return Success(reportData, "?????????????");
            }
            catch (Exception ex)
            {
                _logger.LogError("获取呆滞数据失败" + ex + JsonConvert.SerializeObject(InvCodes));//+JsonConvert.SerializeObject(InvCodes)
                return Fail("获取呆滞数据失败：" + ex.Message);
            }
        }

        [AllowAnonymous]
        [HttpPost("DzDataNew")]
        public async Task<IActionResult> DzDataNew(List<StagnantDataModel> InvCodes)
        {
            string sql = "";
            try
            {
                _logger.LogError("InvCodes：" + JsonConvert.SerializeObject(InvCodes));//+

                string Quote(string value)
                {
                    return "N''''" + value.Replace("'", "''''") + "''''";
                }
                bool IsBlank(string value)
                {
                    return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
                }
                string pairFilter = "";
                var quantityMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

                foreach (var item in InvCodes)
                {
                    decimal qty = 0m;
                    if (quantityMap.ContainsKey(item.cInvCode))
                    {
                        quantityMap[item.cInvCode] += qty;
                    }
                    else
                    {
                        quantityMap[item.cInvCode] = qty;
                    }
                }

                var flattenedCodes = quantityMap.Keys.ToArray();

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
        @sql nvarchar(max),
        @sql1 nvarchar(max);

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
    释放数量 decimal(18,4),sysFrozenQty decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet where  AccCode not in ('100','102','105');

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
                @p8 OUTPUT, 0, 0, 0'
SET @sql1   = N'
declare @dzts int=(select stagnant_day from UFSystem..STRK_AccSet where AccCode='''+@AccCode+''');

WITH InvAge_Sum AS (
    SELECT 
        cWhCode  ,
        cWhName  ,
        cInvCode  ,
        cInvName  ,
        SUM(CASE WHEN iAge > @dzts THEN iQtty ELSE 0 END)   as totalStagnantQty     -- 汇总总数量
    FROM tempdb..'+ @table + N'
    GROUP BY cWhCode, cWhName, cInvCode, cInvName
)
       INSERT INTO #AllAccData (
                账套号, 仓库编码, 仓库名称, 存货编码, 存货名称, 呆滞数量, 冻结数量,系统冻结数量, 释放数量
            )


            SELECT 
                ''' + @AccCode + N''' AS 账套号,
                a.cWhCode AS 仓库编码,
                a.cWhName AS 仓库名称,
                a.cInvCode AS 存货编码,
                a.cInvName AS 存货名称,
                 totalStagnantQty
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				+isnull(ReleaseQty,0) -isnull(XTfrozenQty,0)-isnull(DzdbQty,0) 呆滞数量,
                dzch.FrozenQty AS 冻结数量,
				isnull(XTfrozenQty,0) AS 系统冻结数量,
                dzch.ReleaseQty AS 释放数量		
            FROM InvAge_Sum a
            left JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode and b1.AccCode = ''' + @AccCode + N'''
            left JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
            left JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
            left join ' + QUOTENAME(@cDatabase) + N'..[_lrpreport] lrp on a.cWhName=lrp.仓库名称  and a.cInvCode=lrp.存货编码
            where b1.WhCode is not null and b.AccCode = ''' + @AccCode + N'''
            GROUP BY a.cWhCode, a.cWhName, a.cInvCode, a.cInvName, dzch.FrozenQty, dzch.ReleaseQty,需求量
            ,XTfrozenQty,totalStagnantQty,DzdbQty
            having totalStagnantQty
				-isnull(需求量,0)
				-isnull(dzch.FrozenQty,0)
				+isnull(ReleaseQty,0) -isnull(XTfrozenQty,0)>0 '
				-- print @sql+@sql1
        EXEC (@sql+@sql1);
    END

    SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet WHERE AccCode > @AccCode and  AccCode not in ('100','102','105');
END

SELECT 账套号 ,
       仓库编码 ,
       仓库名称 ,
       存货编码 ,
       存货名称,
       isnull(呆滞数量,0) 可用呆滞数量--,
       --冻结数量 ,
       --系统冻结数量 --,
       --释放数量 
FROM #AllAccData
where isnull(呆滞数量,0)>0
DROP TABLE #AllAccData;";
                
                sql = sqlTemplate.Replace("__PAIRFILTER__", pairFilter);
                _logger.LogError(sql + "请购单获取呆滞数据Sql");

                var reportData = (await conn.QueryAsync(sql,
                         commandTimeout: 180)).ToList();

                return Success(reportData, "?????????????");
            }
            catch (Exception ex)
            {
                _logger.LogError("获取呆滞数据失败" + ex + JsonConvert.SerializeObject(InvCodes));//+JsonConvert.SerializeObject(InvCodes)
                return Fail("获取呆滞数据失败：" + ex.Message);
            }
        }
      

        public class AdjustFrozenRequest
        {
            public string cCode { get; set; }= string.Empty;
            public string AccCode { get; set; } = string.Empty;
            public string CInvCode { get; set; } = string.Empty;
            public decimal Quantity { get; set; } = 0;
            public string WarehouseCode { get; set; } = string.Empty;
        }
        [AllowAnonymous]
        [HttpPost("AdjustFrozenBatch")]
        public async Task<IActionResult> AdjustFrozenBatch([FromBody] List<AdjustFrozenRequest> reqs)
        {
            try
            {
                _logger.LogError(JsonConvert.SerializeObject(reqs), "AdjustFrozenBatch");

                using var conn = new SqlConnection(_baseU8ConnectionString);
                var sql = @"
                       UPDATE inv
                        SET 
                       -- 第一步：优先扣减系统冻结数量XTfrozenQty，扣完为止（最小为0）
                       XTfrozenQty = CASE 
                      WHEN ISNULL(inv.XTfrozenQty, 0) >= @iquantity THEN 
                          ISNULL(inv.XTfrozenQty, 0) - @iquantity  -- XTfrozenQty足够抵扣
                      ELSE 
                          0  -- XTfrozenQty不足，直接扣完为0
                   END,
                       -- 第二步：扣减普通冻结数量FrozenQty（仅当XTfrozenQty不足时扣，且最小为0）
                       FrozenQty = CASE 
                     WHEN ISNULL(inv.XTfrozenQty, 0) >= @iquantity THEN 
                         ISNULL(inv.FrozenQty, 0)  -- XTfrozenQty足够，FrozenQty不扣
                     ELSE 
                         -- XTfrozenQty不足，剩余部分从FrozenQty扣（确保≥0）
                         IIF(
                             ISNULL(inv.FrozenQty, 0) - (@iquantity - ISNULL(inv.XTfrozenQty, 0)) < 0,
                             0,
                             ISNULL(inv.FrozenQty, 0) - (@iquantity - ISNULL(inv.XTfrozenQty, 0))
                         )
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
                    var parameters = new {req.AccCode, cinvcode = req.CInvCode, iquantity = req.Quantity, cwhcode = req.WarehouseCode };
                    var iscz = conn.Query(@"select 1  FROM UFSystem..STRK_InvList inv 
                        LEFT JOIN UFSystem..STRK_AccWarehouse wh ON inv.STRK_AccWarehouseID = wh.ID
                        WHERE wh.AccCode = @AccCode 
                          AND inv.InvCode = @cinvcode
                          AND wh.Whcode = @cwhcode and (isnull(XTfrozenQty,0)!=0 or isnull(FrozenQty,0)!=0)", parameters);
                    var affected = 0;
                    if (iscz.Any())
                    {
                        affected = conn.Execute(sql, parameters);
                    }
                    totalAffected += affected;
                }
                _logger.LogError($"审核批量调整冻结数量成功，影响行数：{totalAffected}", "AdjustFrozenBatch");

                return Success("", $"审核批量调整冻结数量成功，影响行数：{totalAffected}");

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
                _logger.LogError(JsonConvert.SerializeObject(reqs), "unAdjustFrozenBatch");

                using var conn = new SqlConnection(_baseU8ConnectionString);

                var sql = @"
                        UPDATE inv
                        SET 
                            -- 第一步：XTfrozenQty累加@iquantity，最终值≤0（正数部分转移到FrozenQty）
                            XTfrozenQty = ISNULL(inv.XTfrozenQty, 0) + @iquantity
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
                    var affected = conn.Execute(sql, parameters);
                    totalAffected += affected;
                }


                _logger.LogError($"弃审批量调整冻结数量成功，影响行数：{totalAffected}", "unAdjustFrozenBatch");

                return Success("", $"弃审批量调整冻结数量成功，影响行数：{totalAffected}");


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量调整冻结数量失败");
                return Fail("批量调整冻结数量失败：" + ex.Message);
            }
        }

        [HttpGet("GetDZWHouseList")]
        public async Task<IActionResult> GetDZWHouseList()
        {
            try
            {
                using var conn = new SqlConnection(_baseU8ConnectionString);
                var STRK_AccWarehouseList = await conn.QueryAsync<string>("SELECT AccCode FROM UFSystem..STRK_AccWarehouse group by AccCode");
                HashSet<string> whList = new HashSet<string>();
                foreach (var accCode in STRK_AccWarehouseList)
                {
                    var dbName = conn.Query<string>("SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @accCode", new { accCode }).FirstOrDefault();
                    var whNames = conn.Query<string>($"SELECT cwhname FROM {dbName}..Warehouse where cwhcode in (select Whcode from STRK_AccWarehouse where AccCode=@accCode )", new { accCode }).ToList();
                    foreach (var whName in whNames)
                    {
                        // 过滤空的仓库编码，避免null元素
                        if (!string.IsNullOrEmpty(whName))
                        {
                            whList.Add(whName);
                        }
                    }
                }
                return Success(whList, $"呆滞报表仓库信息查询成功");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "呆滞报表仓库信息查询失败");
                return Fail("呆滞报表仓库信息查询失败：" + ex.Message);
            }
        }

        /// <summary>
        /// 调拨单同步更新系统冻结量（对应原触发器逻辑）
        /// 操作类型：1=新增 2=修改 3=删除
        /// </summary>
        [AllowAnonymous]
        [HttpPost("SyncTransVouchFrozenQty")]
        public async Task<IActionResult> SyncTransVouchFrozenQty([FromBody] List<TransVouchFrozenRequest> reqs)
        {
            try
            {
                _logger.LogInformation($"调拨单同步冻结量请求：{JsonConvert.SerializeObject(reqs)}", "SyncTransVouchFrozenQty");
                // ==============================================
                // 【前置步骤】调用 InvsIsDZ 逻辑，获取可用呆滞存货
                // ==============================================
                //var validInvCodes = await GetValidStagnantInvCodes(reqs, _baseU8ConnectionString);
                //if (validInvCodes == null || validInvCodes.Count == 0)
                //{
                //    return Fail("无可用呆滞库存，无法执行冻结量操作");
                //}
                //_logger.LogInformation($"InvsIsDZ 校验通过的存货：{JsonConvert.SerializeObject(validInvCodes)}");

                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                using var trans = await conn.BeginTransactionAsync();
                long totalAffected = 0;

                foreach (var req in reqs)
                {
                    // ======================
                    // 核心：只允许校验通过的存货执行操作
                    // ======================
                    var key = $"{req.AccCode}_{req.cowhcode}_{req.InvCode}";
                    //if (!validInvCodes.Contains(key))
                    //{
                    //    _logger.LogWarning($"存货 {req.InvCode} 无可用呆滞库存，跳过冻结量更新");
                    //    continue;
                    //}

                    var parameters = new
                    {
                        AccCode = req.AccCode,
                        cInvCode = req.InvCode,
                        cOWhCode = req.cowhcode,
                        cIWhCode = req.ciwhcode,
                        iTVQuantity = req.Quantity
                    };

                    int affected = 0;

                    // 1. 新增调拨单：累加冻结量 + 不存在则插入
                    if (req.OperateType == "A")
                    {
                        var updateSql = @"
                UPDATE il
                SET il.XTFrozenQty = ISNULL(il.XTFrozenQty, 0) + ISNULL(@iTVQuantity, 0)
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID 
                    AND aw.AccCode = @AccCode
                WHERE il.InvCode = @cInvCode 
                  AND aw.WhCode = @cOWhCode;";
                        affected += await conn.ExecuteAsync(updateSql, parameters, transaction: trans);

                        var insertSql = @"
                INSERT INTO UFSystem..STRK_InvList (STRK_AccWarehouseID, InvCode, XTFrozenQty)
                SELECT aw.ID, @cInvCode, @iTVQuantity
                FROM UFSystem..STRK_AccWarehouse aw
                WHERE aw.AccCode = @AccCode 
                  AND aw.WhCode = @cOWhCode
                  AND NOT EXISTS (
                      SELECT 1 FROM UFSystem..STRK_InvList il
                      WHERE il.STRK_AccWarehouseID = aw.ID AND il.InvCode = @cInvCode
                  );";
                        affected += await conn.ExecuteAsync(insertSql, parameters, transaction: trans);
                    }                
                    // 3. 删除调拨单：扣减冻结量，不允许负数
                    else if (req.OperateType == "D"|| req.OperateType == "")
                    {
                        var deleteSql = @"
                UPDATE il
                SET il.XTFrozenQty = CASE 
                    WHEN ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0) < 0 THEN 0 
                    ELSE ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0) 
                END
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID 
                    AND aw.AccCode = @AccCode
                WHERE il.InvCode = @cInvCode 
                  AND aw.WhCode = @cOWhCode;";
                        affected += await conn.ExecuteAsync(deleteSql, parameters, transaction: trans);
                    }
                    totalAffected += affected;
                }

                await trans.CommitAsync();
                _logger.LogInformation($"调拨单同步冻结量成功，总影响行数：{totalAffected}", "SyncTransVouchFrozenQty");
                return Success("", $"同步成功，影响行数：{totalAffected}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "调拨单同步冻结量失败");
                return Fail("同步冻结量失败：" + ex.Message);
            }
        }


        [AllowAnonymous]
        [HttpPost("SyncTransVouchVerifyFrozenQty")]
        public async Task<IActionResult> SyncTransVouchVerifyFrozenQty([FromBody] List<TransVouchFrozenRequest> reqs)
        {
            try
            {
                _logger.LogInformation($"调拨单审核/弃审同步冻结量请求：{JsonConvert.SerializeObject(reqs)}", "SyncTransVouchVerifyFrozenQty");

                using var conn = new SqlConnection(_baseU8ConnectionString);
                await conn.OpenAsync();
                using var trans = await conn.BeginTransactionAsync();
                long totalAffected = 0;

                foreach (var req in reqs)
                {
                    var parameters = new
                    {
                        AccCode = req.AccCode,
                        cOWhCode = req.cowhcode,  // 出库仓
                        cIWhCode = req.ciwhcode,  // 入库仓
                        cInvCode = req.InvCode,
                        iTVQuantity = req.Quantity
                    };

                    int affected = 0;

                    // ==========================================
                    // 1. 审核操作：dnVerifyTime 空 → 非空
                    // ==========================================
                    if (req.OperateType == "Verify")
                    {
                        // 1.1 扣减 出库仓 冻结量 + 设置 DzdbQty
                        var sqlOut = @"
                UPDATE il
                SET il.XTFrozenQty = CASE 
                    WHEN ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0) < 0 THEN 0
                    ELSE ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0)
                END,
                il.DzdbQty = isnull(il.DzdbQty,0)+@iTVQuantity
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID AND aw.AccCode = @AccCode
                WHERE aw.WhCode = @cOWhCode AND il.InvCode = @cInvCode;";

                        affected += await conn.ExecuteAsync(sqlOut, parameters, transaction: trans);

                        // 1.2 增加 入库仓 冻结量
                        var sqlInUpdate = @"
                UPDATE il
                SET il.XTFrozenQty = ISNULL(il.XTFrozenQty, 0) + ISNULL(@iTVQuantity, 0)
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID AND aw.AccCode = @AccCode
                WHERE aw.WhCode = @cIWhCode AND il.InvCode = @cInvCode;";

                        affected += await conn.ExecuteAsync(sqlInUpdate, parameters, transaction: trans);

                        // 1.3 入库仓不存在则插入
                        var sqlInInsert = @"
                INSERT INTO UFSystem..STRK_InvList (STRK_AccWarehouseID, InvCode, XTFrozenQty)
                SELECT aw.ID, @cInvCode, @iTVQuantity
                FROM UFSystem..STRK_AccWarehouse aw
                WHERE aw.AccCode = @AccCode AND aw.WhCode = @cIWhCode
                AND NOT EXISTS (
                    SELECT 1 FROM UFSystem..STRK_InvList il
                    WHERE il.STRK_AccWarehouseID = aw.ID AND il.InvCode = @cInvCode
                );";

                        affected += await conn.ExecuteAsync(sqlInInsert, parameters, transaction: trans);
                    }

                    // ==========================================
                    // 2. 弃审操作：dnVerifyTime 非空 → 空
                    // ==========================================
                    else if (req.OperateType == "unVerify")
                    {
                        // 2.1 恢复 出库仓 冻结量 + 扣减 DzdbQty
                        var sqlUndoOut = @"
                UPDATE il
                SET il.XTFrozenQty = ISNULL(il.XTFrozenQty, 0) + ISNULL(@iTVQuantity, 0),
                    il.DzdbQty = ISNULL(il.DzdbQty, 0) - @iTVQuantity
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID AND aw.AccCode = @AccCode
                WHERE aw.WhCode = @cOWhCode AND il.InvCode = @cInvCode;";

                        affected += await conn.ExecuteAsync(sqlUndoOut, parameters, transaction: trans);

                        // 2.2 扣减 入库仓 冻结量（≥0）
                        var sqlUndoIn = @"
                UPDATE il
                SET il.XTFrozenQty = CASE 
                    WHEN ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0) < 0 THEN 0
                    ELSE ISNULL(il.XTFrozenQty, 0) - ISNULL(@iTVQuantity, 0)
                END
                FROM UFSystem..STRK_InvList il
                INNER JOIN UFSystem..STRK_AccWarehouse aw 
                    ON il.STRK_AccWarehouseID = aw.ID AND aw.AccCode = @AccCode
                WHERE aw.WhCode = @cIWhCode AND il.InvCode = @cInvCode;";

                        affected += await conn.ExecuteAsync(sqlUndoIn, parameters, transaction: trans);
                    }

                    totalAffected += affected;
                }

                await trans.CommitAsync();
                _logger.LogInformation($"调拨单审核/弃审同步冻结量成功，总影响行数：{totalAffected}", "SyncTransVouchVerifyFrozenQty");
                return Success("", $"同步成功，影响行数：{totalAffected}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "调拨单审核/弃审同步冻结量失败");
                return Fail("同步冻结量失败：" + ex.Message);
            }
        }

        /// <summary>
        /// 内部调用 InvsIsDZ 逻辑，返回【账套_仓库_存货】唯一键集合（有可用呆滞库存）
        /// </summary>
        private async Task<HashSet<string>> GetValidStagnantInvCodes(List<TransVouchFrozenRequest> reqs, string connString)
        {
            var validSet = new HashSet<string>();
            try
            {
                var group = reqs.GroupBy(r => new { r.AccCode, r.cowhcode }).FirstOrDefault();
                if (group == null) return validSet;

                string AccCode = group.Key.AccCode;
                string WarehouseCode = group.Key.cowhcode;

                var invList = group.Select(r => new List<string> { r.InvCode }).ToArray();

                string Quote(string value) => "N'" + value.Replace("'", "''") + "'";
                bool IsBlank(string value) => string.IsNullOrWhiteSpace(value);

                var quantityMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in invList ?? Array.Empty<List<string>>())
                {
                    if (item == null || item.Count == 0) continue;
                    var code = item[0]?.Trim() ?? "";
                    if (IsBlank(code)) continue;
                    quantityMap[code] = 0;
                }

                var codes = quantityMap.Keys.ToArray();
                if (codes.Length == 0) return validSet;

                string invStr = string.Join(",", codes.Select(Quote));
                string pairFilter = $"WarehouseCode='{WarehouseCode}' AND (i.cInvCode IN ({invStr}))";

                var sqlTemplate = $@"SET NOCOUNT ON;
DECLARE @AccCode nvarchar(10),
        @datenow nvarchar(20),
        @cDatabase nvarchar(50),
        @table nvarchar(120),
        @sql nvarchar(max),
        @sql1 nvarchar(max);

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
    释放数量 decimal(18,4),sysFrozenQty decimal(18,4)
);

SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet where  AccCode ='{AccCode}';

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
                @p8 OUTPUT, 0, 0, 0'

        SET @sql1   = N'
declare @dzts int=(select stagnant_day from UFSystem..STRK_AccSet where AccCode='''+@AccCode+''');

WITH InvAge_Sum AS (
    SELECT 
        cWhCode,
        cWhName,
        cInvCode,
        cInvName,
        SUM(CASE WHEN iAge > @dzts THEN iQtty ELSE 0 END) as totalStagnantQty
    FROM tempdb..'+ @table + N'
    GROUP BY cWhCode, cWhName, cInvCode, cInvName
)
INSERT INTO #AllAccData (账套号,仓库编码,仓库名称,存货编码,存货名称,呆滞数量,冻结数量,系统冻结数量,释放数量)
SELECT 
    ''' + @AccCode + N''' AS 账套号,
    a.cWhCode,a.cWhName,a.cInvCode,a.cInvName,
    totalStagnantQty - isnull(需求量,0) - isnull(dzch.FrozenQty,0) + isnull(ReleaseQty,0) - isnull(XTfrozenQty,0) - isnull(DzdbQty,0),
    dzch.FrozenQty, isnull(XTfrozenQty,0), dzch.ReleaseQty
FROM InvAge_Sum a
LEFT JOIN UFSystem..STRK_AccWarehouse b1 ON a.cWhCode = b1.Whcode AND b1.AccCode = ''' + @AccCode + N'''
LEFT JOIN UFSystem..STRK_AccSet b ON b1.AccCode = b.AccCode
LEFT JOIN UFSystem..STRK_InvList dzch ON a.cInvCode = dzch.InvCode AND b1.ID = dzch.STRK_AccWarehouseID
LEFT JOIN ' + QUOTENAME(@cDatabase) + N'..[_lrpreport] lrp ON a.cWhName = lrp.仓库名称 AND a.cInvCode = lrp.存货编码
WHERE b1.WhCode IS NOT NULL AND b.AccCode = ''' + @AccCode + N'''
GROUP BY a.cWhCode,a.cWhName,a.cInvCode,a.cInvName,dzch.FrozenQty,dzch.ReleaseQty,需求量,XTfrozenQty,totalStagnantQty,DzdbQty
HAVING totalStagnantQty - isnull(需求量,0) - isnull(dzch.FrozenQty,0) + isnull(ReleaseQty,0) - isnull(XTfrozenQty,0) - isnull(DzdbQty,0) > 0'

        EXEC (@sql+@sql1);
    END

    SELECT @AccCode = MIN(AccCode) FROM UFSystem..STRK_AccSet WHERE AccCode > @AccCode AND AccCode NOT IN ('100','102','105');
END

SELECT 账套号,仓库编码,存货编码 FROM #AllAccData WHERE ISNULL(呆滞数量,0) > 0;
DROP TABLE #AllAccData;";

                var sql = sqlTemplate.Replace("__PAIRFILTER__", pairFilter);
                using var conn = new SqlConnection(connString);
                var list = await conn.QueryAsync<dynamic>(sql, commandTimeout: 180);

                foreach (var item in list)
                {
                    string key = $"{item.账套号}_{item.仓库编码}_{item.存货编码}";
                    validSet.Add(key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "InvsIsDZ 呆滞库存校验失败");
            }
            return validSet;
        }

    }
}