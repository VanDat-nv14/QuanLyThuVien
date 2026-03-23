using ThuVien.Models;

namespace ThuVien.Services
{
    public interface IThongBaoService
    {
        Task<bool> TaoThongBaoAsync(string taiKhoanId, string tieuDe, string noiDung, LoaiThongBao loaiThongBao);
        Task<bool> GuiThongBaoRealtimeAsync(string taiKhoanId, string tieuDe, string noiDung, LoaiThongBao loaiThongBao);
        Task<List<ThongBao>> LayThongBaoTaiKhoanAsync(string taiKhoanId, int page = 1, int pageSize = 10);
        Task<List<ThongBao>> LayThongBaoCongKhaiAsync(int page = 1, int pageSize = 10);
        Task<bool> DanhDauDaDocAsync(int thongBaoId);
        Task<bool> DanhDauTatCaDaDocAsync(string taiKhoanId);
        Task<int> DemThongBaoChuaDocAsync(string taiKhoanId);
    }
} 