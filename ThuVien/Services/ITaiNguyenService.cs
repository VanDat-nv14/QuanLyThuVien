using ThuVien.Models;

namespace ThuVien.Services
{
    public interface ITaiNguyenService
    {
        Task<List<TaiNguyen>> LayDanhSachTaiNguyenAsync(int? theLoaiId = null, string? keyword = null, int page = 1, int pageSize = 12);
        Task<TaiNguyen?> LayTaiNguyenTheoIdAsync(int id);
        Task<bool> CapNhatSoLuongAsync(int taiNguyenId, int soLuongThayDoi);
        Task<bool> KiemTraTaiNguyenCoSanAsync(int taiNguyenId, int soLuongCanMuon);
        Task ThongBaoTaiNguyenThapAsync();
        Task<List<TaiNguyen>> LayTaiNguyenSapHetAsync();
    }
} 