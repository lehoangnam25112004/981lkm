using System.ComponentModel.DataAnnotations;

namespace _981lkm.ViewModels;

public class PhongTroFormViewModel
{
    public int MaPhong { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên phòng.")]
    [StringLength(100, ErrorMessage = "Tên phòng không được vượt quá 100 ký tự.")]
    [Display(Name = "Tên phòng")]
    public string TenPhong { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập diện tích.")]
    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Diện tích phải từ 0 trở lên.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Diện tích (m²)")]
    public decimal? DienTich { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá thuê.")]
    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Giá thuê phải từ 0 trở lên.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Giá thuê/tháng")]
    public decimal? GiaThueThang { get; set; }

    [Display(Name = "Đã cho thuê")]
    public bool TrangThaiThue { get; set; }
}
