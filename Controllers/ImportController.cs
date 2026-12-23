using System.Security.Claims;
using _981lkm.Services;
using _981lkm.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _981lkm.Controllers;

[Authorize]
public class ImportController(InvoiceExcelImportService importService) : Controller
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public IActionResult Index()
    {
        return View(new ImportPageViewModel { SuccessMessage = TempData["ImportSuccess"] as string });
    }

    [HttpGet]
    public IActionResult Template()
    {
        return File(importService.CreateTemplate(), ExcelContentType, "mau-hoa-don-tien-phong.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Preview(IFormFile? file)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        var model = new ImportPageViewModel();
        try
        {
            model.Preview = await importService.PreviewAsync(file, ownerId);
        }
        catch (ExcelImportException exception)
        {
            model.ErrorMessage = exception.Message;
        }

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string? token, string? mode)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        if (!Enum.TryParse<InvoiceImportMode>(mode, false, out var importMode) ||
            !Enum.IsDefined(importMode))
        {
            return View("Index", new ImportPageViewModel { ErrorMessage = "Chế độ nhập dữ liệu không hợp lệ." });
        }

        try
        {
            var result = await importService.ConfirmAsync(token, ownerId, importMode);
            TempData["ImportSuccess"] = $"Đã thêm {result.Added}, cập nhật {result.Updated}, bỏ qua {result.Skipped} hóa đơn.";
            return RedirectToAction(nameof(Index));
        }
        catch (ExcelImportException exception)
        {
            return View("Index", new ImportPageViewModel { ErrorMessage = exception.Message });
        }
    }
}
