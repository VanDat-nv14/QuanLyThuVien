using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class TraSachRequest
    {
        [Required]
        public int LichSuMuonTraId { get; set; }

        [Required]
        public int SoLuongTra { get; set; }

        [StringLength(500)]
        public string? GhiChu { get; set; }

        public bool CoPhat { get; set; } = false;

        [Range(0, 1000000)]
        public decimal? TienPhat { get; set; }
    }
} 