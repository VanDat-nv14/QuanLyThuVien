using ThuVien.Models;

namespace ThuVien.Services
{
    public interface INhacNhoService
    {
        Task NhanNhacTraSachAsync();
        Task NhanNhacQuaHanAsync();
        Task GuiNhacNhoTruocHanAsync(int soNgayTruoc);
        Task CapNhatTrangThaiQuaHanAsync();
    }
} 