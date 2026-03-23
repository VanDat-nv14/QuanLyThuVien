using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThuVien.Models
{
    public class ThuThu
    {
        [Key]
        public int ThuThuId { get; set; }

        [Required]
        public string TaiKhoanId { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string MaThuThu { get; set; } = string.Empty;

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        public DateTime NgayVaoLam { get; set; } = DateTime.Now;

        public bool TrangThai { get; set; } = true;

        // Foreign Key
        [ForeignKey("TaiKhoanId")]
        public virtual TaiKhoan TaiKhoan { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<DangKyMuon> DangKyMuonsXuLy { get; set; } = new List<DangKyMuon>();
        public virtual ICollection<LichSuMuonTra> LichSuMuonTrasXuLy { get; set; } = new List<LichSuMuonTra>();
    }
} 