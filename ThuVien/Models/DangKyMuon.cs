using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThuVien.Models
{
    public class DangKyMuon
    {
        [Key]
        public int DangKyMuonId { get; set; }

        [Required]
        public int DocGiaId { get; set; }

        [Required]
        public int TaiNguyenId { get; set; }

        public int? ThuThuXuLyId { get; set; }

        [Required]
        public int SoLuong { get; set; } = 1;

        public DateTime NgayDangKy { get; set; } = DateTime.Now;

        public DateTime NgayMuonDuKien { get; set; }

        public DateTime NgayTraDuKien { get; set; }

        public DateTime? NgayXuLy { get; set; }

        [Required]
        public TrangThaiDangKy TrangThai { get; set; } = TrangThaiDangKy.ChoDuyet;

        [StringLength(500)]
        public string? GhiChu { get; set; }

        // Thêm trường cho hệ thống thời gian thực
        public DateTime? NgayNhanSach { get; set; }

        public bool DaNhanSach { get; set; } = false;

        public string? LyDoTuChoi { get; set; }

        // Foreign Keys
        [ForeignKey("DocGiaId")]
        public virtual DocGia DocGia { get; set; } = null!;

        [ForeignKey("TaiNguyenId")]
        public virtual TaiNguyen TaiNguyen { get; set; } = null!;

        [ForeignKey("ThuThuXuLyId")]
        public virtual ThuThu? ThuThuXuLy { get; set; }

        // Helper properties
        public bool IsOverdue => DateTime.Now > NgayTraDuKien && TrangThai == TrangThaiDangKy.DaDuyet;
        public int DaysOverdue => IsOverdue ? (DateTime.Now - NgayTraDuKien).Days : 0;
        public bool CanCancel => TrangThai == TrangThaiDangKy.ChoDuyet;
        public bool CanReceive => TrangThai == TrangThaiDangKy.DaDuyet && !DaNhanSach;
    }

    public enum TrangThaiDangKy
    {
        ChoDuyet = 1,
        DaDuyet = 2,
        DaTuChoi = 3,
        DaHuy = 4,
        DaChoMuon = 5,
        DaNhanSach = 6,
        QuaHan = 7
    }
} 