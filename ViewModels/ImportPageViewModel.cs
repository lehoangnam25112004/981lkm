namespace _981lkm.ViewModels;

public class ImportPageViewModel
{
    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }

    public ImportPreviewViewModel? Preview { get; set; }
}

public class ImportPreviewViewModel
{
    public string Token { get; init; } = string.Empty;

    public IReadOnlyList<ImportPreviewRowViewModel> Rows { get; init; } = [];

    public int ValidRows => Rows.Count(row => row.Errors.Count == 0);

    public int ErrorRows => Rows.Count - ValidRows;

    public int ExistingDuplicates => Rows.Count(row => row.IsDuplicate);

    public bool CanConfirm => ErrorRows == 0 && ValidRows > 0 && Token.Length > 0;
}

public class ImportPreviewRowViewModel
{
    public int RowNumber { get; init; }

    public string MaHoaDon { get; init; } = string.Empty;

    public string TenNguoiDaiDienThue { get; init; } = string.Empty;

    public string ThangThu { get; init; } = string.Empty;

    public string TienDienNuoc { get; init; } = string.Empty;

    public string TongTien { get; init; } = string.Empty;

    public string MaPhong { get; init; } = string.Empty;

    public List<string> Errors { get; init; } = [];

    public bool IsDuplicate { get; set; }
}
