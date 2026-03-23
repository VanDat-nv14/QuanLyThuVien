using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;

namespace ThuVien.Services
{
    public class TaiNguyenService : ITaiNguyenService
    {
        private readonly ThuVienDbContext _context;
        private readonly IThongBaoService _thongBaoService;

        public TaiNguyenService(ThuVienDbContext context, IThongBaoService thongBaoService)
        {
            _context = context;
            _thongBaoService = thongBaoService;
        }

        public async Task<List<TaiNguyen>> LayDanhSachTaiNguyenAsync(int? theLoaiId = null, string? keyword = null, int page = 1, int pageSize = 12)
        {
            var query = _context.TaiNguyens
                .Include(tn => tn.TheLoai)
                .Where(tn => tn.TrangThai);

            if (theLoaiId.HasValue)
            {
                query = query.Where(tn => tn.TheLoaiId == theLoaiId.Value);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                keyword = keyword.ToLower();
                query = query.Where(tn => 
                    tn.TenTaiNguyen.ToLower().Contains(keyword) ||
                    tn.TacGia!.ToLower().Contains(keyword) ||
                    tn.MaTaiNguyen.ToLower().Contains(keyword));
            }

            return await query
                .OrderBy(tn => tn.TenTaiNguyen)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<TaiNguyen?> LayTaiNguyenTheoIdAsync(int id)
        {
            return await _context.TaiNguyens
                .Include(tn => tn.TheLoai)
                .FirstOrDefaultAsync(tn => tn.TaiNguyenId == id && tn.TrangThai);
        }

        public async Task<bool> CapNhatSoLuongAsync(int taiNguyenId, int soLuongThayDoi)
        {
            try
            {
                var taiNguyen = await _context.TaiNguyens.FindAsync(taiNguyenId);
                if (taiNguyen == null) return false;

                taiNguyen.SoLuongCoSan += soLuongThayDoi;
                
                // Đảm bảo số lượng không âm
                if (taiNguyen.SoLuongCoSan < 0)
                {
                    taiNguyen.SoLuongCoSan = 0;
                }

                await _context.SaveChangesAsync();

                // Kiểm tra và thông báo nếu tài nguyên sắp hết
                if (taiNguyen.IsLowStock || taiNguyen.IsOutOfStock)
                {
                    await ThongBaoTaiNguyenThap(taiNguyen);
                }

                // Thông báo cho users đang đặt chỗ nếu tài nguyên có sẵn trở lại
                if (soLuongThayDoi > 0 && taiNguyen.SoLuongCoSan > 0)
                {
                    await ThongBaoTaiNguyenCoSan(taiNguyen);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> KiemTraTaiNguyenCoSanAsync(int taiNguyenId, int soLuongCanMuon)
        {
            var taiNguyen = await _context.TaiNguyens.FindAsync(taiNguyenId);
            return taiNguyen != null && taiNguyen.SoLuongCoSan >= soLuongCanMuon;
        }

        public async Task ThongBaoTaiNguyenThapAsync()
        {
            var taiNguyenThap = await LayTaiNguyenSapHetAsync();
            
            if (taiNguyenThap.Any())
            {
                // Lấy danh sách quản trị viên và thủ thư
                var nguoiQuanLy = await _context.Users
                    .Where(u => u.VaiTro == VaiTro.QuanTri || u.VaiTro == VaiTro.ThuThu)
                    .Select(u => u.Id)
                    .ToListAsync();

                foreach (var userId in nguoiQuanLy)
                {
                    var noiDung = $"Có {taiNguyenThap.Count} tài nguyên sắp hết hoặc đã hết. Vui lòng kiểm tra và bổ sung.";
                    await _thongBaoService.GuiThongBaoRealtimeAsync(userId, "Cảnh báo tài nguyên thấp", noiDung, LoaiThongBao.CanhBao);
                }
            }
        }

        public async Task<List<TaiNguyen>> LayTaiNguyenSapHetAsync()
        {
            return await _context.TaiNguyens
                .Where(tn => tn.TrangThai && tn.SoLuongCoSan <= 5)
                .Include(tn => tn.TheLoai)
                .OrderBy(tn => tn.SoLuongCoSan)
                .ToListAsync();
        }

        private async Task ThongBaoTaiNguyenThap(TaiNguyen taiNguyen)
        {
            var nguoiQuanLy = await _context.Users
                .Where(u => u.VaiTro == VaiTro.QuanTri || u.VaiTro == VaiTro.ThuThu)
                .Select(u => u.Id)
                .ToListAsync();

            var tieuDe = taiNguyen.IsOutOfStock ? "Tài nguyên đã hết" : "Tài nguyên sắp hết";
            var noiDung = $"Tài nguyên '{taiNguyen.TenTaiNguyen}' còn lại {taiNguyen.SoLuongCoSan} cuốn.";

            foreach (var userId in nguoiQuanLy)
            {
                await _thongBaoService.GuiThongBaoRealtimeAsync(userId, tieuDe, noiDung, LoaiThongBao.CanhBao);
            }
        }

        private async Task ThongBaoTaiNguyenCoSan(TaiNguyen taiNguyen)
        {
            // Lấy danh sách người đang đặt chỗ tài nguyên này
            var danhSachDatCho = await _context.DatChos
                .Where(dc => dc.TaiNguyenId == taiNguyen.TaiNguyenId && 
                           dc.TrangThai == TrangThaiDatCho.DangCho && 
                           !dc.IsExpired)
                .Include(dc => dc.DocGia)
                .OrderBy(dc => dc.NgayDatCho)
                .ToListAsync();

            foreach (var datCho in danhSachDatCho.Take(taiNguyen.SoLuongCoSan))
            {
                datCho.TrangThai = TrangThaiDatCho.DaCoSan;
                
                var noiDung = $"Tài nguyên '{taiNguyen.TenTaiNguyen}' đã có sẵn. Bạn có thể đến mượn trong 24 giờ tới.";
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    datCho.DocGia.TaiKhoanId, 
                    "Tài nguyên đã có sẵn", 
                    noiDung, 
                    LoaiThongBao.ThongTin);
            }

            await _context.SaveChangesAsync();
        }
    }
} 