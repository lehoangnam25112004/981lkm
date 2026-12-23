using _981lkm.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace _981lkm.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<PhongTro> PhongTros => Set<PhongTro>();
    public DbSet<HoaDonTienPhong> HoaDonTienPhongs => Set<HoaDonTienPhong>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");
            entity.HasIndex(permission => new
            {
                permission.RoleId,
                permission.ControllerName,
                permission.ActionName
            }).IsUnique();
            entity.HasOne(permission => permission.Role)
                .WithMany()
                .HasForeignKey(permission => permission.RoleId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });

        modelBuilder.Entity<PhongTro>(entity =>
        {
            entity.ToTable("PhongTro");
            entity.Property(phong => phong.DienTich).HasPrecision(18, 2);
            entity.Property(phong => phong.GiaThueThang).HasPrecision(18, 2);
        });

        modelBuilder.Entity<HoaDonTienPhong>(entity =>
        {
            entity.ToTable("HoaDonTienPhong");
            entity.Property(hoaDon => hoaDon.TienDienNuoc).HasPrecision(18, 2);
            entity.Property(hoaDon => hoaDon.TongTien).HasPrecision(18, 2);
            entity.HasOne(hoaDon => hoaDon.PhongTro)
                .WithMany(phong => phong.HoaDonTienPhongs)
                .HasForeignKey(hoaDon => hoaDon.MaPhong)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
