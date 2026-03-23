using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThuVien.Models
{
    public class LichSuMuonTra
    {
        [Key]
        public int LichSuId { get; set; }

        [Required]
        public int DocGiaId { get; set; }

        [Required]
        public int TaiNguyenId { get; set; }

        public int? ThuThuChoMuonId { get; set; }

        public int? ThuThuNhanTraId { get; set; }

        [Required]
        public int SoLuong { get; set; }

        public DateTime NgayMuon { get; set; }

        public DateTime NgayTraDuKien { get; set; }

        public DateTime? NgayTraThucTe { get; set; }

        [Required]
        public TrangThaiMuonTra TrangThai { get; set; } = TrangThaiMuonTra.DangMuon;

        [Column(TypeName = "decimal(10,2)")]
        public decimal? TienPhat { get; set; }

        [StringLength(500)]
        public string? GhiChu { get; set; }

        // Foreign Keys
        [ForeignKey("DocGiaId")]
        public virtual DocGia DocGia { get; set; } = null!;

        [ForeignKey("TaiNguyenId")]
        public virtual TaiNguyen TaiNguyen { get; set; } = null!;

        [ForeignKey("ThuThuChoMuonId")]
        public virtual ThuThu? ThuThuChoMuon { get; set; }

        [ForeignKey("ThuThuNhanTraId")]
        public virtual ThuThu? ThuThuNhanTra { get; set; }

        // Helper properties
        public bool IsOverdue => NgayTraThucTe == null && DateTime.Now > NgayTraDuKien;
        public int DaysOverdue => IsOverdue ? (DateTime.Now - NgayTraDuKien).Days : 0;
    }

    public enum TrangThaiMuonTra
    {
        DangMuon = 1,
        DaTra = 2,
        QuaHan = 3,
        MatSach = 4
    }
} 