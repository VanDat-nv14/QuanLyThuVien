using Microsoft.AspNetCore.Identity;
using ThuVien.Models;

namespace ThuVien.Data
{
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(ThuVienDbContext context, UserManager<TaiKhoan> userManager, RoleManager<IdentityRole> roleManager)
        {
            // Ensure database is created
            await context.Database.EnsureCreatedAsync();

            // Create roles if they don't exist
            string[] roles = { "QuanTri", "ThuThu", "DocGia" };
            
            foreach (string role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // =============================================================
            // TÀI KHOẢN MẶC ĐỊNH CỨNG TRONG CODE - ADMIN & THỦ THƯ
            // =============================================================
            
            // 1. ADMIN CHÍNH - Quản trị viên hệ thống
            if (await userManager.FindByEmailAsync("admin@library.system") == null)
            {
                var adminUser = new TaiKhoan
                {
                    UserName = "admin@library.system",
                    Email = "admin@library.system",
                    HoTen = "Administrator",
                    VaiTro = VaiTro.QuanTri,
                    EmailConfirmed = true,
                    TrangThai = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "QuanTri");
                }
            }

            // 2. THỦ THƯ CHÍNH - Librarian  
            if (await userManager.FindByEmailAsync("librarian@library.system") == null)
            {
                var thuThuUser = new TaiKhoan
                {
                    UserName = "librarian@library.system",
                    Email = "librarian@library.system",
                    HoTen = "Thủ Thư Chính",
                    VaiTro = VaiTro.ThuThu,
                    EmailConfirmed = true,
                    TrangThai = true
                };

                var result = await userManager.CreateAsync(thuThuUser, "Librarian@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(thuThuUser, "ThuThu");

                    // Create ThuThu record
                    var thuThu = new ThuThu
                    {
                        TaiKhoanId = thuThuUser.Id,
                        MaThuThu = "LIB001",
                        SoDienThoai = "0905123456",
                        NgayVaoLam = DateTime.Now,
                        TrangThai = true
                    };
                    context.ThuThus.Add(thuThu);
                }
            }

            // 3. ADMIN BACKUP - Quản trị dự phòng
            if (await userManager.FindByEmailAsync("admin.backup@library.system") == null)
            {
                var adminBackup = new TaiKhoan
                {
                    UserName = "admin.backup@library.system",
                    Email = "admin.backup@library.system",
                    HoTen = "Admin Backup",
                    VaiTro = VaiTro.QuanTri,
                    EmailConfirmed = true,
                    TrangThai = true
                };

                var result = await userManager.CreateAsync(adminBackup, "BackupAdmin@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminBackup, "QuanTri");
                }
            }

            // 4. THỦ THƯ PHỤ - Staff Librarian
            if (await userManager.FindByEmailAsync("staff@library.system") == null)
            {
                var staffUser = new TaiKhoan
                {
                    UserName = "staff@library.system", 
                    Email = "staff@library.system",
                    HoTen = "Thủ Thư Phụ",
                    VaiTro = VaiTro.ThuThu,
                    EmailConfirmed = true,
                    TrangThai = true
                };

                var result = await userManager.CreateAsync(staffUser, "Staff@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(staffUser, "ThuThu");

                    // Create ThuThu record
                    var staffThuThu = new ThuThu
                    {
                        TaiKhoanId = staffUser.Id,
                        MaThuThu = "LIB002",
                        SoDienThoai = "0905654321",
                        NgayVaoLam = DateTime.Now,
                        TrangThai = true
                    };
                    context.ThuThus.Add(staffThuThu);
                }
            }

            // 5. ĐỘCGIA DEMO - Để test hệ thống
            if (await userManager.FindByEmailAsync("reader@library.system") == null)
            {
                var docGiaUser = new TaiKhoan
                {
                    UserName = "reader@library.system",
                    Email = "reader@library.system",
                    HoTen = "Độc Giả Demo", 
                    VaiTro = VaiTro.DocGia,
                    EmailConfirmed = true,
                    TrangThai = true
                };

                var result = await userManager.CreateAsync(docGiaUser, "Reader@2024");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(docGiaUser, "DocGia");

                    // Create DocGia record
                    var docGia = new DocGia
                    {
                        TaiKhoanId = docGiaUser.Id,
                        MaDocGia = "READ001",
                        SoDienThoai = "0908777888",
                        DiaChi = "123 Demo Street, Test City",
                        NgayDangKy = DateTime.Now,
                        TrangThai = true
                    };
                    context.DocGias.Add(docGia);
                }
            }

            // Add sample resources if none exist
            if (!context.TaiNguyens.Any())
            {
                var sampleResources = new List<TaiNguyen>
                {
                    new TaiNguyen
                    {
                        MaTaiNguyen = "TN001",
                        TenTaiNguyen = "Lập trình C# từ cơ bản đến nâng cao",
                        TacGia = "Nguyễn Văn A",
                        NhaXuatBan = "NXB Giáo dục",
                        NamXuatBan = 2023,
                        TheLoaiId = 1,
                        ISBN = "978-604-0-12345-6",
                        MoTa = "Cuốn sách hướng dẫn lập trình C# chi tiết từ cơ bản đến nâng cao",
                        SoLuongTong = 10,
                        SoLuongCoSan = 8,
                        TrangThai = true
                    },
                    new TaiNguyen
                    {
                        MaTaiNguyen = "TN002",
                        TenTaiNguyen = "Cấu trúc dữ liệu và thuật toán",
                        TacGia = "Trần Thị B",
                        NhaXuatBan = "NXB Đại học Quốc gia",
                        NamXuatBan = 2022,
                        TheLoaiId = 1,
                        ISBN = "978-604-0-12346-7",
                        MoTa = "Giáo trình về cấu trúc dữ liệu và thuật toán",
                        SoLuongTong = 15,
                        SoLuongCoSan = 12,
                        TrangThai = true
                    },
                    new TaiNguyen
                    {
                        MaTaiNguyen = "TN003",
                        TenTaiNguyen = "Truyện Kiều",
                        TacGia = "Nguyễn Du",
                        NhaXuatBan = "NXB Văn học",
                        NamXuatBan = 2020,
                        TheLoaiId = 3,
                        MoTa = "Tác phẩm văn học kinh điển của Việt Nam",
                        SoLuongTong = 20,
                        SoLuongCoSan = 15,
                        TrangThai = true
                    }
                };

                context.TaiNguyens.AddRange(sampleResources);
            }

            await context.SaveChangesAsync();
        }
    }
} 