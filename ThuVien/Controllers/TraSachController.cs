using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.Services;


namespace ThuVien.Controllers
{
    [Authorize(Roles = "QuanTri,ThuThu")]
    public class TraSachController : Controller
    {
        private readonly ThuVienDbContext _context;
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly IThongBaoService _thongBaoService;
        private readonly ITaiNguyenService _taiNguyenService;

        public TraSachController(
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

        // GET: TraSach
        public async Task<IActionResult> Index(TrangThaiMuonTra? trangThai, DateTime? tuNgay, DateTime? denNgay, int page = 1)
        {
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

            // Lọc theo trạng thái
            if (trangThai.HasValue)
            {
                query = query.Where(ls => ls.TrangThai == trangThai.Value);
            }

            // Lọc theo ngày
            if (tuNgay.HasValue)
            {
                query = query.Where(ls => ls.NgayMuon.Date >= tuNgay.Value.Date);
            }

            if (denNgay.HasValue)
            {
                query = query.Where(ls => ls.NgayMuon.Date <= denNgay.Value.Date);
            }

            var lichSuMuonTras = await query
                .OrderByDescending(ls => ls.NgayMuon)
                .Skip((page - 1) * 20)
                .Take(20)
                .ToListAsync();

            // Thống kê
            var tongMuonTra = await _context.LichSuMuonTras.CountAsync();
            var dangMuon = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.DangMuon);
            var daTra = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.DaTra);
            var quaHan = await _context.LichSuMuonTras.CountAsync(ls => 
                ls.TrangThai == TrangThaiMuonTra.DangMuon && 
                ls.NgayTraDuKien.Date < DateTime.Today);
            var matSach = await _context.LichSuMuonTras.CountAsync(ls => ls.TrangThai == TrangThaiMuonTra.MatSach);

            ViewBag.ThongKe = new
            {
                TongMuonTra = tongMuonTra,
                DangMuon = dangMuon,
                DaTra = daTra,
                QuaHan = quaHan,
                MatSach = matSach
            };

            ViewBag.CurrentTrangThai = trangThai;
            ViewBag.TuNgay = tuNgay;
            ViewBag.DenNgay = denNgay;
            ViewBag.CurrentPage = page;

            return View(lichSuMuonTras);
        }

        // GET: TraSach/ChiTiet/5
        public async Task<IActionResult> ChiTiet(int id)
        {
            var lichSu = await _context.LichSuMuonTras
                .Include(ls => ls.DocGia)
                .ThenInclude(dg => dg.TaiKhoan)
                .Include(ls => ls.TaiNguyen)
                .ThenInclude(tn => tn.TheLoai)
                .Include(ls => ls.ThuThuChoMuon)
                .ThenInclude(tt => tt!.TaiKhoan)
                .Include(ls => ls.ThuThuNhanTra)
                .ThenInclude(tt => tt!.TaiKhoan)
                .FirstOrDefaultAsync(ls => ls.LichSuId == id);

            if (lichSu == null)
            {
                return NotFound();
            }

            return View(lichSu);
        }

        // POST: TraSach/XacNhanTra
        [HttpPost]
        public async Task<IActionResult> XacNhanTra([FromBody] TraSachRequest request)
        {
            try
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

                // Validation
                if (request.SoLuongTra <= 0)
                {
                    return Json(new { success = false, message = "Số lượng trả phải lớn hơn 0" });
                }

                if (request.SoLuongTra > lichSu.SoLuong)
                {
                    return Json(new { success = false, message = "Số lượng trả không được vượt quá số lượng đã mượn" });
                }

                var user = await _userManager.GetUserAsync(User);
                var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user!.Id);

                // Tính phí phạt tự động nếu quá hạn
                decimal tienPhat = 0;
                var ngayHienTai = DateTime.Now;
                var soNgayQuaHan = 0;

                if (lichSu.NgayTraDuKien.Date < ngayHienTai.Date)
                {
                    soNgayQuaHan = (ngayHienTai.Date - lichSu.NgayTraDuKien.Date).Days;
                    tienPhat = soNgayQuaHan * 5000; // 5000 VNĐ/ngày quá hạn
                }

                // Cộng thêm phí phạt nếu có
                if (request.CoPhat && request.TienPhat.HasValue)
                {
                    tienPhat += request.TienPhat.Value;
                }

                lichSu.TrangThai = TrangThaiMuonTra.DaTra;
                lichSu.NgayTraThucTe = ngayHienTai;
                lichSu.ThuThuNhanTraId = thuThu?.ThuThuId;
                lichSu.GhiChu = request.GhiChu;
                lichSu.TienPhat = tienPhat;

