using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace StagnationRiskAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// 登录接口（无需认证，用于生成Token）
        /// </summary>
        [HttpPost("Login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.cUser_Id) || string.IsNullOrWhiteSpace(request.AccCode))
                return BadRequest("账号或账套不能为空");

            var baseConnStr = _configuration["ConfigValues:U8ConStr"]?.Replace("DBName", "UFSystem");
            if (string.IsNullOrWhiteSpace(baseConnStr))
                return StatusCode(StatusCodes.Status500InternalServerError, "未配置数据库连接串");

            try
            {
                using var conn = new SqlConnection(baseConnStr);

                // 1) 账套数据库
                var dbName = conn.QueryFirstOrDefault<string>(
                    "SELECT cDatabase FROM UA_AccountDatabase WHERE cAcc_Id = @AccCode",
                    new { request.AccCode });
                if (string.IsNullOrWhiteSpace(dbName))
                    return Unauthorized("账套不存在");



                // 2) 人员信息（账套库）
                var person = conn.QueryFirstOrDefault<dynamic>(
                    @$"SELECT cPsn_Num, cPsn_Name, cDept_num
                       FROM {dbName}..hr_hi_person
                       WHERE cPsn_Num = @cUser_Id",
                    new { request.cUser_Id });

                if (person == null)
                {
                    // 2) 人员信息（账套库）
                    var cUser_Name = conn.QueryFirstOrDefault<string>(
                        @$"SELECT cUser_Name
                        FROM UA_Role r
                        LEFT JOIN UA_User u ON r.cUser_Id = u.cUser_Id
                       WHERE r.cUser_Id = @cUser_Id",
                        new { request.cUser_Id });
                    person = conn.QueryFirstOrDefault<dynamic>(
                   @$"SELECT cPsn_Num, cPsn_Name, cDept_num
                       FROM {dbName}..hr_hi_person
                       WHERE cPsn_Name = @cUser_Name",
                   new { cUser_Name });
                    if (person == null)
                    {
                        return Unauthorized("人员不存在");
                    }
                }

                // 3) 是否数据管理员（UFSystem）
                var isManager = conn.QueryFirstOrDefault<int>(
                    @"SELECT TOP 1 1
                        FROM UA_Role r
                        LEFT JOIN UA_User u ON r.cUser_Id = u.cUser_Id
                       WHERE r.cUser_Id = @cUser_Id AND r.CGroup_Id = 'DATA-MANAGER'",
                    new { request.cUser_Id }) == 1;

                // 4) 构建Claims
                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, (string?)person.cPsn_Num ?? string.Empty),
                    new Claim(ClaimTypes.Name, (string?)person.cPsn_Name ?? string.Empty),
                    new Claim(ClaimTypes.Role, isManager ? "DATA-MANAGER" : "USER"),
                    new Claim("DeptCode", (string?)person.cDept_num ?? string.Empty),
                    new Claim("AccCode", request.AccCode)
                };

                // 生成Token
                var jwtSettings = _configuration.GetSection("JwtSettings");
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]));
                var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var token = new JwtSecurityToken(
                    issuer: jwtSettings["Issuer"],
                    audience: jwtSettings["Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(jwtSettings["ExpiresMinutes"])),
                    signingCredentials: credentials);

                // 返回Token
                return Ok(new
                {
                    Success = true,
                    Message = "登录成功",
                    Data = new
                    {
                        Token = new JwtSecurityTokenHandler().WriteToken(token),
                        Expires = token.ValidTo // Token过期时间
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"登录失败：{ex.Message}");
            }
        }
        // 登录请求参数DTO
        public class LoginRequest
        {
            public string cUser_Id { get; set; }
            public string AccCode { get; set; }
        }
    }
}
