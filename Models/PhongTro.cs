using System.ComponentModel.DataAnnotations;

namespace _981lkm.Models;

public class PhongTro
{
    [Key]
    [Display(Name = "Mã phòng")]
    public int MaPhong { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Tên phòng")]
    public string TenPhong { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Diện tích")]
    public decimal DienTich { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    [Display(Name = "Giá thuê/tháng")]
    public decimal GiaThueThang { get; set; }

    [Display(Name = "Đã cho thuê")]
    public bool TrangThaiThue { get; set; }

    public ICollection<HoaDonTienPhong> HoaDonTienPhongs { get; set; } = new List<HoaDonTienPhong>();
}
