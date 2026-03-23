using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;

namespace ThuVien.Services
{
    public class NhacNhoService : INhacNhoService
    {
        private readonly ThuVienDbContext _context;
        private readonly IThongBaoService _thongBaoService;

        public NhacNhoService(ThuVienDbContext context, IThongBaoService thongBaoService)
        {
            _context = context;
            _thongBaoService = thongBaoService;
        }

        public async Task NhanNhacTraSachAsync()
        {
            var today = DateTime.Today;
            var dangKyQuaHan = await _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .Where(dk => dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                             dk.NgayTraDuKien.Date <= today)
                .ToListAsync();

            foreach (var dangKy in dangKyQuaHan)
            {
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    dangKy.DocGia.TaiKhoanId,
                    "Nhắc nhở trả sách",
                    $"Sách '{dangKy.TaiNguyen.TenTaiNguyen}' cần được trả trước ngày {dangKy.NgayTraDuKien:dd/MM/yyyy}",
                    LoaiThongBao.NhacNho
                );
            }
        }

        public async Task NhanNhacQuaHanAsync()
        {
            var today = DateTime.Today;
            var dangKyQuaHan = await _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .Where(dk => dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                             dk.NgayTraDuKien.Date < today)
                .ToListAsync();

            foreach (var dangKy in dangKyQuaHan)
            {
                var soNgayQuaHan = (today - dangKy.NgayTraDuKien.Date).Days;
                var tienPhat = soNgayQuaHan * 5000; // 5000 VNĐ/ngày

                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    dangKy.DocGia.TaiKhoanId,
                    "Sách đã quá hạn",
                    $"Sách '{dangKy.TaiNguyen.TenTaiNguyen}' đã quá hạn {soNgayQuaHan} ngày. Phí phạt: {tienPhat:N0} VNĐ",
                    LoaiThongBao.CanhBao
                );

                // Cập nhật trạng thái qua hạn
                dangKy.TrangThai = TrangThaiDangKy.QuaHan;
            }

            await _context.SaveChangesAsync();
        }

        public async Task GuiNhacNhoTruocHanAsync(int soNgayTruoc)
        {
            var ngayNhacNho = DateTime.Today.AddDays(soNgayTruoc);
            var dangKyCanNhacNho = await _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .Where(dk => dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                             dk.NgayTraDuKien.Date == ngayNhacNho)
                .ToListAsync();

            foreach (var dangKy in dangKyCanNhacNho)
            {
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    dangKy.DocGia.TaiKhoanId,
                    "Nhắc nhở trả sách",
                    $"Sách '{dangKy.TaiNguyen.TenTaiNguyen}' cần được trả vào ngày mai ({dangKy.NgayTraDuKien:dd/MM/yyyy})",
                    LoaiThongBao.NhacNho
                );
            }
        }

        public async Task CapNhatTrangThaiQuaHanAsync()
        {
            var today = DateTime.Today;
            var dangKyQuaHan = await _context.DangKyMuons
                .Where(dk => dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                             dk.NgayTraDuKien.Date < today)
                .ToListAsync();

            foreach (var dangKy in dangKyQuaHan)
            {
                dangKy.TrangThai = TrangThaiDangKy.QuaHan;
            }

            await _context.SaveChangesAsync();
        }
    }
} 