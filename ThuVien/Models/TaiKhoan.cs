using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class TaiKhoan : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [Required]
        public VaiTro VaiTro { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public bool TrangThai { get; set; } = true;

        public DateTime? LanDangNhapCuoi { get; set; }

        // Navigation properties
        public virtual DocGia? DocGia { get; set; }
        public virtual ThuThu? ThuThu { get; set; }
    }

    public enum VaiTro
    {
        QuanTri = 1,
        ThuThu = 2,
        DocGia = 3
    }
} 