using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThuVien.Models
{
    public class DocGia
    {
        [Key]
        public int DocGiaId { get; set; }

        [Required]
        public string TaiKhoanId { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string MaDocGia { get; set; } = string.Empty;

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        [StringLength(200)]
        public string? DiaChi { get; set; }

        public DateTime NgayDangKy { get; set; } = DateTime.Now;

        public bool TrangThai { get; set; } = true;

        // Foreign Key
        [ForeignKey("TaiKhoanId")]
        public virtual TaiKhoan TaiKhoan { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<DangKyMuon> DangKyMuons { get; set; } = new List<DangKyMuon>();
        public virtual ICollection<LichSuMuonTra> LichSuMuonTras { get; set; } = new List<LichSuMuonTra>();
        public virtual ICollection<DatCho> DatChos { get; set; } = new List<DatCho>();
    }
} 