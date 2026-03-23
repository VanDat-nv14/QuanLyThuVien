using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class TaiNguyen
    {
        [Key]
        public int TaiNguyenId { get; set; }

        [StringLength(50)]
        public string MaTaiNguyen { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string TenTaiNguyen { get; set; } = string.Empty;

        [StringLength(100)]
        public string? TacGia { get; set; }

        [StringLength(50)]
        public string? NhaXuatBan { get; set; }

        public int? NamXuatBan { get; set; }

        [Required]
        public int TheLoaiId { get; set; }

        [StringLength(20)]
        public string? ISBN { get; set; }

        [StringLength(500)]
        public string? MoTa { get; set; }

        [Required]
        public int SoLuongTong { get; set; }

        [Required]
        public int SoLuongCoSan { get; set; }

        public string? HinhAnh { get; set; }

        public DateTime NgayThem { get; set; } = DateTime.Now;

        public bool TrangThai { get; set; } = true;

        // Foreign Key
        public virtual TheLoai? TheLoai { get; set; }

        // Navigation properties
        public virtual ICollection<DangKyMuon> DangKyMuons { get; set; } = new List<DangKyMuon>();
        public virtual ICollection<LichSuMuonTra> LichSuMuonTras { get; set; } = new List<LichSuMuonTra>();
        public virtual ICollection<DatCho> DatChos { get; set; } = new List<DatCho>();

        // Helper properties
        public bool IsAvailable => SoLuongCoSan > 0;
        public bool IsLowStock => SoLuongCoSan <= 5 && SoLuongCoSan > 0;
        public bool IsOutOfStock => SoLuongCoSan == 0;
    }
} 