using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.ViewModels;
using Microsoft.Extensions.Logging;

namespace ThuVien.Controllers
{
    [Authorize(Roles = "QuanTri,ThuThu")]
    public class BaoCaoController : Controller
    {
        private readonly ThuVienDbContext _context;
        private readonly ILogger<BaoCaoController> _logger;

        public BaoCaoController(ThuVienDbContext context, ILogger<BaoCaoController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: BaoCao
        [ResponseCache(Duration = 300)] // Cache for 5 minutes
        public async Task<IActionResult> Index()
        {
            try
            {
                var viewModel = new BaoCaoIndexViewModel
                {
                    TongSoTaiNguyen = await _context.TaiNguyens.CountAsync(),
                    TongSoDocGia = await _context.DocGias.CountAsync(),
                    TongSoDangKy = await _context.DangKyMuons.CountAsync(),
                    TongSoLichSuMuonTra = await _context.LichSuMuonTras.CountAsync(),
                    TongTienPhat = await _context.LichSuMuonTras.Where(ls => ls.TienPhat.HasValue).SumAsync(ls => ls.TienPhat ?? 0),
                    SoLuongDangMuon = await _context.LichSuMuonTras.Where(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon).CountAsync(),
                    SoLuongQuaHan = await _context.LichSuMuonTras.Where(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon && ls.NgayTraDuKien < DateTime.Now).CountAsync()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải dữ liệu báo cáo tổng quan");
                TempData["Error"] = "Có lỗi xảy ra khi tải dữ liệu báo cáo. Vui lòng thử lại sau.";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: BaoCao/TaiNguyen
        public async Task<IActionResult> TaiNguyen(DateTime? tuNgay, DateTime? denNgay)
        {
            try
            {
                // Validate date range
                if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
                {
                    TempData["Error"] = "Ngày bắt đầu không thể lớn hơn ngày kết thúc.";
                    return RedirectToAction(nameof(Index));
                }

                // Limit date range to prevent abuse
                var maxDateRange = DateTime.Now.AddYears(-10);
                if (tuNgay.HasValue && tuNgay.Value < maxDateRange)
                {
                    tuNgay = maxDateRange;
                }

                var query = _context.TaiNguyens
                    .Include(tn => tn.TheLoai)
                    .AsQueryable();

                if (tuNgay.HasValue)
                {
                    query = query.Where(tn => tn.NgayThem >= tuNgay.Value);
                }

                if (denNgay.HasValue)
                {
                    query = query.Where(tn => tn.NgayThem <= denNgay.Value);
                }

                var taiNguyens = await query
                    .OrderByDescending(tn => tn.NgayThem)
                    .ToListAsync();

                ViewBag.TuNgay = tuNgay;
                ViewBag.DenNgay = denNgay;

                return View(taiNguyens);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải báo cáo tài nguyên");
                TempData["Error"] = "Có lỗi xảy ra khi tải báo cáo tài nguyên.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: BaoCao/DangKy
        public async Task<IActionResult> DangKy(DateTime? tuNgay, DateTime? denNgay, TrangThaiDangKy? trangThai)
        {
            try
            {
                // Validate date range
                if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
                {
                    TempData["Error"] = "Ngày bắt đầu không thể lớn hơn ngày kết thúc.";
                    return RedirectToAction(nameof(Index));
                }

                // Limit date range to prevent abuse
                var maxDateRange = DateTime.Now.AddYears(-10);
                if (tuNgay.HasValue && tuNgay.Value < maxDateRange)
                {
                    tuNgay = maxDateRange;
                }

                var query = _context.DangKyMuons
                    .Include(dk => dk.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(dk => dk.TaiNguyen)
                    .ThenInclude(tn => tn.TheLoai)
                    .Include(dk => dk.ThuThuXuLy)
                    .ThenInclude(tt => tt!.TaiKhoan)
                    .AsQueryable();

                if (tuNgay.HasValue)
                {
                    query = query.Where(dk => dk.NgayDangKy >= tuNgay.Value);
                }

                if (denNgay.HasValue)
                {
                    query = query.Where(dk => dk.NgayDangKy <= denNgay.Value);
                }

                if (trangThai.HasValue)
                {
                    query = query.Where(dk => dk.TrangThai == trangThai.Value);
                }

                var dangKys = await query
                    .OrderByDescending(dk => dk.NgayDangKy)
                    .ToListAsync();

                ViewBag.TuNgay = tuNgay;
                ViewBag.DenNgay = denNgay;
                ViewBag.TrangThai = trangThai;

                return View(dangKys);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải báo cáo đăng ký");
                TempData["Error"] = "Có lỗi xảy ra khi tải báo cáo đăng ký.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: BaoCao/LichSuMuonTra
        public async Task<IActionResult> LichSuMuonTra(DateTime? tuNgay, DateTime? denNgay, TrangThaiMuonTra? trangThai)
        {
            try
            {
                // Validate date range
                if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
                {
                    TempData["Error"] = "Ngày bắt đầu không thể lớn hơn ngày kết thúc.";
                    return RedirectToAction(nameof(Index));
                }

                // Limit date range to prevent abuse
                var maxDateRange = DateTime.Now.AddYears(-10);
                if (tuNgay.HasValue && tuNgay.Value < maxDateRange)
                {
                    tuNgay = maxDateRange;
                }

                var query = _context.LichSuMuonTras
                    .Include(ls => ls.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(ls => ls.TaiNguyen)
                    .ThenInclude(tn => tn.TheLoai)
                    .Include(ls => ls.ThuThuChoMuon)
                    .ThenInclude(tt => tt!.TaiKhoan)
                    .Include(ls => ls.ThuThuNhanTra)
                    .ThenInclude(tt => tt!.TaiKhoan)
                    .AsQueryable();

                if (tuNgay.HasValue)
                {
                    query = query.Where(ls => ls.NgayMuon >= tuNgay.Value);
                }

                if (denNgay.HasValue)
                {
                    query = query.Where(ls => ls.NgayMuon <= denNgay.Value);
                }

                if (trangThai.HasValue)
                {
                    query = query.Where(ls => ls.TrangThai == trangThai.Value);
                }

                var lichSus = await query
                    .OrderByDescending(ls => ls.NgayMuon)
                    .ToListAsync();

                ViewBag.TuNgay = tuNgay;
                ViewBag.DenNgay = denNgay;
                ViewBag.TrangThai = trangThai;

                return View(lichSus);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải báo cáo lịch sử mượn trả");
                TempData["Error"] = "Có lỗi xảy ra khi tải báo cáo lịch sử mượn trả.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: BaoCao/ThongKe
        public async Task<IActionResult> ThongKe(DateTime? tuNgay, DateTime? denNgay)
        {
            try
            {
                // Validate date range
                if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
                {
                    TempData["Error"] = "Ngày bắt đầu không thể lớn hơn ngày kết thúc.";
                    return RedirectToAction(nameof(Index));
                }

                var startDate = tuNgay ?? DateTime.Now.AddMonths(-1);
                var endDate = denNgay ?? DateTime.Now;

                var viewModel = new ThongKeViewModel
                {
                    TuNgay = startDate,
                    DenNgay = endDate,
                    TongSoDangKy = await _context.DangKyMuons
                        .Where(dk => dk.NgayDangKy >= startDate && dk.NgayDangKy <= endDate)
                        .CountAsync(),
                    TongSoMuonTra = await _context.LichSuMuonTras
                        .Where(ls => ls.NgayMuon >= startDate && ls.NgayMuon <= endDate)
                        .CountAsync(),
                    TongTienPhat = await _context.LichSuMuonTras
                        .Where(ls => ls.TienPhat.HasValue && ls.NgayTraThucTe >= startDate && ls.NgayTraThucTe <= endDate)
                        .SumAsync(ls => ls.TienPhat ?? 0),
                    SoLuongQuaHan = await _context.LichSuMuonTras
                        .Where(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon && ls.NgayTraDuKien < DateTime.Now)
                        .CountAsync(),
                    TaiNguyenPhổBien = await _context.LichSuMuonTras
                        .Where(ls => ls.NgayMuon >= startDate && ls.NgayMuon <= endDate)
                        .GroupBy(ls => ls.TaiNguyenId)
                        .Select(g => new { TaiNguyenId = g.Key, SoLanMuon = g.Count() })
                        .OrderByDescending(x => x.SoLanMuon)
                        .Take(10)
                        .Cast<object>()
                        .ToListAsync(),
                    DocGiaTichCuc = await _context.LichSuMuonTras
                        .Where(ls => ls.NgayMuon >= startDate && ls.NgayMuon <= endDate)
                        .GroupBy(ls => ls.DocGiaId)
                        .Select(g => new { DocGiaId = g.Key, SoLanMuon = g.Count() })
                        .OrderByDescending(x => x.SoLanMuon)
                        .Take(10)
                        .Cast<object>()
                        .ToListAsync()
                };

                // Lấy thông tin chi tiết cho tài nguyên phổ biến
                var taiNguyenIds = viewModel.TaiNguyenPhổBien.Select(x => (int)x.GetType().GetProperty("TaiNguyenId").GetValue(x)).ToList();
                viewModel.TaiNguyenPhổBienChiTiet = await _context.TaiNguyens
                    .Where(tn => taiNguyenIds.Contains(tn.TaiNguyenId))
                    .Include(tn => tn.TheLoai)
                    .ToListAsync();

                // Lấy thông tin chi tiết cho độc giả tích cực
                var docGiaIds = viewModel.DocGiaTichCuc.Select(x => (int)x.GetType().GetProperty("DocGiaId").GetValue(x)).ToList();
                viewModel.DocGiaTichCucChiTiet = await _context.DocGias
                    .Where(dg => docGiaIds.Contains(dg.DocGiaId))
                    .Include(dg => dg.TaiKhoan)
                    .ToListAsync();

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải báo cáo thống kê");
                TempData["Error"] = "Có lỗi xảy ra khi tải báo cáo thống kê.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: BaoCao/XuatBaoCao
        public async Task<IActionResult> XuatBaoCao(string loaiBaoCao, DateTime? tuNgay, DateTime? denNgay)
        {
            try
            {
                if (string.IsNullOrEmpty(loaiBaoCao))
                {
                    TempData["Error"] = "Loại báo cáo không hợp lệ.";
                    return RedirectToAction(nameof(Index));
                }

                switch (loaiBaoCao.ToLower())
                {
                    case "tainguyen":
                        return await XuatBaoCaoTaiNguyen(tuNgay, denNgay);
                    case "dangky":
                        return await XuatBaoCaoDangKy(tuNgay, denNgay);
                    case "lichsumuontra":
                        return await XuatBaoCaoLichSuMuonTra(tuNgay, denNgay);
                    case "thongke":
                        return await XuatBaoCaoThongKe(tuNgay, denNgay);
                    default:
                        TempData["Error"] = "Loại báo cáo không được hỗ trợ.";
                        return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất báo cáo {LoaiBaoCao}", loaiBaoCao);
                TempData["Error"] = "Có lỗi xảy ra khi xuất báo cáo.";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<IActionResult> XuatBaoCaoTaiNguyen(DateTime? tuNgay, DateTime? denNgay)
        {
            var query = _context.TaiNguyens
                .Include(tn => tn.TheLoai)
                .AsQueryable();

            if (tuNgay.HasValue)
                query = query.Where(tn => tn.NgayThem >= tuNgay.Value);
            if (denNgay.HasValue)
                query = query.Where(tn => tn.NgayThem <= denNgay.Value);

            var data = await query.OrderByDescending(tn => tn.NgayThem).ToListAsync();

            // Tạo file Excel hoặc CSV
            var fileName = $"BaoCaoTaiNguyen_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            Response.Headers.Add("Content-Disposition", $"attachment; filename={fileName}");
            Response.ContentType = "text/csv";

            using var writer = new StreamWriter(Response.Body);
            await writer.WriteLineAsync("Mã TN,Tên tài nguyên,Tác giả,Thể loại,NXB,Năm XB,Số lượng tổng,Số lượng có sẵn,Trạng thái,Ngày thêm");

            foreach (var tn in data)
            {
                await writer.WriteLineAsync($"{tn.MaTaiNguyen},{tn.TenTaiNguyen},{tn.TacGia},{tn.TheLoai?.TenTheLoai ?? "N/A"},{tn.NhaXuatBan},{tn.NamXuatBan},{tn.SoLuongTong},{tn.SoLuongCoSan},{(tn.TrangThai ? "Hoạt động" : "Không hoạt động")},{tn.NgayThem:dd/MM/yyyy}");
            }

            return new EmptyResult();
        }

        private async Task<IActionResult> XuatBaoCaoDangKy(DateTime? tuNgay, DateTime? denNgay)
        {
            var query = _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .AsQueryable();

            if (tuNgay.HasValue)
                query = query.Where(dk => dk.NgayDangKy >= tuNgay.Value);
            if (denNgay.HasValue)
                query = query.Where(dk => dk.NgayDangKy <= denNgay.Value);

            var data = await query.OrderByDescending(dk => dk.NgayDangKy).ToListAsync();

            var fileName = $"BaoCaoDangKy_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            Response.Headers.Add("Content-Disposition", $"attachment; filename={fileName}");
            Response.ContentType = "text/csv";

            using var writer = new StreamWriter(Response.Body);
            await writer.WriteLineAsync("Mã đăng ký,Độc giả,Tài nguyên,Số lượng,Ngày đăng ký,Ngày mượn dự kiến,Ngày trả dự kiến,Trạng thái");

            foreach (var dk in data)
            {
                await writer.WriteLineAsync($"{dk.DangKyMuonId},{dk.DocGia.TaiKhoan.HoTen},{dk.TaiNguyen.TenTaiNguyen},{dk.SoLuong},{dk.NgayDangKy:dd/MM/yyyy},{dk.NgayMuonDuKien:dd/MM/yyyy},{dk.NgayTraDuKien:dd/MM/yyyy},{dk.TrangThai}");
            }

            return new EmptyResult();
        }

        private async Task<IActionResult> XuatBaoCaoLichSuMuonTra(DateTime? tuNgay, DateTime? denNgay)
        {
            var query = _context.LichSuMuonTras
                .Include(ls => ls.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(ls => ls.TaiNguyen)
                .AsQueryable();

            if (tuNgay.HasValue)
                query = query.Where(ls => ls.NgayMuon >= tuNgay.Value);
            if (denNgay.HasValue)
                query = query.Where(ls => ls.NgayMuon <= denNgay.Value);

            var data = await query.OrderByDescending(ls => ls.NgayMuon).ToListAsync();

            var fileName = $"BaoCaoLichSuMuonTra_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            Response.Headers.Add("Content-Disposition", $"attachment; filename={fileName}");
            Response.ContentType = "text/csv";

            using var writer = new StreamWriter(Response.Body);
            await writer.WriteLineAsync("Mã LS,Độc giả,Tài nguyên,Số lượng,Ngày mượn,Ngày trả dự kiến,Ngày trả thực tế,Trạng thái,Phí phạt");

            foreach (var ls in data)
            {
                await writer.WriteLineAsync($"{ls.LichSuId},{ls.DocGia.TaiKhoan.HoTen},{ls.TaiNguyen.TenTaiNguyen},{ls.SoLuong},{ls.NgayMuon:dd/MM/yyyy},{ls.NgayTraDuKien:dd/MM/yyyy},{ls.NgayTraThucTe?.ToString("dd/MM/yyyy") ?? "N/A"},{ls.TrangThai},{ls.TienPhat?.ToString("N0") ?? "0"}");
            }

            return new EmptyResult();
        }

        private async Task<IActionResult> XuatBaoCaoThongKe(DateTime? tuNgay, DateTime? denNgay)
        {
            var startDate = tuNgay ?? DateTime.Now.AddMonths(-1);
            var endDate = denNgay ?? DateTime.Now;

            var fileName = $"BaoCaoThongKe_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            Response.Headers.Add("Content-Disposition", $"attachment; filename={fileName}");
            Response.ContentType = "text/csv";

            using var writer = new StreamWriter(Response.Body);
            await writer.WriteLineAsync("Báo cáo thống kê");
            await writer.WriteLineAsync($"Từ ngày: {startDate:dd/MM/yyyy}");
            await writer.WriteLineAsync($"Đến ngày: {endDate:dd/MM/yyyy}");
            await writer.WriteLineAsync("");

            // Thống kê tổng quan
            var tongSoDangKy = await _context.DangKyMuons
                .Where(dk => dk.NgayDangKy >= startDate && dk.NgayDangKy <= endDate)
                .CountAsync();

            var tongSoMuonTra = await _context.LichSuMuonTras
                .Where(ls => ls.NgayMuon >= startDate && ls.NgayMuon <= endDate)
                .CountAsync();

            var tongTienPhat = await _context.LichSuMuonTras
                .Where(ls => ls.TienPhat.HasValue && ls.NgayTraThucTe >= startDate && ls.NgayTraThucTe <= endDate)
                .SumAsync(ls => ls.TienPhat ?? 0);

            await writer.WriteLineAsync("Thống kê tổng quan:");
            await writer.WriteLineAsync($"Tổng số đăng ký: {tongSoDangKy}");
            await writer.WriteLineAsync($"Tổng số mượn trả: {tongSoMuonTra}");
            await writer.WriteLineAsync($"Tổng tiền phạt: {tongTienPhat:N0} VNĐ");

            return new EmptyResult();
        }
    }
} 