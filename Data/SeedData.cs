using _981lkm.Models;
using Microsoft.EntityFrameworkCore;

namespace _981lkm.Data;

public static class SeedData
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, ILogger logger)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        if (await dbContext.PhongTros.AnyAsync() || await dbContext.HoaDonTienPhongs.AnyAsync())
        {
            logger.LogInformation("Bỏ qua dữ liệu mẫu vì dữ liệu phòng trọ hoặc hóa đơn đã tồn tại.");
            await transaction.CommitAsync();
            return;
        }

        var phong101 = new PhongTro
        {
            TenPhong = "Phòng 101",
            DienTich = 20m,
            GiaThueThang = 2500000m,
            TrangThaiThue = true,
            HoaDonTienPhongs =
            [
                new HoaDonTienPhong
                {
                    TenNguoiDaiDienThue = "Người thuê A",
                    ThangThu = new DateOnly(2026, 11, 1),
                    TienDienNuoc = 350000m,
                    TongTien = 2850000m
                },
                new HoaDonTienPhong
                {
                    TenNguoiDaiDienThue = "Người thuê A",
                    ThangThu = new DateOnly(2026, 12, 1),
                    TienDienNuoc = 400000m,
                    TongTien = 2900000m
                }
            ]
        };
        var phong102 = new PhongTro
        {
            TenPhong = "Phòng 102",
            DienTich = 25m,
            GiaThueThang = 3000000m,
            TrangThaiThue = true,
            HoaDonTienPhongs =
            [
                new HoaDonTienPhong
                {
                    TenNguoiDaiDienThue = "Người thuê B",
                    ThangThu = new DateOnly(2026, 12, 1),
                    TienDienNuoc = 450000m,
                    TongTien = 3450000m
                }
            ]
        };
        var phong103 = new PhongTro
        {
            TenPhong = "Phòng 103",
            DienTich = 18m,
            GiaThueThang = 2200000m,
            TrangThaiThue = false
        };

        dbContext.PhongTros.AddRange(phong101, phong102, phong103);
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        logger.LogInformation("Đã tạo dữ liệu mẫu cho phòng trọ và hóa đơn tiền phòng.");
    }
}
