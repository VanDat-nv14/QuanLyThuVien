using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;

namespace ThuVien.Services
{
    public class ThongBaoService : IThongBaoService
    {
        private readonly ThuVienDbContext _context;
        private readonly IWebSocketService _webSocketService;

        public ThongBaoService(ThuVienDbContext context, IWebSocketService webSocketService)
        {
            _context = context;
            _webSocketService = webSocketService;
        }

        public async Task<bool> TaoThongBaoAsync(string taiKhoanId, string tieuDe, string noiDung, LoaiThongBao loaiThongBao)
        {
            try
            {
                var thongBao = new ThongBao
                {
                    TaiKhoanId = taiKhoanId,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    LoaiThongBao = loaiThongBao,
                    NgayTao = DateTime.Now,
                    DaDoc = false,
                    TrangThai = true
                };

                _context.ThongBaos.Add(thongBao);
                await _context.SaveChangesAsync();

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> GuiThongBaoRealtimeAsync(string taiKhoanId, string tieuDe, string noiDung, LoaiThongBao loaiThongBao)
        {
            // Lưu vào database
            var result = await TaoThongBaoAsync(taiKhoanId, tieuDe, noiDung, loaiThongBao);
            
            if (result)
            {
                // Gửi realtime notification
                var notification = new
                {
                    tieuDe = tieuDe,
                    noiDung = noiDung,
                    loaiThongBao = loaiThongBao.ToString(),
                    ngayTao = DateTime.Now,
                    icon = GetIconByLoaiThongBao(loaiThongBao),
                    color = GetColorByLoaiThongBao(loaiThongBao)
                };

                await _webSocketService.SendNotificationAsync(taiKhoanId, notification);
            }

            return result;
        }

        public async Task<List<ThongBao>> LayThongBaoTaiKhoanAsync(string taiKhoanId, int page = 1, int pageSize = 10)
        {
            return await _context.ThongBaos
                .Where(tb => tb.TaiKhoanId == taiKhoanId && tb.TrangThai)
                .OrderByDescending(tb => tb.NgayTao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<List<ThongBao>> LayThongBaoCongKhaiAsync(int page = 1, int pageSize = 10)
        {
            // Lấy thông báo công khai (system notifications, library announcements)
            // Có thể là thông báo cho tất cả hoặc thông báo hệ thống
            return await _context.ThongBaos
                .Where(tb => tb.TrangThai && (tb.TaiKhoanId == null || tb.TaiKhoanId == ""))
                .OrderByDescending(tb => tb.NgayTao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<bool> DanhDauDaDocAsync(int thongBaoId)
        {
            try
            {
                var thongBao = await _context.ThongBaos.FindAsync(thongBaoId);
                if (thongBao != null)
                {
                    thongBao.DaDoc = true;
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<int> DemThongBaoChuaDocAsync(string taiKhoanId)
        {
            return await _context.ThongBaos
                .Where(tb => tb.TaiKhoanId == taiKhoanId && !tb.DaDoc && tb.TrangThai)
                .CountAsync();
        }

        public async Task<bool> DanhDauTatCaDaDocAsync(string taiKhoanId)
        {
            try
            {
                var thongBaos = await _context.ThongBaos
                    .Where(tb => tb.TaiKhoanId == taiKhoanId && !tb.DaDoc && tb.TrangThai)
                    .ToListAsync();

                foreach (var thongBao in thongBaos)
                {
                    thongBao.DaDoc = true;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string GetIconByLoaiThongBao(LoaiThongBao loaiThongBao)
        {
            return loaiThongBao switch
            {
                LoaiThongBao.ThongTin => "fas fa-info-circle",
                LoaiThongBao.CanhBao => "fas fa-exclamation-triangle",
                LoaiThongBao.XacNhan => "fas fa-check-circle",
                LoaiThongBao.NhacNho => "fas fa-bell",
                LoaiThongBao.Loi => "fas fa-times-circle",
                _ => "fas fa-info-circle"
            };
        }

        private string GetColorByLoaiThongBao(LoaiThongBao loaiThongBao)
        {
            return loaiThongBao switch
            {
                LoaiThongBao.ThongTin => "primary",
                LoaiThongBao.CanhBao => "warning",
                LoaiThongBao.XacNhan => "success",
                LoaiThongBao.NhacNho => "info",
                LoaiThongBao.Loi => "danger",
                _ => "primary"
            };
        }
    }
} 