                // Cập nhật số lượng tài nguyên
                await _taiNguyenService.CapNhatSoLuongAsync(lichSu.TaiNguyenId, request.SoLuongTra);

                await _context.SaveChangesAsync();

                // Gửi thông báo cho độc giả
                var message = "";
                var loaiThongBao = LoaiThongBao.XacNhan;

                if (tienPhat > 0)
                {
                    message = $"Sách '{lichSu.TaiNguyen.TenTaiNguyen}' đã được trả. Phí phạt: {tienPhat:N0} VNĐ";
                    if (soNgayQuaHan > 0)
                    {
                        message += $" (Quá hạn {soNgayQuaHan} ngày)";
                    }
                    loaiThongBao = LoaiThongBao.CanhBao;
                }
                else
                {
                    message = $"Sách '{lichSu.TaiNguyen.TenTaiNguyen}' đã được trả thành công.";
                }

                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    lichSu.DocGia.TaiKhoanId,
                    "Trả sách thành công",
                    message,
                    loaiThongBao
                );

                return Json(new { 
                    success = true, 
                    message = "Xác nhận trả sách thành công!",
                    tienPhat = tienPhat,
                    soNgayQuaHan = soNgayQuaHan
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // POST: TraSach/BaoMatSach
        [HttpPost]
        public async Task<IActionResult> BaoMatSach([FromBody] BaoMatSachRequest request)
        {
            try
            {
                var lichSu = await _context.LichSuMuonTras
                    .Include(ls => ls.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(ls => ls.TaiNguyen)
                    .FirstOrDefaultAsync(ls => ls.LichSuId == request.Id);

                if (lichSu == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy lịch sử mượn trả" });
                }

                if (lichSu.TrangThai != TrangThaiMuonTra.DangMuon)
                {
                    return Json(new { success = false, message = "Sách đã được trả rồi" });
                }

                if (string.IsNullOrWhiteSpace(request.LyDo))
                {
                    return Json(new { success = false, message = "Vui lòng nhập lý do mất sách" });
                }

                var user = await _userManager.GetUserAsync(User);
                var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user!.Id);

                // Tính phí mất sách (phí phạt cố định)
                var tienPhat = 50000; // Phí mất sách cố định

                lichSu.TrangThai = TrangThaiMuonTra.MatSach;
                lichSu.NgayTraThucTe = DateTime.Now;
                lichSu.ThuThuNhanTraId = thuThu?.ThuThuId;
                lichSu.GhiChu = request.LyDo;
                lichSu.TienPhat = tienPhat;

                await _context.SaveChangesAsync();

                // Gửi thông báo cho độc giả
                await _thongBaoService.GuiThongBaoRealtimeAsync(
                    lichSu.DocGia.TaiKhoanId,
                    "Báo mất sách",
                    $"Sách '{lichSu.TaiNguyen.TenTaiNguyen}' đã được báo mất. Phí phạt: {tienPhat:N0} VNĐ. Lý do: {request.LyDo}",
                    LoaiThongBao.CanhBao
                );

                return Json(new { 
                    success = true, 
                    message = "Báo mất sách thành công!",
                    tienPhat = tienPhat
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }











        // GET: TraSach/TinhPhat/5
        [HttpGet]
        public async Task<IActionResult> TinhPhat(int id)
        {
            var lichSu = await _context.LichSuMuonTras
                .Include(ls => ls.TaiNguyen)
                .FirstOrDefaultAsync(ls => ls.LichSuId == id);

            if (lichSu == null)
            {
                return Json(new { success = false, message = "Không tìm thấy lịch sử mượn trả" });
            }

            var ngayHienTai = DateTime.Now;
            var soNgayQuaHan = 0;
            var tienPhat = 0m;

            if (lichSu.NgayTraDuKien.Date < ngayHienTai.Date)
            {
                soNgayQuaHan = (ngayHienTai.Date - lichSu.NgayTraDuKien.Date).Days;
                tienPhat = soNgayQuaHan * 5000; // 5000 VNĐ/ngày quá hạn
            }

            return Json(new { 
                success = true, 
                soNgayQuaHan = soNgayQuaHan,
                tienPhat = tienPhat,
                ngayTraDuKien = lichSu.NgayTraDuKien.ToString("dd/MM/yyyy")
            });
        }
    }

    public class BaoMatSachRequest
    {
        public int Id { get; set; }
        public string LyDo { get; set; } = string.Empty;
    }
} 