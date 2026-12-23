using Microsoft.AspNetCore.Mvc.Rendering;

namespace _981lkm.ViewModels;

public class HoaDonTienPhongListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;
    public int? MaPhong { get; init; }
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }
    public int TotalItems { get; init; }
    public IReadOnlyList<SelectListItem> PhongOptions { get; init; } = [];
    public IReadOnlyList<HoaDonTienPhongRowViewModel> Items { get; init; } = [];
}

public class HoaDonTienPhongRowViewModel
{
    public int MaHoaDon { get; init; }
    public string TenNguoiDaiDienThue { get; init; } = string.Empty;
    public DateOnly ThangThu { get; init; }
    public decimal TienDienNuoc { get; init; }
    public decimal TongTien { get; init; }
    public int MaPhong { get; init; }
    public string TenPhong { get; init; } = string.Empty;
}
