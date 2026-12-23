using System.Globalization;
using _981lkm.Data;
using _981lkm.Models;
using _981lkm.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace _981lkm.Controllers;

[Authorize]
public class HoaDonTienPhongController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, int? maPhong, int page = 1)
    {
        return ModelState.IsValid && (maPhong is null or > 0)
            ? View(await BuildListAsync(searchTerm, maPhong, page))
            : BadRequest("Bộ lọc hoặc số trang không hợp lệ.");
    }

    [HttpGet]
    public async Task<IActionResult> Table(string? searchTerm, int? maPhong, int page = 1)
    {
        return ModelState.IsValid && (maPhong is null or > 0)
            ? PartialView("_HoaDonTienPhongTable", await BuildListAsync(searchTerm, maPhong, page))
            : BadRequest("Bộ lọc hoặc số trang không hợp lệ.");
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return PartialView("_CreateModal", new HoaDonTienPhongFormViewModel
        {
            PhongOptions = await GetPhongOptionsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HoaDonTienPhongFormViewModel model)
    {
        if (!await ValidateFormAsync(model))
        {
            return ValidationFailure();
        }

        dbContext.HoaDonTienPhongs.Add(new HoaDonTienPhong
        {
            TenNguoiDaiDienThue = model.TenNguoiDaiDienThue,
            ThangThu = ParseMonth(model.ThangThu),
            TienDienNuoc = model.TienDienNuoc!.Value,
            TongTien = model.TongTien!.Value,
            MaPhong = model.MaPhong!.Value
        });
        return await SaveInvoiceAsync("Đã thêm hóa đơn tiền phòng.");
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await FindInvoiceAsync(id);
        return invoice is null ? NotFound() : PartialView("_DetailModal", invoice);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var invoice = await FindInvoiceAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        return PartialView("_EditModal", new HoaDonTienPhongFormViewModel
        {
            MaHoaDon = invoice.MaHoaDon,
            TenNguoiDaiDienThue = invoice.TenNguoiDaiDienThue,
            ThangThu = invoice.ThangThu.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            TienDienNuoc = invoice.TienDienNuoc,
            TongTien = invoice.TongTien,
            MaPhong = invoice.MaPhong,
            PhongOptions = await GetPhongOptionsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HoaDonTienPhongFormViewModel model)
    {
        if (id != model.MaHoaDon)
        {
            ModelState.AddModelError(nameof(model.MaHoaDon), "Mã hóa đơn không hợp lệ.");
        }

        if (!await ValidateFormAsync(model))
        {
            return ValidationFailure();
        }

        var invoice = await dbContext.HoaDonTienPhongs.FindAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        invoice.TenNguoiDaiDienThue = model.TenNguoiDaiDienThue;
        invoice.ThangThu = ParseMonth(model.ThangThu);
        invoice.TienDienNuoc = model.TienDienNuoc!.Value;
        invoice.TongTien = model.TongTien!.Value;
        invoice.MaPhong = model.MaPhong!.Value;
        return await SaveInvoiceAsync("Đã cập nhật hóa đơn tiền phòng.");
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var invoice = await FindInvoiceAsync(id);
        return invoice is null ? NotFound() : PartialView("_DeleteModal", invoice);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var invoice = await dbContext.HoaDonTienPhongs.FindAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        dbContext.HoaDonTienPhongs.Remove(invoice);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        return Ok(new { message = "Đã xóa hóa đơn tiền phòng." });
    }

    private async Task<bool> ValidateFormAsync(HoaDonTienPhongFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return false;
        }

        model.TenNguoiDaiDienThue = model.TenNguoiDaiDienThue.Trim();
        if (model.TenNguoiDaiDienThue.Length == 0)
        {
            ModelState.AddModelError(nameof(model.TenNguoiDaiDienThue), "Vui lòng nhập tên người đại diện thuê.");
        }

        if (!await dbContext.PhongTros.AnyAsync(room => room.MaPhong == model.MaPhong))
        {
            ModelState.AddModelError(nameof(model.MaPhong), "Phòng trọ không tồn tại.");
        }

        return ModelState.IsValid;
    }

    private static DateOnly ParseMonth(string month) =>
        DateOnly.ParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<IActionResult> SaveInvoiceAsync(string message)
    {
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: 787 })
        {
            ModelState.AddModelError(nameof(HoaDonTienPhongFormViewModel.MaPhong), "Phòng trọ không tồn tại.");
            return ValidationFailure();
        }

        return Ok(new { message });
    }

    private async Task<HoaDonTienPhongListViewModel> BuildListAsync(string? searchTerm, int? maPhong, int page)
    {
        var search = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.HoaDonTienPhongs.AsNoTracking().AsQueryable();
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(invoice => EF.Functions.Like(invoice.TenNguoiDaiDienThue, pattern, "\\") ||
                                           EF.Functions.Like(invoice.PhongTro.TenPhong, pattern, "\\") ||
                                           invoice.MaHoaDon.ToString().Contains(search));
        }

        if (maPhong.HasValue)
        {
            query = query.Where(invoice => invoice.MaPhong == maPhong.Value);
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query.OrderBy(invoice => invoice.MaHoaDon)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(invoice => new HoaDonTienPhongRowViewModel
            {
                MaHoaDon = invoice.MaHoaDon,
                TenNguoiDaiDienThue = invoice.TenNguoiDaiDienThue,
                ThangThu = invoice.ThangThu,
                TienDienNuoc = invoice.TienDienNuoc,
                TongTien = invoice.TongTien,
                MaPhong = invoice.MaPhong,
                TenPhong = invoice.PhongTro.TenPhong
            })
            .ToListAsync();

        var options = await GetPhongOptionsAsync();
        if (maPhong.HasValue && !options.Any(option => option.Value == maPhong.Value.ToString(CultureInfo.InvariantCulture)))
        {
            options.Add(new SelectListItem($"Phòng {maPhong.Value} không tồn tại", maPhong.Value.ToString(CultureInfo.InvariantCulture)));
        }

        return new HoaDonTienPhongListViewModel
        {
            SearchTerm = search,
            MaPhong = maPhong,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            PhongOptions = options,
            Items = items
        };
    }

    private Task<List<SelectListItem>> GetPhongOptionsAsync() =>
        dbContext.PhongTros.AsNoTracking()
            .OrderBy(room => room.MaPhong)
            .Select(room => new SelectListItem
            {
                Value = room.MaPhong.ToString(),
                Text = room.MaPhong + " - " + room.TenPhong
            })
            .ToListAsync();

    private Task<HoaDonTienPhongRowViewModel?> FindInvoiceAsync(int id) =>
        dbContext.HoaDonTienPhongs.AsNoTracking()
            .Where(invoice => invoice.MaHoaDon == id)
            .Select(invoice => new HoaDonTienPhongRowViewModel
            {
                MaHoaDon = invoice.MaHoaDon,
                TenNguoiDaiDienThue = invoice.TenNguoiDaiDienThue,
                ThangThu = invoice.ThangThu,
                TienDienNuoc = invoice.TienDienNuoc,
                TongTien = invoice.TongTien,
                MaPhong = invoice.MaPhong,
                TenPhong = invoice.PhongTro.TenPhong
            })
            .SingleOrDefaultAsync();

    private BadRequestObjectResult ValidationFailure()
    {
        var errors = ModelState.Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Giá trị không hợp lệ." : error.ErrorMessage).ToArray());
        return BadRequest(new { message = "Vui lòng kiểm tra dữ liệu.", errors });
    }
}
