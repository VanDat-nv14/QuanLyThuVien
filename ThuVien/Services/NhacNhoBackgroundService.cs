using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ThuVien.Services
{
    public class NhacNhoBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NhacNhoBackgroundService> _logger;
        private readonly TimeSpan _period = TimeSpan.FromMinutes(30); // Chạy mỗi 30 phút

        public NhacNhoBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<NhacNhoBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var nhacNhoService = scope.ServiceProvider.GetRequiredService<INhacNhoService>();

                    // Cập nhật trạng thái qua hạn
                    await nhacNhoService.CapNhatTrangThaiQuaHanAsync();

                    // Gửi nhắc nhở cho sách sắp đến hạn (1 ngày trước)
                    await nhacNhoService.GuiNhacNhoTruocHanAsync(1);

                    // Gửi nhắc nhở cho sách đã đến hạn
                    await nhacNhoService.NhanNhacTraSachAsync();

                    // Gửi nhắc nhở cho sách quá hạn
                    await nhacNhoService.NhanNhacQuaHanAsync();

                    _logger.LogInformation("Đã chạy nhắc nhở trả sách tự động");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi chạy nhắc nhở trả sách tự động");
                }

                await Task.Delay(_period, stoppingToken);
            }
        }


    }
} 