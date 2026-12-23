using System.Globalization;
using System.IO.Compression;
using System.Xml;
using _981lkm.Data;
using _981lkm.Models;
using _981lkm.ViewModels;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace _981lkm.Services;

public enum InvoiceImportMode
{
    Skip,
    Overwrite
}

public sealed record InvoiceImportResult(int Added, int Updated, int Skipped);

public sealed class ExcelImportException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class InvoiceExcelImportService(
    ApplicationDbContext dbContext,
    IMemoryCache memoryCache,
    ILogger<InvoiceExcelImportService> logger)
{
    private const long MaximumFileSize = 5 * 1024 * 1024;
    private const long MaximumExpandedSize = 50 * 1024 * 1024;
    private const int MaximumDataRows = 2000;
    private const string CacheKeyPrefix = "invoice-excel-preview:";
    private const decimal MaximumAmount = 9999999999999999.99m;
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(20);
    private static readonly string[] Headers =
    [
        "MaHoaDon", "TenNguoiDaiDienThue", "ThangThu", "TienDienNuoc", "TongTien", "MaPhong"
    ];

    public byte[] CreateTemplate()
    {
        using var workbook = new XLWorkbook();
        var data = workbook.Worksheets.Add("Data");
        for (var index = 0; index < Headers.Length; index++)
        {
            data.Cell(1, index + 1).Value = Headers[index];
        }

        var header = data.Range(1, 1, 1, Headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        header.SetAutoFilter();
        data.SheetView.FreezeRows(1);
        data.Columns().AdjustToContents();

        var guide = workbook.Worksheets.Add("Instructions");
        guide.Cell(1, 1).Value = "Nhập dữ liệu ở trang Data từ dòng 2, giữ nguyên tên cột.";
        guide.Cell(2, 1).Value = "MaHoaDon và MaPhong là số nguyên dương; MaPhong phải tồn tại.";
        guide.Cell(3, 1).Value = "ThangThu là yyyy-MM hoặc ngày Excel; hệ thống lưu ngày đầu tháng.";
        guide.Cell(4, 1).Value = "Tiền không âm, tối đa 2 chữ số thập phân. Số dạng văn bản dùng dấu chấm thập phân.";
        guide.Cell(5, 1).Value = "Mỗi mã hóa đơn chỉ được xuất hiện một lần trong tệp; không dùng công thức.";
        for (var index = 0; index < Headers.Length; index++)
        {
            guide.Cell(7, index + 1).Value = Headers[index];
        }
        guide.Cell(8, 1).Value = 1001;
        guide.Cell(8, 2).Value = "Người thuê mẫu";
        guide.Cell(8, 3).Value = "2026-12";
        guide.Cell(8, 4).Value = 350000;
        guide.Cell(8, 5).Value = 2850000;
        guide.Cell(8, 6).Value = 1;
        guide.Columns().AdjustToContents();

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public async Task<ImportPreviewViewModel> PreviewAsync(IFormFile? file, string ownerId)
    {
        var cacheKey = CacheKeyPrefix + ownerId;
        memoryCache.Remove(cacheKey);
        ValidateFile(file);

        using var stream = file!.OpenReadStream();
        using var workbook = LoadWorkbook(stream);
        var sheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new ExcelImportException("Tệp Excel không có trang tính.");
        var columns = ReadHeaders(sheet);
        var missing = Headers.Where(name => !columns.ContainsKey(name)).ToArray();
        if (missing.Length > 0)
        {
            throw new ExcelImportException($"Thiếu cột bắt buộc: {string.Join(", ", missing)}.");
        }

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow - 1 > MaximumDataRows)
        {
            throw new ExcelImportException($"Mỗi lần chỉ nhập tối đa {MaximumDataRows} dòng.");
        }

        var rows = new List<ParsedRow>();
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            if (Headers.All(name =>
                {
                    var cell = sheet.Cell(rowNumber, columns[name]);
                    return !cell.HasFormula && cell.IsEmpty();
                }))
            {
                continue;
            }

            rows.Add(ParseRow(sheet, rowNumber, columns));
        }

        if (rows.Count == 0)
        {
            throw new ExcelImportException("Tệp Excel chưa có dòng dữ liệu.");
        }

        var repeatedIds = rows.Where(row => row.Record.MaHoaDon > 0)
            .GroupBy(row => row.Record.MaHoaDon)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();
        foreach (var row in rows.Where(row => repeatedIds.Contains(row.Record.MaHoaDon)))
        {
            row.Preview.Errors.Add("Mã hóa đơn xuất hiện nhiều lần trong tệp.");
        }

        var roomIds = rows.Where(row => row.Preview.Errors.Count == 0)
            .Select(row => row.Record.MaPhong).Distinct().ToArray();
        var rooms = (await dbContext.PhongTros.AsNoTracking()
            .Where(room => roomIds.Contains(room.MaPhong))
            .Select(room => room.MaPhong).ToListAsync()).ToHashSet();
        foreach (var row in rows.Where(row => row.Preview.Errors.Count == 0 && !rooms.Contains(row.Record.MaPhong)))
        {
            row.Preview.Errors.Add("Mã phòng không tồn tại.");
        }

        var ids = rows.Where(row => row.Preview.Errors.Count == 0)
            .Select(row => row.Record.MaHoaDon).ToArray();
        var existing = (await dbContext.HoaDonTienPhongs.AsNoTracking()
            .Where(invoice => ids.Contains(invoice.MaHoaDon))
            .Select(invoice => invoice.MaHoaDon).ToListAsync()).ToHashSet();
        foreach (var row in rows.Where(row => row.Preview.Errors.Count == 0))
        {
            row.Preview.IsDuplicate = existing.Contains(row.Record.MaHoaDon);
        }

        var token = string.Empty;
        if (rows.All(row => row.Preview.Errors.Count == 0))
        {
            token = Guid.NewGuid().ToString("N");
            memoryCache.Set(cacheKey, new PendingImport(token, rows.Select(row => row.Record).ToArray(), existing), PreviewLifetime);
        }

        return new ImportPreviewViewModel
        {
            Token = token,
            Rows = rows.Select(row => row.Preview).ToArray()
        };
    }

    public async Task<InvoiceImportResult> ConfirmAsync(string? token, string ownerId, InvoiceImportMode mode)
    {
        var cacheKey = CacheKeyPrefix + ownerId;
        if (!memoryCache.TryGetValue<PendingImport>(cacheKey, out var pending) ||
            pending is null || string.IsNullOrEmpty(token) || pending.Token != token)
        {
            throw new ExcelImportException("Bản xem trước đã hết hạn hoặc không hợp lệ. Hãy tải lại tệp.");
        }

        await pending.Gate.WaitAsync();
        try
        {
            if (!memoryCache.TryGetValue<PendingImport>(cacheKey, out var current) ||
                !ReferenceEquals(current, pending))
            {
                throw new ExcelImportException("Bản xem trước đã hết hạn hoặc đã được sử dụng. Hãy tải lại tệp.");
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var roomIds = pending.Rows.Select(row => row.MaPhong).Distinct().ToArray();
                var roomCount = await dbContext.PhongTros.CountAsync(room => roomIds.Contains(room.MaPhong));
                if (roomCount != roomIds.Length)
                {
                    throw new ExcelImportException("Phòng trọ đã thay đổi. Không có dòng nào được ghi; hãy tải lại tệp.");
                }

                var ids = pending.Rows.Select(row => row.MaHoaDon).ToArray();
                var existing = await dbContext.HoaDonTienPhongs
                    .Where(invoice => ids.Contains(invoice.MaHoaDon))
                    .ToDictionaryAsync(invoice => invoice.MaHoaDon);
                if (!pending.ExistingIds.SetEquals(existing.Keys))
                {
                    throw new ExcelImportException("Danh sách mã trùng đã thay đổi. Không có dòng nào được ghi; hãy tải lại tệp.");
                }

                var added = 0;
                var updated = 0;
                var skipped = 0;
                foreach (var row in pending.Rows)
                {
                    if (existing.TryGetValue(row.MaHoaDon, out var invoice))
                    {
                        if (mode == InvoiceImportMode.Skip)
                        {
                            skipped++;
                            continue;
                        }

                        Apply(row, invoice);
                        updated++;
                    }
                    else
                    {
                        invoice = new HoaDonTienPhong { MaHoaDon = row.MaHoaDon };
                        Apply(row, invoice);
                        dbContext.HoaDonTienPhongs.Add(invoice);
                        added++;
                    }
                }

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                memoryCache.Remove(cacheKey);
                return new InvoiceImportResult(added, updated, skipped);
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync();
                logger.LogWarning(exception, "Invoice Excel import conflicted with current database data.");
                throw new ExcelImportException("Dữ liệu đã thay đổi. Không có dòng nào được ghi; hãy tải lại tệp.", exception);
            }
        }
        finally
        {
            pending.Gate.Release();
        }
    }

    private static void Apply(InvoiceRecord row, HoaDonTienPhong invoice)
    {
        invoice.TenNguoiDaiDienThue = row.TenNguoiDaiDienThue;
        invoice.ThangThu = row.ThangThu;
        invoice.TienDienNuoc = row.TienDienNuoc;
        invoice.TongTien = row.TongTien;
        invoice.MaPhong = row.MaPhong;
    }

    private static ParsedRow ParseRow(IXLWorksheet sheet, int rowNumber, IReadOnlyDictionary<string, int> columns)
    {
        IXLCell Cell(string name) => sheet.Cell(rowNumber, columns[name]);
        var errors = new List<string>();
        var id = ReadPositiveInteger(Cell("MaHoaDon"), "Mã hóa đơn", errors);
        var name = ReadText(Cell("TenNguoiDaiDienThue"), "Tên người đại diện", errors);
        var month = ReadMonth(Cell("ThangThu"), errors);
        var utilities = ReadAmount(Cell("TienDienNuoc"), "Tiền điện nước", errors);
        var total = ReadAmount(Cell("TongTien"), "Tổng tiền", errors);
        var room = ReadPositiveInteger(Cell("MaPhong"), "Mã phòng", errors);
        if (name.Length == 0)
        {
            errors.Add("Tên người đại diện không được để trống.");
        }
        else if (name.Length > 150)
        {
            errors.Add("Tên người đại diện không được vượt quá 150 ký tự.");
        }

        return new ParsedRow(
            new ImportPreviewRowViewModel
            {
                RowNumber = rowNumber,
                MaHoaDon = Display(Cell("MaHoaDon")),
                TenNguoiDaiDienThue = Display(Cell("TenNguoiDaiDienThue")),
                ThangThu = Display(Cell("ThangThu")),
                TienDienNuoc = Display(Cell("TienDienNuoc")),
                TongTien = Display(Cell("TongTien")),
                MaPhong = Display(Cell("MaPhong")),
                Errors = errors
            },
            new InvoiceRecord(id, name, month, utilities, total, room));
    }

    private static string Display(IXLCell cell) => cell.HasFormula ? "(công thức)" : cell.GetString().Trim();

    private static string ReadText(IXLCell cell, string label, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return string.Empty;
        }
        return cell.GetString().Trim();
    }

    private static decimal? ReadNumber(IXLCell cell, string label, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return null;
        }

        if (cell.DataType == XLDataType.Number && cell.TryGetValue<decimal>(out var number))
        {
            return number;
        }

        if (cell.DataType == XLDataType.Text &&
            decimal.TryParse(cell.GetString().Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        errors.Add($"{label} không phải số hợp lệ.");
        return null;
    }

    private static int ReadPositiveInteger(IXLCell cell, string label, ICollection<string> errors)
    {
        var value = ReadNumber(cell, label, errors);
        if (value is null)
        {
            return 0;
        }
        if (value <= 0 || value > int.MaxValue || decimal.Truncate(value.Value) != value.Value)
        {
            errors.Add($"{label} phải là số nguyên dương hợp lệ.");
            return 0;
        }
        return decimal.ToInt32(value.Value);
    }

    private static decimal ReadAmount(IXLCell cell, string label, ICollection<string> errors)
    {
        var value = ReadNumber(cell, label, errors);
        if (value is null)
        {
            return 0;
        }
        if (value < 0 || value > MaximumAmount || decimal.Round(value.Value, 2) != value.Value)
        {
            errors.Add($"{label} phải từ 0 đến {MaximumAmount.ToString(CultureInfo.InvariantCulture)} và có tối đa 2 chữ số thập phân.");
            return 0;
        }
        return value.Value;
    }

    private static DateOnly ReadMonth(IXLCell cell, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add("Tháng thu không được là công thức.");
            return default;
        }
        if (cell.DataType == XLDataType.DateTime)
        {
            var date = cell.GetDateTime();
            return new DateOnly(date.Year, date.Month, 1);
        }
        if (cell.DataType == XLDataType.Text &&
            DateOnly.TryParseExact(cell.GetString().Trim() + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
        {
            return month;
        }
        errors.Add("Tháng thu phải có dạng yyyy-MM hoặc là ngày Excel hợp lệ.");
        return default;
    }

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet sheet)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in sheet.Row(1).CellsUsed())
        {
            if (cell.HasFormula)
            {
                throw new ExcelImportException("Tiêu đề cột không được là công thức.");
            }
            var name = cell.GetString().Trim();
            if (name.Length > 0 && !result.TryAdd(name, cell.Address.ColumnNumber))
            {
                throw new ExcelImportException($"Cột '{name}' bị lặp trong dòng tiêu đề.");
            }
        }
        return result;
    }

    private static void ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            throw new ExcelImportException("Vui lòng chọn tệp Excel cần nhập.");
        }
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ExcelImportException("Chỉ chấp nhận tệp Excel .xlsx.");
        }
        if (file.Length > MaximumFileSize)
        {
            throw new ExcelImportException("Tệp Excel không được vượt quá 5 MB.");
        }

        try
        {
            using var stream = file.OpenReadStream();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            long expandedSize = 0;
            if (archive.Entries.Count is 0 or > 2048)
            {
                throw new ExcelImportException("Tệp Excel có cấu trúc không hợp lệ.");
            }
            if (archive.GetEntry("[Content_Types].xml") is null ||
                archive.GetEntry("xl/workbook.xml") is null)
            {
                throw new ExcelImportException("Tệp tải lên không phải tệp .xlsx hợp lệ.");
            }
            foreach (var entry in archive.Entries)
            {
                if (entry.Length > MaximumExpandedSize - expandedSize)
                {
                    throw new ExcelImportException("Nội dung giải nén của tệp Excel quá lớn.");
                }
                expandedSize += entry.Length;
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentOutOfRangeException)
        {
            throw new ExcelImportException("Tệp tải lên không phải tệp .xlsx hợp lệ.", exception);
        }
    }

    private XLWorkbook LoadWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or ArgumentException or FormatException or XmlException or NullReferenceException ||
            (exception.GetType().Namespace?.StartsWith("ClosedXML", StringComparison.Ordinal) == true) ||
            (exception.GetType().Namespace?.StartsWith("DocumentFormat.OpenXml", StringComparison.Ordinal) == true))
        {
            logger.LogWarning(exception, "Could not read uploaded invoice workbook.");
            throw new ExcelImportException("Không thể đọc tệp Excel. Hãy kiểm tra định dạng và thử lại.", exception);
        }
    }

    private sealed record InvoiceRecord(
        int MaHoaDon, string TenNguoiDaiDienThue, DateOnly ThangThu,
        decimal TienDienNuoc, decimal TongTien, int MaPhong);

    private sealed record ParsedRow(ImportPreviewRowViewModel Preview, InvoiceRecord Record);

    private sealed class PendingImport(string token, IReadOnlyList<InvoiceRecord> rows, HashSet<int> existingIds)
    {
        public string Token { get; } = token;
        public IReadOnlyList<InvoiceRecord> Rows { get; } = rows;
        public HashSet<int> ExistingIds { get; } = existingIds;
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
