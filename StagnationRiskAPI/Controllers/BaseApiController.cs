using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using StagnationRiskAPI.Models;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace StagnationRiskAPI.Controllers
{
    /// <summary>
    /// API控制器基类（封装通用功能：用户信息解析、统一返回、基础校验）
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class BaseApiController : ControllerBase
    {
        #region 依赖注入与配置
        protected readonly IConfiguration _configuration;

        /// <summary>
        /// 构造函数（注入配置）
        /// </summary>
        /// <param name="configuration">配置对象（读取JwtSettings）</param>
        public BaseApiController(IConfiguration configuration)
        {
            _configuration = configuration;
        }


        #endregion

        #region 通用返回结果封装（统一接口返回格式）
        /// <summary>
        /// 成功返回（带数据）
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">返回数据</param>
        /// <param name="message">提示信息</param>
        /// <returns>IActionResult</returns>
        protected IActionResult Success<T>(T data, string message = "操作成功")
        {
            return Ok(new
            {
                Success = true,
                Message = message,
                Data = data,
                Timestamp = DateTime.Now
            });
        }

        /// <summary>
        /// 成功返回（无数据）
        /// </summary>
        /// <param name="message">提示信息</param>
        /// <returns>IActionResult</returns>
        protected IActionResult Success(string message = "操作成功")
        {
            return Success<object>(null, message);
        }

        /// <summary>
        /// 失败返回
        /// </summary>
        /// <param name="message">错误信息</param>
        /// <param name="statusCode">状态码（默认500）</param>
        /// <returns>IActionResult</returns>
        protected IActionResult Fail(string message, int statusCode = StatusCodes.Status500InternalServerError)
        {
            return Ok( new
            {
                Success = false,
                Message = message,
                Data = (object)null,
                Timestamp = DateTime.Now
            });
        }
        #endregion

        #region JWT用户信息解析（核心功能）
        /// <summary>
        /// 当前登录用户信息实体
        /// </summary>
        public class CurrentUserInfo
        {
            /// <summary>用户ID（ClaimTypes.NameIdentifier）</summary>
            public string UserId { get; set; } = string.Empty;
            /// <summary>用户名（ClaimTypes.Name）</summary>
            public string UserName { get; set; } = string.Empty;
            /// <summary>用户角色（ClaimTypes.Role）</summary>
            public string Role { get; set; } = string.Empty;
            /// <summary>部门编码（自定义Claim: DeptCode 或 cDept_num）</summary>
            public string DeptCode { get; set; } = string.Empty;

            /// <summary>Token是否有效</summary>
            public bool IsValid { get; set; } = false;
            /// <summary>错误信息（Token无效时返回）</summary>
            public string ErrorMessage { get; set; } = string.Empty;
        }

        /// <summary>
        /// 从请求头自动解析Token，获取当前用户信息（最常用）
        /// </summary>
        /// <returns>CurrentUserInfo</returns>
        protected CurrentUserInfo GetCurrentUser()
        {
            var result = new CurrentUserInfo();

            try
            {
                // 1. 从Authorization请求头获取Token（格式：Bearer {Token}）
                var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                if (string.IsNullOrWhiteSpace(authHeader))
                {
                    result.ErrorMessage = "未检测到Token，请先登录";
                    return result;
                }

                if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    result.ErrorMessage = "Token格式错误（正确格式：Bearer {Token}）";
                    return result;
                }

                // 2. 提取纯Token字符串（去掉Bearer前缀）
                var token = authHeader.Substring("Bearer ".Length).Trim();

                // 3. 调用手动解析方法
                return ParseToken(token);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"解析用户信息失败：{ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// 手动传入Token字符串解析用户信息（适配特殊场景）
        /// </summary>
        /// <param name="token">JWT Token字符串</param>
        /// <returns>CurrentUserInfo</returns>
        protected CurrentUserInfo ParseToken(string token)
        {
            var result = new CurrentUserInfo();

            try
            {
                // 1. 读取JWT配置（和登录接口一致）
                var jwtSettings = _configuration.GetSection("JwtSettings");
                var secretKey = jwtSettings["SecretKey"] ?? throw new Exception("未配置JwtSettings:SecretKey");
                var issuer = jwtSettings["Issuer"] ?? throw new Exception("未配置JwtSettings:Issuer");
                var audience = jwtSettings["Audience"] ?? throw new Exception("未配置JwtSettings:Audience");

                // 2. 配置Token验证参数
                var tokenValidationParams = new TokenValidationParameters
                {
                    ValidateIssuer = true, // 验证发行方
                    ValidateAudience = true, // 验证受众
                    ValidateLifetime = true, // 验证过期时间
                    ValidateIssuerSigningKey = true, // 验证签名密钥
                    ValidIssuer = issuer,
                    ValidAudience = audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.Zero // 关闭时间偏移容错（严格验证过期）
                };

                // 3. 解析并验证Token
                var tokenHandler = new JwtSecurityTokenHandler();
                SecurityToken validatedToken;
                var principal = tokenHandler.ValidateToken(token, tokenValidationParams, out validatedToken);

                // 4. 提取Claims中的用户信息
                result.UserId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
                result.UserName = principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
                result.Role = principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
                result.DeptCode = principal.FindFirst("DeptCode")?.Value
                                  ?? principal.FindFirst("cDept_num")?.Value
                                  ?? string.Empty;
                result.IsValid = true;

                return result;
            }
            catch (SecurityTokenExpiredException)
            {
                result.ErrorMessage = "Token已过期，请重新登录";
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                result.ErrorMessage = "Token签名无效（可能被篡改）";
            }
            catch (SecurityTokenInvalidIssuerException)
            {
                result.ErrorMessage = "Token发行方无效";
            }
            catch (SecurityTokenInvalidAudienceException)
            {
                result.ErrorMessage = "Token受众无效";
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Token解析失败：{ex.Message}";
            }

            return result;
        }
        #endregion

        #region 基础参数校验
        /// <summary>
        /// 校验文件是否有效（非空、有内容）
        /// </summary>
        /// <param name="file">上传的文件</param>
        /// <param name="errorMsg">错误信息（输出参数）</param>
        /// <returns>是否有效</returns>
        protected bool ValidateFile(IFormFile file, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (file == null || file.Length == 0)
            {
                errorMsg = "请上传有效的文件";
                return false;
            }
            return true;
        }

        /// <summary>
        /// 校验字符串是否为空
        /// </summary>
        /// <param name="str">待校验字符串</param>
        /// <param name="paramName">参数名称（用于提示）</param>
        /// <param name="errorMsg">错误信息（输出参数）</param>
        /// <returns>是否有效</returns>
        protected bool ValidateString(string str, string paramName, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (string.IsNullOrWhiteSpace(str))
            {
                errorMsg = $"{paramName}不能为空";
                return false;
            }
            return true;
        }
        #endregion


        /// <summary>
        /// 写入物料冻结/释放操作日志（通用方法，供所有业务接口复用）
        /// </summary>
        /// <param name="conn">数据库连接（已打开+关联事务）</param>
        /// <param name="tran">数据库事务</param>
        /// <param name="logModel">日志实体</param>
        protected void WriteOperLog(IDbConnection conn, IDbTransaction tran, OperLogModel logModel)
        {
            // 校验必要参数，避免日志写入失败
            if (conn == null || conn.State != ConnectionState.Open)
            {
                throw new InvalidOperationException("数据库连接未打开，无法写入日志");
            }
            if (tran == null)
            {
                throw new ArgumentNullException(nameof(tran), "日志写入必须关联事务");
            }
            if (string.IsNullOrWhiteSpace(logModel.AccCode) || string.IsNullOrWhiteSpace(logModel.MaterialCode))
            {
                throw new ArgumentException("账套编码、物料编码不能为空");
            }

            // 统一的日志写入SQL
            string sql = @"INSERT INTO STRK_OperLog (
                AccCode, WarehouseCode, MaterialCode,
                OldFreezeNum, OldReleaseNum, NewFreezeNum, NewReleaseNum,
                OperUserCode, OperUserName, OperType, OperTime, OperRemark
            ) VALUES (
                @AccCode, @WarehouseCode, @MaterialCode,
                @OldFreezeNum, @OldReleaseNum, @NewFreezeNum, @NewReleaseNum,
                @OperUserCode, @OperUserName, @OperType, GETDATE(), @OperRemark
            )";

            // 执行日志写入
            conn.Execute(sql, new
            {
                logModel.AccCode,
                logModel.WarehouseCode,
                logModel.MaterialCode,
                logModel.OldFreezeNum,
                logModel.OldReleaseNum,
                logModel.NewFreezeNum,
                logModel.NewReleaseNum,
                logModel.OperUserCode,
                logModel.OperUserName,
                logModel.OperType,
                logModel.OperRemark
            }, tran);
        }

    }
}