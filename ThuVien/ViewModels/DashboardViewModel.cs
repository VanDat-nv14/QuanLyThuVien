using ThuVien.Models;

namespace ThuVien.ViewModels
{
    public class DashboardViewModel
    {
        // Thống kê chung
        public int TongSoTaiNguyen { get; set; }
        public int TaiNguyenCoSan { get; set; }
        public int TongSoDocGia { get; set; }
        public int SoLuongDangMuon { get; set; }

        // Thống kê cho Quản trị/Thủ thư
        public int DangKyChoXuLy { get; set; }
        public int SachQuaHan { get; set; }
        public List<TaiNguyen> TaiNguyenSapHet { get; set; } = new List<TaiNguyen>();

        // Thống kê cho Độc giả
        public int SachDangMuon { get; set; }
        public int DangKyCuaToi { get; set; }

        // Thông báo
        public List<ThongBao> ThongBaoMoiNhat { get; set; } = new List<ThongBao>();
        public int SoThongBaoChuaDoc { get; set; }

        // Tài nguyên mới nhất
        public List<TaiNguyen> TaiNguyenMoiNhat { get; set; } = new List<TaiNguyen>();
    }
} 