namespace ThuVien.ViewModels
{
    public class BaoCaoIndexViewModel
    {
        public int TongSoTaiNguyen { get; set; }
        public int TongSoDocGia { get; set; }
        public int TongSoDangKy { get; set; }
        public int TongSoLichSuMuonTra { get; set; }
        public decimal TongTienPhat { get; set; }
        public int SoLuongDangMuon { get; set; }
        public int SoLuongQuaHan { get; set; }
    }

    public class ThongKeViewModel
    {
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public int TongSoDangKy { get; set; }
        public int TongSoMuonTra { get; set; }
        public decimal TongTienPhat { get; set; }
        public int SoLuongQuaHan { get; set; }
        public List<object> TaiNguyenPhổBien { get; set; } = new List<object>();
        public List<object> DocGiaTichCuc { get; set; } = new List<object>();
        public List<ThuVien.Models.TaiNguyen> TaiNguyenPhổBienChiTiet { get; set; } = new List<ThuVien.Models.TaiNguyen>();
        public List<ThuVien.Models.DocGia> DocGiaTichCucChiTiet { get; set; } = new List<ThuVien.Models.DocGia>();
    }

    public class BaoCaoFilterViewModel
    {
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
        public string? TrangThai { get; set; }
        public string? LoaiBaoCao { get; set; }
    }
} 