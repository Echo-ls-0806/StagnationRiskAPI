using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Reflection;
using System.Text;

try
{
    // 配置 Serilog
    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Information()
        .Filter.ByExcluding(logEvent =>
        {
            string message = logEvent.MessageTemplate.Text;
            return message.Contains("Execut") ||
                   message.Contains("Application ") ||
                   message.Contains("Failed ") ||
                   message.Contains("Route matched ") ||
                   message.Contains("Content root path") ||
                   message.Contains("Hosting ");
        })
        .WriteTo.Console()
        .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
        .CreateLogger();

    var builder = WebApplication.CreateBuilder(args);
    // 注册服务
    //builder.Services.AddScoped<IEmailService, EmailService>();
    // 1. 读取JWT配置
    var jwtSettings = builder.Configuration.GetSection("JwtSettings");

    // Ensure required configuration values exist
    if (string.IsNullOrEmpty(jwtSettings["SecretKey"]) ||
        string.IsNullOrEmpty(jwtSettings["Issuer"]) ||
        string.IsNullOrEmpty(jwtSettings["Audience"]) ||
        string.IsNullOrEmpty(jwtSettings["ExpiresMinutes"]))
    {
        throw new InvalidOperationException("JwtSettings 配置缺失，请检查 appsettings.json 或环境变量。");
    }

    if (string.IsNullOrEmpty(builder.Configuration["ConfigValues:U8ConStr"]))
    {
        throw new InvalidOperationException("ConfigValues:U8ConStr 配置缺失，请检查 appsettings.json 或环境变量。");
    }

    // 注册内存缓存服务
    builder.Services.AddMemoryCache();

    builder.Services.AddControllers();

    // 3. 配置JWT认证
    //builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    //    .AddJwtBearer(options =>
    //    {
    //        // Token验证参数
    //        options.TokenValidationParameters = new TokenValidationParameters
    //        {
    //            // 验证发行方
    //            ValidateIssuer = true,
    //            ValidIssuer = jwtSettings["Issuer"],

    //            // 验证接收方
    //            ValidateAudience = true,
    //            ValidAudience = jwtSettings["Audience"],

    //            // 验证密钥
    //            ValidateIssuerSigningKey = true,
    //            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"])),

    //            // 验证过期时间（必须启用，防止使用过期Token）
    //            ValidateLifetime = true,
    //            ClockSkew = TimeSpan.Zero, // 关闭时间偏移容错（默认5分钟，生产环境建议关闭）

    //            // （可选）验证Token的类型（如"Bearer"）
    //            ValidateTokenReplay = true
    //        };

    //        // （可选）自定义Token验证失败的响应
    //        options.Events = new JwtBearerEvents
    //        {
    //            OnAuthenticationFailed = context =>
    //            {
    //                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    //                context.Response.ContentType = "application/json";
    //                var message = "Token认证失败";
    //                if (context.Exception is SecurityTokenExpiredException)
    //                {
    //                    message = "Token已过期，请重新登录";
    //                }
    //                return context.Response.WriteAsJsonAsync(new { Success = false, Message = message });
    //            },
    //            OnChallenge = context =>
    //            {
    //                context.HandleResponse();
    //                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    //                context.Response.ContentType = "application/json";
    //                return context.Response.WriteAsJsonAsync(new { Success = false, Message = "请先登录获取有效Token" });
    //            }
    //        };
    //    });
    // 4. 添加授权服务（若需基于角色/权限的授权）
    builder.Services.AddAuthorization();



    // 配置Swagger
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "Your API", Version = "v1" });
        c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First()); // 解决路由冲突

        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
        }
    });

    // 添加 CORS 服务
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAllOrigins",
            builder => builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    });

    // 使用 Serilog 作为日志记录器
    builder.Host.UseSerilog();
    // 根据需要选择生命周期（Scoped/Transient/Singleton）
    builder.Services.AddScoped<StagnationRiskAPI.Helpers.Tools>();
    var app = builder.Build();
    // 5. 启用认证和授权中间件（顺序不能错：先认证，后授权）
    app.UseAuthentication();
    app.UseAuthorization();


    var pathBase = app.Configuration["ASPNETCORE_PATHBASE"];

    // 启用静态文件支持（SwaggerUI需要）
    //app.UseStaticFiles();
    // 配置静态文件选项，添加 .ftl 类型支持
    app.UseStaticFiles(new StaticFileOptions
    {
        ContentTypeProvider = new FileExtensionContentTypeProvider
        {
            // 添加 .ftl 对应的 MIME 类型（可自定义，如 text/plain 或 application/octet-stream）
            Mappings = { [".ftl"] = "text/plain" }
        }
    });
    // 配置Swagger中间件（统一处理PathBase和环境）
    if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
    {
        app.UseSwagger(c =>
        {
            if (!string.IsNullOrEmpty(pathBase))
            {
                c.PreSerializeFilters.Add((swagger, httpReq) =>
                {
                    swagger.Servers = new List<OpenApiServer>
                    {
                        new OpenApiServer { Url = $"{httpReq.Scheme}://{httpReq.Host.Value}{pathBase}" }
                    };
                });
            }
        });

        app.UseSwaggerUI(c =>
        {
            string swaggerEndpoint = "/swagger/v1/swagger.json";
            if (!string.IsNullOrEmpty(pathBase))
            {
                swaggerEndpoint = $"{pathBase}/swagger/v1/swagger.json";
            }
            c.SwaggerEndpoint(swaggerEndpoint, "Your API V1");
            c.RoutePrefix = "swagger"; // 统一使用默认路径
            //添加自定义脚本（用于添加按钮）
        });
    }



    // 中间件顺序优化
    app.UseRouting();

    app.UseCors("AllowAllOrigins");
    app.UseAuthorization();
    app.UseHttpsRedirection();
    app.MapControllers();
    // 7. 路由兜底：所有非/api的请求，都返回前端index.html（解决Vue路由刷新404，必加）
    app.MapFallbackToFile("index.html");

    // Add logging for build/regeneration errors
    AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
    {
        var ex = args.ExceptionObject as Exception;
        Console.Error.WriteLine($"[UnhandledException] {ex?.Message}\n{ex?.StackTrace}");
    };

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "应用程序启动过程中出现严重错误");
}
finally
{
    Log.CloseAndFlush();
}