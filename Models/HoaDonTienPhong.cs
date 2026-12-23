using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace _981lkm.Models;

public class HoaDonTienPhong
{
    [Key]
    [Display(Name = "Mã hóa đơn")]
    public int MaHoaDon { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "Người đại diện thuê")]
    public string TenNguoiDaiDienThue { get; set; } = string.Empty;

    [Display(Name = "Tháng thu")]
    public DateOnly ThangThu { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Tiền điện nước")]
    public decimal TienDienNuoc { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Tổng tiền")]
    public decimal TongTien { get; set; }

    [ForeignKey(nameof(PhongTro))]
    [Display(Name = "Phòng trọ")]
    public int MaPhong { get; set; }

    public PhongTro PhongTro { get; set; } = null!;
}
