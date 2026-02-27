using Newtonsoft.Json.Linq;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System.Security.Claims;
using System.IO;
using System.Collections.Generic;
using OfficeOpenXml; // Ensure EPPlus is referenced

namespace StagnationRiskAPI.Helpers
{
    public class Tools
    {
        // 1. 声明日志字段（泛型参数为当前类，便于定位日志来源）
        private readonly ILogger<Tools> _logger;
        // 配置字段
        private readonly IConfiguration _configuration;

        // 2. 构造函数注入日志和其他依赖
        public Tools(ILogger<Tools> logger, IConfiguration configuration)
        {
            _logger = logger; // 赋值日志实例
            _configuration = configuration;
        }

        public object UploadExcel(IFormFile file)
        {
            // 1. 校验文件
            if (file == null || file.Length <= 0)
            {
                new Exception("请上传有效的Excel文件");
            }

            string fileExt = Path.GetExtension(file.FileName).ToLower();
            if (fileExt != ".xls" && fileExt != ".xlsx")
            {
                new Exception("仅支持.xls和.xlsx格式文件");
            }

            // 2. 解析Excel数据
            var dataList = new List<Dictionary<string, string>>();
            IWorkbook workbook = null;
            using (var stream = new MemoryStream())
            {
                file.CopyTo(stream);
                stream.Position = 0;

                // 根据文件格式创建工作簿
                if (fileExt == ".xlsx")
                {
                    workbook = new XSSFWorkbook(stream);
                }
                else
                {
                    workbook = new HSSFWorkbook(stream);
                }

                // 获取第一个工作表
                ISheet worksheet = workbook.GetSheetAt(0);
                if (worksheet == null)
                {
                    new Exception("Excel文件中无有效工作表");
                }

                // 获取总行数（排除空行）
                int rowCount = worksheet.LastRowNum;
                if (rowCount <= 0)
                {
                    new Exception("Excel文件中无有效数据");
                }

                // 读取表头（第一行）
                IRow headerRow = worksheet.GetRow(0);
                int colCount = headerRow.LastCellNum;
                var headers = new List<string>();
                for (int col = 0; col < colCount; col++)
                {
                    ICell cell = headerRow.GetCell(col);
                    headers.Add(cell?.ToString()?.Trim() ?? $"列{col + 1}");
                }

                // 读取数据行（从第二行开始）
                for (int row = 1; row <= rowCount; row++)
                {
                    IRow dataRow = worksheet.GetRow(row);
                    if (dataRow == null) continue; // 跳过空行

                    var rowData = new Dictionary<string, string>();
                    for (int col = 0; col < colCount; col++)
                    {
                        ICell cell = dataRow.GetCell(col);
                        string cellValue = cell?.ToString()?.Trim() ?? string.Empty;
                        rowData.Add(headers[col], cellValue);
                    }
                    dataList.Add(rowData);
                }
            }

            return dataList;
        }

        /// <summary>
        /// 写回错误信息到Excel文件，返回带错误列的内存流
        /// </summary>
        /// <param name="file">原始上传文件</param>
        /// <param name="errorList">每行的错误信息（与数据行顺序一致）</param>
        /// <returns>包含错误列的新Excel文件流</returns>
        public MemoryStream WriteExcelWithErrorColumn(IFormFile file, string[] errorList)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Your Name");
            using var stream = new MemoryStream();
            file.CopyTo(stream);
            stream.Position = 0;
            using var package = new ExcelPackage(stream);
            var worksheet = package.Workbook.Worksheets[0];

            // 假设第一行为表头，数据从第二行开始
            int rowCount = worksheet.Dimension.End.Row;
            int colCount = worksheet.Dimension.End.Column;
            int errorCol = colCount + 1;
            worksheet.Cells[1, errorCol].Value = "错误信息";

            for (int i = 0; i < errorList.Length; i++)
            {
                if (!string.IsNullOrEmpty(errorList[i]))
                {
                    worksheet.Cells[i + 2, errorCol].Value = errorList[i];
                }
            }

            var outStream = new MemoryStream();
            package.SaveAs(outStream);
            outStream.Position = 0;
            return outStream;
        }
    }
}
