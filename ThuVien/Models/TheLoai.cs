using System.ComponentModel.DataAnnotations;

namespace ThuVien.Models
{
    public class TheLoai
    {
        [Key]
        public int TheLoaiId { get; set; }

        [Required]
        [StringLength(100)]
        public string TenTheLoai { get; set; } = string.Empty;

        [StringLength(300)]
        public string? MoTa { get; set; }

        public bool TrangThai { get; set; } = true;

        // Navigation properties
        public virtual ICollection<TaiNguyen> TaiNguyens { get; set; } = new List<TaiNguyen>();
    }
} 