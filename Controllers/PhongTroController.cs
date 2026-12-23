using _981lkm.Data;
using _981lkm.Models;
using _981lkm.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace _981lkm.Controllers;

[Authorize]
public class PhongTroController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, bool? trangThaiThue, int page = 1)
    {
        return ModelState.IsValid
            ? View(await BuildListAsync(searchTerm, trangThaiThue, page))
            : BadRequest("Bộ lọc hoặc số trang không hợp lệ.");
    }

    [HttpGet]
    public async Task<IActionResult> Table(string? searchTerm, bool? trangThaiThue, int page = 1)
    {
        return ModelState.IsValid
            ? PartialView("_PhongTroTable", await BuildListAsync(searchTerm, trangThaiThue, page))
            : BadRequest("Bộ lọc hoặc số trang không hợp lệ.");
    }

    [HttpGet]
    public IActionResult Create() => PartialView("_CreateModal", new PhongTroFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PhongTroFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        model.TenPhong = model.TenPhong.Trim();
        if (model.TenPhong.Length == 0)
        {
            ModelState.AddModelError(nameof(model.TenPhong), "Vui lòng nhập tên phòng.");
            return ValidationFailure();
        }

        dbContext.PhongTros.Add(new PhongTro
        {
            TenPhong = model.TenPhong,
            DienTich = model.DienTich!.Value,
            GiaThueThang = model.GiaThueThang!.Value,
            TrangThaiThue = model.TrangThaiThue
        });
        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Đã thêm phòng trọ." });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var room = await FindRoomAsync(id);
        return room is null ? NotFound() : PartialView("_DetailModal", room);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await dbContext.PhongTros.AsNoTracking()
            .Where(item => item.MaPhong == id)
            .Select(item => new PhongTroFormViewModel
            {
                MaPhong = item.MaPhong,
                TenPhong = item.TenPhong,
                DienTich = item.DienTich,
                GiaThueThang = item.GiaThueThang,
                TrangThaiThue = item.TrangThaiThue
            })
            .SingleOrDefaultAsync();
        return room is null ? NotFound() : PartialView("_EditModal", room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PhongTroFormViewModel model)
    {
        if (id != model.MaPhong)
        {
            ModelState.AddModelError(nameof(model.MaPhong), "Mã phòng không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        model.TenPhong = model.TenPhong.Trim();
        if (model.TenPhong.Length == 0)
        {
            ModelState.AddModelError(nameof(model.TenPhong), "Vui lòng nhập tên phòng.");
            return ValidationFailure();
        }

        var room = await dbContext.PhongTros.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        room.TenPhong = model.TenPhong;
        room.DienTich = model.DienTich!.Value;
        room.GiaThueThang = model.GiaThueThang!.Value;
        room.TrangThaiThue = model.TrangThaiThue;
        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Đã cập nhật phòng trọ." });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await FindRoomAsync(id);
        return room is null ? NotFound() : PartialView("_DeleteModal", room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var room = await dbContext.PhongTros.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (await dbContext.HoaDonTienPhongs.AnyAsync(invoice => invoice.MaPhong == id))
        {
            return RoomHasInvoices();
        }

        dbContext.PhongTros.Remove(room);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException sqliteException &&
            (sqliteException.SqliteExtendedErrorCode == 787 ||
             (sqliteException.SqliteExtendedErrorCode == 1811 &&
              sqliteException.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase))))
        {
            return RoomHasInvoices();
        }

        return Ok(new { message = "Đã xóa phòng trọ." });
    }

    private async Task<PhongTroListViewModel> BuildListAsync(string? searchTerm, bool? trangThaiThue, int page)
    {
        var search = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.PhongTros.AsNoTracking().AsQueryable();
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(room => EF.Functions.Like(room.TenPhong, pattern, "\\") ||
                                        room.MaPhong.ToString().Contains(search));
        }

        if (trangThaiThue.HasValue)
        {
            query = query.Where(room => room.TrangThaiThue == trangThaiThue.Value);
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query.OrderBy(room => room.MaPhong)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(room => new PhongTroRowViewModel
            {
                MaPhong = room.MaPhong,
                TenPhong = room.TenPhong,
                DienTich = room.DienTich,
                GiaThueThang = room.GiaThueThang,
                TrangThaiThue = room.TrangThaiThue,
                SoHoaDon = room.HoaDonTienPhongs.Count
            })
            .ToListAsync();

        return new PhongTroListViewModel
        {
            SearchTerm = search,
            TrangThaiThue = trangThaiThue,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            Items = items
        };
    }

    private Task<PhongTroRowViewModel?> FindRoomAsync(int id) =>
        dbContext.PhongTros.AsNoTracking()
            .Where(room => room.MaPhong == id)
            .Select(room => new PhongTroRowViewModel
            {
                MaPhong = room.MaPhong,
                TenPhong = room.TenPhong,
                DienTich = room.DienTich,
                GiaThueThang = room.GiaThueThang,
                TrangThaiThue = room.TrangThaiThue,
                SoHoaDon = room.HoaDonTienPhongs.Count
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

    private BadRequestObjectResult RoomHasInvoices()
    {
        const string message = "Không thể xóa phòng đang có hóa đơn.";
        return BadRequest(new { message, errors = new Dictionary<string, string[]> { [string.Empty] = [message] } });
    }
}
