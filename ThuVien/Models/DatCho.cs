using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThuVien.Models
{
    public class DatCho
    {
        [Key]
        public int DatChoId { get; set; }

        [Required]
        public int DocGiaId { get; set; }

        [Required]
        public int TaiNguyenId { get; set; }

        public DateTime NgayDatCho { get; set; } = DateTime.Now;

        public DateTime NgayHetHan { get; set; }

        [Required]
        public TrangThaiDatCho TrangThai { get; set; } = TrangThaiDatCho.DangCho;

        [StringLength(500)]
        public string? GhiChu { get; set; }

        // Foreign Keys
        [ForeignKey("DocGiaId")]
        public virtual DocGia DocGia { get; set; } = null!;

        [ForeignKey("TaiNguyenId")]
        public virtual TaiNguyen TaiNguyen { get; set; } = null!;

        // Helper properties
        public bool IsExpired => DateTime.Now > NgayHetHan;
    }

    public enum TrangThaiDatCho
    {
        DangCho = 1,
        DaCoSan = 2,
        DaHuy = 3,
        HetHan = 4
    }
} 