using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace _981lkm.ViewModels;

public class HoaDonTienPhongFormViewModel
{
    public int MaHoaDon { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên người đại diện thuê.")]
    [StringLength(150, ErrorMessage = "Tên người đại diện thuê không được vượt quá 150 ký tự.")]
    [Display(Name = "Người đại diện thuê")]
    public string TenNguoiDaiDienThue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn tháng thu.")]
    [RegularExpression(@"^(?!0000)[0-9]{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Tháng thu không hợp lệ.")]
    [Display(Name = "Tháng thu")]
    public string ThangThu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiền điện nước.")]
    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Tiền điện nước phải từ 0 trở lên.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Tiền điện nước")]
    public decimal? TienDienNuoc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tổng tiền.")]
    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Tổng tiền phải từ 0 trở lên.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Tổng tiền")]
    public decimal? TongTien { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phòng trọ.")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phòng trọ.")]
    [Display(Name = "Phòng trọ")]
    public int? MaPhong { get; set; }

    public IReadOnlyList<SelectListItem> PhongOptions { get; set; } = [];
}
