using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class DangKyMuonRequest
    {
        [Required]
        public int TaiNguyenId { get; set; }

        [Required]
        public DateTime NgayMuonDuKien { get; set; }

        [Required]  
        public DateTime NgayTraDuKien { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Số lượng mượn phải từ 1 đến 5")]
        public int SoLuong { get; set; } = 1;
    }
}