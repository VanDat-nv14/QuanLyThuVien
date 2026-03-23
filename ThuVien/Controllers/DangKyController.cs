using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.Services;

namespace ThuVien.Controllers
{
    [Authorize]
    public class DangKyController : Controller
    {
        private readonly ThuVienDbContext _context;
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly IThongBaoService _thongBaoService;
        private readonly ITaiNguyenService _taiNguyenService;

        public DangKyController(
            ThuVienDbContext context,
            UserManager<TaiKhoan> userManager,
            IThongBaoService thongBaoService,
            ITaiNguyenService taiNguyenService)
        {
            _context = context;
            _userManager = userManager;
            _thongBaoService = thongBaoService;
            _taiNguyenService = taiNguyenService;
        }

        // GET: DangKy (cho độc giả)
        [Authorize(Roles = "DocGia")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user!.Id);

            if (docGia == null)
            {
                TempData["Error"] = "Không tìm thấy thông tin độc giả.";
                return RedirectToAction("Index", "Home");
            }

            var dangKyMuons = await _context.DangKyMuons
                .Include(dk => dk.TaiNguyen)
                .ThenInclude(tn => tn.TheLoai)
                .Include(dk => dk.ThuThuXuLy)
                .ThenInclude(tt => tt!.TaiKhoan)
                .Where(dk => dk.DocGiaId == docGia.DocGiaId)
                .OrderByDescending(dk => dk.NgayDangKy)
                .ToListAsync();

            // Lấy lịch sử mượn trả
            var lichSuMuonTras = await _context.LichSuMuonTras
                .Include(ls => ls.TaiNguyen)
                .ThenInclude(tn => tn.TheLoai)
                .Include(ls => ls.ThuThuChoMuon)
                .ThenInclude(tt => tt!.TaiKhoan)
                .Where(ls => ls.DocGiaId == docGia.DocGiaId)
                .OrderByDescending(ls => ls.NgayMuon)
                .ToListAsync();

            ViewBag.LichSuMuonTras = lichSuMuonTras;

            return View(dangKyMuons);
        }

        // GET: DangKy/QuanLy (cho thủ thư và quản trị)
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> QuanLy(TrangThaiDangKy? trangThai, int page = 1)
        {
            var query = _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .ThenInclude(tn => tn.TheLoai)
                .Include(dk => dk.ThuThuXuLy)
                .ThenInclude(tt => tt!.TaiKhoan)
                .AsQueryable();

            if (trangThai.HasValue)
            {
                query = query.Where(dk => dk.TrangThai == trangThai.Value);
            }

            var dangKyMuons = await query
                .OrderByDescending(dk => dk.NgayDangKy)
                .Skip((page - 1) * 20)
                .Take(20)
                .ToListAsync();

            // Thống kê
            var tongDangKy = await _context.DangKyMuons.CountAsync();
            var choDuyet = await _context.DangKyMuons.CountAsync(dk => dk.TrangThai == TrangThaiDangKy.ChoDuyet);
            var daDuyet = await _context.DangKyMuons.CountAsync(dk => dk.TrangThai == TrangThaiDangKy.DaDuyet);
            var quaHan = await _context.DangKyMuons.CountAsync(dk => 
                dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                dk.NgayTraDuKien.Date < DateTime.Today);

            ViewBag.ThongKe = new
            {
                TongDangKy = tongDangKy,
                ChoDuyet = choDuyet,
                DaDuyet = daDuyet,
                QuaHan = quaHan
            };

            ViewBag.CurrentTrangThai = trangThai;
            ViewBag.CurrentPage = page;

            return View(dangKyMuons);
        }

        // POST: DangKy/Create - AJAX
        [HttpPost]
        [Authorize(Roles = "DocGia")]
        public async Task<IActionResult> Create([FromBody] DangKyMuonRequest request)
        {
            try 
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin người dùng" });
                }

