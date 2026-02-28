using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace StagnationRiskAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TemplateController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        public TemplateController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpGet("DownloadStagnantConfigTemplate")]
        public IActionResult DownloadStagnantConfigTemplate()
        {
            var fileName = "呆滞配置导入模板.xlsx";
            var filePath = Path.Combine(_env.ContentRootPath, "Template", fileName);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("模板文件不存在");
            }

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
    }
}
