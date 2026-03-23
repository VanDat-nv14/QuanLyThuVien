using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class ThongBao
    {
        [Key]
        public int ThongBaoId { get; set; }

        [Required]
        public string TaiKhoanId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string TieuDe { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string NoiDung { get; set; } = string.Empty;

        [Required]
        public LoaiThongBao LoaiThongBao { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public bool DaDoc { get; set; } = false;

        public bool TrangThai { get; set; } = true;

        // Foreign Key
        public virtual TaiKhoan TaiKhoan { get; set; } = null!;
    }

    public enum LoaiThongBao
    {
        ThongTin = 1,
        CanhBao = 2,
        XacNhan = 3,
        NhacNho = 4,
        Loi = 5
    }
} 