                var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user.Id);
                if (docGia == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin độc giả" });
                }

                var taiNguyen = await _context.TaiNguyens.FindAsync(request.TaiNguyenId);
                if (taiNguyen == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài nguyên" });
                }

                // Kiểm tra đã đăng ký tài nguyên này chưa
                var existingDangKy = await _context.DangKyMuons
                    .AnyAsync(dk => dk.DocGiaId == docGia.DocGiaId && 
                                   dk.TaiNguyenId == request.TaiNguyenId && 
                                   dk.TrangThai == TrangThaiDangKy.ChoDuyet);

                if (existingDangKy)
                {
                    return Json(new { success = false, message = "Bạn đã đăng ký mượn tài nguyên này rồi" });
                }

                // Kiểm tra ngày hợp lệ
                if (request.NgayMuonDuKien < DateTime.Today || request.NgayTraDuKien <= request.NgayMuonDuKien)
                {
                    return Json(new { success = false, message = "Ngày mượn/trả không hợp lệ" });
                }

                // Kiểm tra số lượng có sẵn
                if (request.SoLuong > taiNguyen.SoLuongCoSan)
                {
                    return Json(new { success = false, message = "Số lượng yêu cầu vượt quá số lượng có sẵn" });
                }

                var dangKyMuon = new DangKyMuon
                {
                    DocGiaId = docGia.DocGiaId,
                    TaiNguyenId = request.TaiNguyenId,
                    SoLuong = request.SoLuong,
                    NgayDangKy = DateTime.Now,
                    NgayMuonDuKien = request.NgayMuonDuKien,
                    NgayTraDuKien = request.NgayTraDuKien,
                    TrangThai = TrangThaiDangKy.ChoDuyet
                };

                _context.DangKyMuons.Add(dangKyMuon);
                await _context.SaveChangesAsync();

                // Gửi thông báo realtime cho thủ thư
                var thuThus = await _context.Users
                    .Where(u => u.VaiTro == VaiTro.ThuThu || u.VaiTro == VaiTro.QuanTri)
                    .Select(u => u.Id)
                    .ToListAsync();

                foreach (var thuThuId in thuThus)
                {
                    await _thongBaoService.GuiThongBaoRealtimeAsync(
                        thuThuId,
                        "Đăng ký mượn sách mới",
                        $"Độc giả {user.HoTen} đã đăng ký mượn '{taiNguyen.TenTaiNguyen}'",
                        LoaiThongBao.ThongTin
                    );
                }

                // Gửi thông báo xác nhận cho độc giả
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    user.Id,
                    "Đăng ký mượn sách thành công",
                    $"Bạn đã đăng ký mượn '{taiNguyen.TenTaiNguyen}' thành công. Chờ thủ thư duyệt.",
                    LoaiThongBao.XacNhan
                );

                return Json(new { success = true, message = "Đăng ký mượn sách thành công! Chờ thủ thư duyệt." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // POST: DangKy/Duyet
        [HttpPost]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Duyet(int id)
        {
            try
            {
                var dangKy = await _context.DangKyMuons
                    .Include(dk => dk.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(dk => dk.TaiNguyen)
                    .FirstOrDefaultAsync(dk => dk.DangKyMuonId == id);

                if (dangKy == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đăng ký" });
                }

                if (dangKy.TrangThai != TrangThaiDangKy.ChoDuyet)
                {
                    return Json(new { success = false, message = "Đăng ký này không thể duyệt" });
                }

                var user = await _userManager.GetUserAsync(User);
                var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user!.Id);

                dangKy.TrangThai = TrangThaiDangKy.DaDuyet;
                dangKy.NgayXuLy = DateTime.Now;
                dangKy.ThuThuXuLyId = thuThu?.ThuThuId;

                await _context.SaveChangesAsync();

                // Gửi thông báo cho độc giả
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    dangKy.DocGia.TaiKhoanId,
                    "Đăng ký được duyệt",
                    $"Đăng ký mượn '{dangKy.TaiNguyen.TenTaiNguyen}' đã được duyệt. Bạn có thể đến nhận sách.",
                    LoaiThongBao.XacNhan
                );

                return Json(new { success = true, message = "Duyệt đăng ký thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // POST: DangKy/TuChoi
        [HttpPost]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> TuChoi(int id, string lyDo)
        {
            var dangKy = await _context.DangKyMuons
                .Include(dk => dk.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(dk => dk.TaiNguyen)
                .FirstOrDefaultAsync(dk => dk.DangKyMuonId == id);

            if (dangKy == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đăng ký" });
            }

            var user = await _userManager.GetUserAsync(User);
            var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user!.Id);

            dangKy.TrangThai = TrangThaiDangKy.DaTuChoi;
            dangKy.NgayXuLy = DateTime.Now;
            dangKy.ThuThuXuLyId = thuThu?.ThuThuId;
            dangKy.LyDoTuChoi = lyDo;

            await _context.SaveChangesAsync();

            // Gửi thông báo cho độc giả
            await _thongBaoService.GuiThongBaoRealtimeAsync(
                dangKy.DocGia.TaiKhoanId,
                "Đăng ký bị từ chối",
                $"Đăng ký mượn '{dangKy.TaiNguyen.TenTaiNguyen}' bị từ chối. Lý do: {lyDo}",
                LoaiThongBao.CanhBao
            );

            return Json(new { success = true, message = "Từ chối đăng ký thành công!" });
        }

        // POST: DangKy/Huy
        [HttpPost]
        [Authorize(Roles = "DocGia")]
        public async Task<IActionResult> Huy(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user!.Id);

            var dangKy = await _context.DangKyMuons
                .Include(dk => dk.TaiNguyen)
                .FirstOrDefaultAsync(dk => dk.DangKyMuonId == id && dk.DocGiaId == docGia!.DocGiaId);

            if (dangKy == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đăng ký" });
            }

            if (dangKy.TrangThai != TrangThaiDangKy.ChoDuyet)
            {
                return Json(new { success = false, message = "Không thể hủy đăng ký này" });
            }

            dangKy.TrangThai = TrangThaiDangKy.DaHuy;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Hủy đăng ký thành công!" });
        }

        // POST: DangKy/NhanSach - Độc giả nhận sách
        [HttpPost]
        [Authorize(Roles = "DocGia")]
        public async Task<IActionResult> NhanSach(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user!.Id);

                if (docGia == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin độc giả" });
                }

                var dangKy = await _context.DangKyMuons
                    .Include(dk => dk.TaiNguyen)
                    .FirstOrDefaultAsync(dk => dk.DangKyMuonId == id && dk.DocGiaId == docGia.DocGiaId);

                if (dangKy == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đăng ký" });
                }

                if (dangKy.TrangThai != TrangThaiDangKy.DaDuyet)
                {
                    return Json(new { success = false, message = "Đăng ký chưa được duyệt" });
                }

                if (dangKy.DaNhanSach)
                {
                    return Json(new { success = false, message = "Đã nhận sách rồi" });
                }

                dangKy.DaNhanSach = true;
                dangKy.NgayNhanSach = DateTime.Now;
                dangKy.TrangThai = TrangThaiDangKy.DaNhanSach;

                // Tạo lịch sử mượn trả
                var lichSu = new LichSuMuonTra
                {
                    DocGiaId = dangKy.DocGiaId,
                    TaiNguyenId = dangKy.TaiNguyenId,
                    SoLuong = dangKy.SoLuong,
                    NgayMuon = DateTime.Now,
                    NgayTraDuKien = dangKy.NgayTraDuKien,
                    TrangThai = TrangThaiMuonTra.DangMuon,
                    ThuThuChoMuonId = dangKy.ThuThuXuLyId // Thêm thủ thư cho mượn
                };

                _context.LichSuMuonTras.Add(lichSu);

                // Cập nhật số lượng tài nguyên
                await _taiNguyenService.CapNhatSoLuongAsync(dangKy.TaiNguyenId, -dangKy.SoLuong);

                await _context.SaveChangesAsync();

                // Gửi thông báo cho thủ thư
                var thuThus = await _context.Users
                    .Where(u => u.VaiTro == VaiTro.ThuThu || u.VaiTro == VaiTro.QuanTri)
                    .Select(u => u.Id)
                    .ToListAsync();

                foreach (var thuThuId in thuThus)
                {
                    await _thongBaoService.GuiThongBaoRealtimeAsync(
                        thuThuId,
                        "Độc giả đã nhận sách",
                        $"Độc giả {user!.HoTen} đã nhận sách '{dangKy.TaiNguyen.TenTaiNguyen}'",
                        LoaiThongBao.ThongTin
                    );
                }

                return Json(new { success = true, message = "Nhận sách thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // POST: DangKy/TraSach - Thủ thư xác nhận trả sách
        [HttpPost]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> TraSach([FromBody] TraSachRequest request)
        {
            var lichSu = await _context.LichSuMuonTras
                .Include(ls => ls.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(ls => ls.TaiNguyen)
                .FirstOrDefaultAsync(ls => ls.LichSuId == request.LichSuMuonTraId);

            if (lichSu == null)
            {
                return Json(new { success = false, message = "Không tìm thấy lịch sử mượn trả" });
            }

            if (lichSu.TrangThai != TrangThaiMuonTra.DangMuon)
            {
                return Json(new { success = false, message = "Sách đã được trả rồi" });
            }

            var user = await _userManager.GetUserAsync(User);
            var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user!.Id);

            lichSu.TrangThai = TrangThaiMuonTra.DaTra;
            lichSu.NgayTraThucTe = DateTime.Now;
            lichSu.ThuThuNhanTraId = thuThu?.ThuThuId;
            lichSu.GhiChu = request.GhiChu;

            if (request.CoPhat && request.TienPhat.HasValue)
            {
                lichSu.TienPhat = request.TienPhat.Value;
            }

            // Cập nhật số lượng tài nguyên
            await _taiNguyenService.CapNhatSoLuongAsync(lichSu.TaiNguyenId, lichSu.SoLuong);

            await _context.SaveChangesAsync();

            // Gửi thông báo cho độc giả
            var message = request.CoPhat 
                ? $"Sách '{lichSu.TaiNguyen.TenTaiNguyen}' đã được trả. Phí phạt: {request.TienPhat:N0} VNĐ"
                : $"Sách '{lichSu.TaiNguyen.TenTaiNguyen}' đã được trả thành công.";

            await _thongBaoService.GuiThongBaoRealtimeAsync(
                lichSu.DocGia.TaiKhoanId,
                "Trả sách thành công",
                message,
                request.CoPhat ? LoaiThongBao.CanhBao : LoaiThongBao.XacNhan
            );

            return Json(new { success = true, message = "Xác nhận trả sách thành công!" });
        }

        // GET: DangKy/ThongKe - Thống kê cho quản trị
        [Authorize(Roles = "QuanTri")]
        public async Task<IActionResult> ThongKe()
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            var thongKe = new
            {
                // Đăng ký
                TongDangKy = await _context.DangKyMuons.CountAsync(),
                DangKyThangNay = await _context.DangKyMuons.CountAsync(dk => dk.NgayDangKy >= thisMonth),
                ChoDuyet = await _context.DangKyMuons.CountAsync(dk => dk.TrangThai == TrangThaiDangKy.ChoDuyet),
                DaDuyet = await _context.DangKyMuons.CountAsync(dk => dk.TrangThai == TrangThaiDangKy.DaDuyet),
                DaNhanSach = await _context.DangKyMuons.CountAsync(dk => dk.TrangThai == TrangThaiDangKy.DaNhanSach),
                QuaHan = await _context.DangKyMuons.CountAsync(dk => 
                    dk.TrangThai == TrangThaiDangKy.DaNhanSach && 
                    dk.NgayTraDuKien.Date < today),

                // Mượn trả
                TongMuonTra = await _context.LichSuMuonTras.CountAsync(),
                MuonThangNay = await _context.LichSuMuonTras.CountAsync(ls => ls.NgayMuon >= thisMonth),
                TraThangNay = await _context.LichSuMuonTras.CountAsync(ls => ls.NgayTraThucTe >= thisMonth),
                DangMuon = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon),
                QuaHanMuonTra = await _context.LichSuMuonTras.CountAsync(ls => 
                    ls.TrangThai == TrangThaiMuonTra.DangMuon && 
                    ls.NgayTraDuKien.Date < today),
                DaTra = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.DaTra),
                MatSach = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.MatSach),

                // Tài nguyên
                TongTaiNguyen = await _context.TaiNguyens.CountAsync(),
                CoSan = await _context.TaiNguyens.CountAsync(tn => tn.SoLuongCoSan > 0),
                HetHang = await _context.TaiNguyens.CountAsync(tn => tn.SoLuongCoSan == 0),

                // Phí phạt
                TongTienPhat = await _context.LichSuMuonTras.Where(ls => ls.TienPhat.HasValue).SumAsync(ls => ls.TienPhat ?? 0),
                TienPhatThangNay = await _context.LichSuMuonTras
                    .Where(ls => ls.TienPhat.HasValue && ls.NgayTraThucTe >= thisMonth)
                    .SumAsync(ls => ls.TienPhat ?? 0)
            };

            return View(thongKe);
        }
    }
} 