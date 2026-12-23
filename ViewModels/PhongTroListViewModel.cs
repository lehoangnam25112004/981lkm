namespace _981lkm.ViewModels;

public class PhongTroListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;
    public bool? TrangThaiThue { get; init; }
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }
    public int TotalItems { get; init; }
    public IReadOnlyList<PhongTroRowViewModel> Items { get; init; } = [];
}

public class PhongTroRowViewModel
{
    public int MaPhong { get; init; }
    public string TenPhong { get; init; } = string.Empty;
    public decimal DienTich { get; init; }
    public decimal GiaThueThang { get; init; }
    public bool TrangThaiThue { get; init; }
    public int SoHoaDon { get; init; }
}
