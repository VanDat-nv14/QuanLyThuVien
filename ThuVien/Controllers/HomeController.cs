using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.Services;
using ThuVien.ViewModels;

namespace ThuVien.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ThuVienDbContext _context;
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly ITaiNguyenService _taiNguyenService;
        private readonly IThongBaoService _thongBaoService;

        public HomeController(
            ILogger<HomeController> logger,
            ThuVienDbContext context,
            UserManager<TaiKhoan> userManager,
            ITaiNguyenService taiNguyenService,
            IThongBaoService thongBaoService)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _taiNguyenService = taiNguyenService;
            _thongBaoService = thongBaoService;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var dashboardViewModel = new DashboardViewModel();

            try
            {
                // Thống kê chung
                dashboardViewModel.TongSoTaiNguyen = _context.TaiNguyens.Count(tn => tn.TrangThai);
                dashboardViewModel.TaiNguyenCoSan = _context.TaiNguyens.Where(tn => tn.TrangThai).Sum(tn => tn.SoLuongCoSan);
                dashboardViewModel.TongSoDocGia = _context.DocGias.Count(dg => dg.TrangThai);
                dashboardViewModel.SoLuongDangMuon = _context.LichSuMuonTras.Count(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon);

                // Thống kê theo vai trò
                switch (user.VaiTro)
                {
                    case VaiTro.QuanTri:
                        dashboardViewModel.TaiNguyenSapHet = await _taiNguyenService.LayTaiNguyenSapHetAsync();
                        dashboardViewModel.DangKyChoXuLy = _context.DangKyMuons.Count(dk => dk.TrangThai == TrangThaiDangKy.ChoDuyet);
                        break;

                    case VaiTro.ThuThu:
                        dashboardViewModel.DangKyChoXuLy = _context.DangKyMuons.Count(dk => dk.TrangThai == TrangThaiDangKy.ChoDuyet);
                        dashboardViewModel.SachQuaHan = _context.LichSuMuonTras.Count(ls => 
                            ls.TrangThai == TrangThaiMuonTra.DangMuon && ls.NgayTraDuKien < DateTime.Now);
                        break;

                    case VaiTro.DocGia:
                        var docGia = _context.DocGias.FirstOrDefault(dg => dg.TaiKhoanId == user.Id);
                        if (docGia != null)
                        {
                            dashboardViewModel.SachDangMuon = _context.LichSuMuonTras
                                .Count(ls => ls.DocGiaId == docGia.DocGiaId && ls.TrangThai == TrangThaiMuonTra.DangMuon);
                            dashboardViewModel.DangKyCuaToi = _context.DangKyMuons
                                .Count(dk => dk.DocGiaId == docGia.DocGiaId && dk.TrangThai == TrangThaiDangKy.ChoDuyet);
                        }
                        break;
                }

                // Tài nguyên mới nhất
                dashboardViewModel.TaiNguyenMoiNhat = await _taiNguyenService.LayDanhSachTaiNguyenAsync(page: 1, pageSize: 8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi load dashboard");
                TempData["Error"] = "Có lỗi xảy ra khi tải dữ liệu dashboard.";
            }

            return View(dashboardViewModel);
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationAsRead([FromBody] MarkNotificationRequest request)
        {
            var result = await _thongBaoService.DanhDauDaDocAsync(request.Id);
            return Json(new { success = result });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllNotificationsAsRead()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng" });
            }

            var result = await _thongBaoService.DanhDauTatCaDaDocAsync(user.Id);
            return Json(new { success = result });
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng" });
            }

            var notifications = await _thongBaoService.LayThongBaoTaiKhoanAsync(user.Id, 1, 10);
            return Json(new { success = true, notifications = notifications });
        }

        [HttpGet]
        public async Task<IActionResult> GetUnreadNotificationCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { count = 0 });
            }

            var count = await _thongBaoService.DemThongBaoChuaDocAsync(user.Id);
            return Json(new { count = count });
        }

        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var notifications = await _thongBaoService.LayThongBaoTaiKhoanAsync(user.Id, 1, 50);
            return View(notifications);
        }

        [HttpGet]
        public async Task<IActionResult> PublicNotifications()
        {
            // Get public notifications (system announcements, library updates, etc.)
            var publicNotifications = await _thongBaoService.LayThongBaoCongKhaiAsync(1, 20);
            return View(publicNotifications);
        }

        [HttpGet]
        public async Task<IActionResult> GetPublicNotifications()
        {
            var notifications = await _thongBaoService.LayThongBaoCongKhaiAsync(1, 10);
            return Json(new { success = true, notifications = notifications });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }

    public class MarkNotificationRequest
    {
        public int Id { get; set; }
    }
}
