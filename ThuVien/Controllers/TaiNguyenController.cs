using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.Services;
using ThuVien.ViewModels;
using System;

namespace ThuVien.Controllers
{
    [Authorize]
    public class TaiNguyenController : Controller
    {
        private readonly ThuVienDbContext _context;
        private readonly ITaiNguyenService _taiNguyenService;
        private readonly IThongBaoService _thongBaoService;
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public TaiNguyenController(
            ThuVienDbContext context,
            ITaiNguyenService taiNguyenService,
            IThongBaoService thongBaoService,
            UserManager<TaiKhoan> userManager,
            IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _taiNguyenService = taiNguyenService;
            _thongBaoService = thongBaoService;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: TaiNguyen
        public async Task<IActionResult> Index(int? theLoaiId, string? keyword, int page = 1)
        {
            ViewBag.TheLoais = new SelectList(await _context.TheLoais.Where(tl => tl.TrangThai).ToListAsync(), "TheLoaiId", "TenTheLoai");
            ViewBag.CurrentTheLoaiId = theLoaiId;
            ViewBag.CurrentKeyword = keyword;
            ViewBag.CurrentPage = page;

            var taiNguyens = await _taiNguyenService.LayDanhSachTaiNguyenAsync(theLoaiId, keyword, page);
            
            return View(taiNguyens);
        }

        // GET: TaiNguyen/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var taiNguyen = await _taiNguyenService.LayTaiNguyenTheoIdAsync(id);
            if (taiNguyen == null)
            {
                return NotFound();
            }

            return View(taiNguyen);
        }

        // GET: TaiNguyen/Create
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Create()
        {
            await CreateTheLoaiViewBag();
            return View();
        }

        // POST: TaiNguyen/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Create([Bind("TenTaiNguyen,TacGia,TheLoaiId,NhaXuatBan,NamXuatBan,ISBN,MoTa,SoLuongTong,SoLuongCoSan,MaTaiNguyen")] TaiNguyen taiNguyen, IFormFile? imageFile)
        {
            // Clear any existing validation errors for TheLoai navigation property
            ModelState.Remove("TheLoai");
            
            try
            {
                // Debug: Log validation errors
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();
                    
                    foreach (var error in errors)
                    {
                        ModelState.AddModelError("", error);
                    }
                    
                    // Log specific validation errors
                    Console.WriteLine($"Validation errors: {string.Join(", ", errors)}");
                }

                // Kiểm tra validation trước khi xử lý
                if (!ModelState.IsValid)
                {
                    await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
                    return View(taiNguyen);
                }

                // Kiểm tra TheLoaiId có tồn tại không
                var theLoai = await _context.TheLoais.FindAsync(taiNguyen.TheLoaiId);
                if (theLoai == null || !theLoai.TrangThai)
                {
                    ModelState.AddModelError("TheLoaiId", "Thể loại không hợp lệ");
                    await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
                    return View(taiNguyen);
                }

                // Kiểm tra số lượng
                if (taiNguyen.SoLuongTong <= 0)
                {
                    ModelState.AddModelError("SoLuongTong", "Số lượng tổng phải lớn hơn 0");
                    await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
                    return View(taiNguyen);
                }

                if (taiNguyen.SoLuongCoSan < 0 || taiNguyen.SoLuongCoSan > taiNguyen.SoLuongTong)
                {
                    ModelState.AddModelError("SoLuongCoSan", "Số lượng có sẵn phải từ 0 đến số lượng tổng");
                    await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
                    return View(taiNguyen);
                }

                // Tạo mã tài nguyên tự động
                var lastTaiNguyen = await _context.TaiNguyens
                    .OrderByDescending(tn => tn.TaiNguyenId)
                    .FirstOrDefaultAsync();
                
                var nextId = (lastTaiNguyen?.TaiNguyenId ?? 0) + 1;
                var maTaiNguyen = $"TN{nextId:D3}";
                
                // Kiểm tra mã đã tồn tại chưa
                while (await _context.TaiNguyens.AnyAsync(tn => tn.MaTaiNguyen == maTaiNguyen))
                {
                    nextId++;
                    maTaiNguyen = $"TN{nextId:D3}";
                }
                
                taiNguyen.MaTaiNguyen = maTaiNguyen;

                // Xử lý upload hình ảnh
                if (imageFile != null && imageFile.Length > 0)
                {
                    try
                    {
                        taiNguyen.HinhAnh = await UploadImageAsync(imageFile);
                    }
                    catch (ArgumentException ex)
                    {
                        ModelState.AddModelError("", ex.Message);
                        await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
                        return View(taiNguyen);
                    }
                }

                // Đảm bảo các trường bắt buộc có giá trị
                taiNguyen.NgayThem = DateTime.Now;
                taiNguyen.TrangThai = true;

                _context.Add(taiNguyen);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Thêm tài nguyên thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError("", $"Lỗi cơ sở dữ liệu: {ex.InnerException?.Message ?? ex.Message}");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Lỗi khi thêm tài nguyên: {ex.Message}");
            }

            await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
            return View(taiNguyen);
        }

        // GET: TaiNguyen/Edit/5
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Edit(int id)
        {
            var taiNguyen = await _context.TaiNguyens.FindAsync(id);
            if (taiNguyen == null)
            {
                return NotFound();
            }

            await CreateTheLoaiViewBag(taiNguyen.TheLoaiId);
            return View(taiNguyen);
        }

        // POST: TaiNguyen/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Edit(int id, [Bind("TaiNguyenId,MaTaiNguyen,TenTaiNguyen,TacGia,TheLoaiId,NhaXuatBan,NamXuatBan,ISBN,MoTa,SoLuongTong,SoLuongCoSan,TrangThai,NgayThem")] TaiNguyen taiNguyen, IFormFile? imageFile)
        {
            if (id != taiNguyen.TaiNguyenId)
            {
                return NotFound();
            }

            try
            {
                if (ModelState.IsValid)
                {
                    var existingTaiNguyen = await _context.TaiNguyens.FindAsync(id);
                    if (existingTaiNguyen == null)
                    {
                        return NotFound();
                    }

                    var oldSoLuong = existingTaiNguyen.SoLuongCoSan;
                    var oldHinhAnh = existingTaiNguyen.HinhAnh;

                    // Cập nhật thông tin
                    existingTaiNguyen.TenTaiNguyen = taiNguyen.TenTaiNguyen;
                    existingTaiNguyen.TacGia = taiNguyen.TacGia;
                    existingTaiNguyen.NhaXuatBan = taiNguyen.NhaXuatBan;
                    existingTaiNguyen.NamXuatBan = taiNguyen.NamXuatBan;
                    existingTaiNguyen.TheLoaiId = taiNguyen.TheLoaiId;
                    existingTaiNguyen.ISBN = taiNguyen.ISBN;
                    existingTaiNguyen.MoTa = taiNguyen.MoTa;
                    existingTaiNguyen.SoLuongTong = taiNguyen.SoLuongTong;
                    existingTaiNguyen.SoLuongCoSan = taiNguyen.SoLuongCoSan;
                    existingTaiNguyen.TrangThai = taiNguyen.TrangThai;

                    // Xử lý upload hình ảnh mới
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        // Xóa hình ảnh cũ nếu có
                        if (!string.IsNullOrEmpty(oldHinhAnh))
                        {
                            DeleteImage(oldHinhAnh);
                        }
                        
                        existingTaiNguyen.HinhAnh = await UploadImageAsync(imageFile);
                    }

                    await _context.SaveChangesAsync();

                    // Kiểm tra thay đổi số lượng để gửi thông báo
                    if (taiNguyen.SoLuongCoSan != oldSoLuong)
                    {
                        await _taiNguyenService.CapNhatSoLuongAsync(id, taiNguyen.SoLuongCoSan - oldSoLuong);
                    }

                    TempData["Success"] = "Cập nhật tài nguyên thành công!";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!TaiNguyenExists(taiNguyen.TaiNguyenId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Lỗi khi cập nhật tài nguyên: {ex.Message}");
            }

            ViewBag.TheLoais = new SelectList(await _context.TheLoais.Where(tl => tl.TrangThai).ToListAsync(), "TheLoaiId", "TenTheLoai", taiNguyen.TheLoaiId);
            return View(taiNguyen);
        }

        // POST: TaiNguyen/CapNhatSoLuong
        [HttpPost]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> CapNhatSoLuong(int id, int soLuongMoi)
        {
            var taiNguyen = await _context.TaiNguyens.FindAsync(id);
            if (taiNguyen == null)
            {
                return Json(new { success = false, message = "Không tìm thấy tài nguyên" });
            }

            var soLuongThayDoi = soLuongMoi - taiNguyen.SoLuongCoSan;
            var result = await _taiNguyenService.CapNhatSoLuongAsync(id, soLuongThayDoi);

            if (result)
            {
                return Json(new { 
                    success = true, 
                    message = "Cập nhật số lượng thành công",
                    newQuantity = soLuongMoi
                });
            }

            return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật" });
        }

        // POST: TaiNguyen/DatCho
        [HttpPost]
        [Authorize(Roles = "DocGia")]
        public async Task<IActionResult> DatCho(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user!.Id);
            
            if (docGia == null)
            {
                return Json(new { success = false, message = "Không tìm thấy thông tin độc giả" });
            }

            var taiNguyen = await _context.TaiNguyens.FindAsync(id);
            if (taiNguyen == null)
            {
                return Json(new { success = false, message = "Không tìm thấy tài nguyên" });
            }

            // Kiểm tra đã đặt chỗ chưa
            var existingDatCho = await _context.DatChos
                .FirstOrDefaultAsync(dc => dc.DocGiaId == docGia.DocGiaId && 
                                    dc.TaiNguyenId == id && 
                                    dc.TrangThai == TrangThaiDatCho.DangCho);

            if (existingDatCho != null)
            {
                return Json(new { success = false, message = "Bạn đã đặt chỗ tài nguyên này rồi" });
            }

            var datCho = new DatCho
            {
                DocGiaId = docGia.DocGiaId,
                TaiNguyenId = id,
                NgayDatCho = DateTime.Now,
                NgayHetHan = DateTime.Now.AddDays(3), // Đặt chỗ có hiệu lực 3 ngày
                TrangThai = TrangThaiDatCho.DangCho
            };

            _context.DatChos.Add(datCho);
            await _context.SaveChangesAsync();

            // Gửi thông báo
            await _thongBaoService.GuiThongBaoRealtimeAsync(
                user!.Id,
                "Đặt chỗ thành công",
                $"Bạn đã đặt chỗ tài nguyên '{taiNguyen.TenTaiNguyen}' thành công. Bạn sẽ được thông báo khi tài nguyên có sẵn.",
                LoaiThongBao.XacNhan
            );

            return Json(new { success = true, message = "Đặt chỗ thành công!" });
        }



        // GET: TaiNguyen/Delete/5
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Delete(int id)
        {
            var taiNguyen = await _taiNguyenService.LayTaiNguyenTheoIdAsync(id);
            if (taiNguyen == null)
            {
                return NotFound();
            }

            return View(taiNguyen);
        }

        // POST: TaiNguyen/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var taiNguyen = await _taiNguyenService.LayTaiNguyenTheoIdAsync(id);
            if (taiNguyen == null)
            {
                return NotFound();
            }

            try
            {
                // Kiểm tra xem có đăng ký mượn nào đang chờ xử lý không
                var coDangKyMuonChoDuyet = await _context.DangKyMuons
                    .Where(dk => dk.TaiNguyenId == id && dk.TrangThai == TrangThaiDangKy.ChoDuyet)
                    .AnyAsync();

                if (coDangKyMuonChoDuyet)
                {
                    TempData["Error"] = "Không thể xóa tài nguyên này vì có đăng ký mượn đang chờ xử lý.";
                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra xem có lịch sử mượn trả nào không
                var coLichSuMuonTra = await _context.LichSuMuonTras
                    .Where(ls => ls.TaiNguyenId == id)
                    .AnyAsync();

                if (coLichSuMuonTra)
                {
                    // Nếu có lịch sử, chỉ ẩn tài nguyên thay vì xóa
                    taiNguyen.TrangThai = false;
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Tài nguyên đã được ẩn khỏi danh sách (có lịch sử mượn trả).";
                }
                else
                {
                    // Xóa hình ảnh nếu có
                    if (!string.IsNullOrEmpty(taiNguyen.HinhAnh))
                    {
                        DeleteImage(taiNguyen.HinhAnh);
                    }

                    // Xóa tài nguyên
                    _context.TaiNguyens.Remove(taiNguyen);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Tài nguyên đã được xóa thành công.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi khi xóa tài nguyên: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        private bool TaiNguyenExists(int id)
        {
            return _context.TaiNguyens.Any(e => e.TaiNguyenId == id);
        }

        // Helper method để tạo ViewBag.TheLoais
        private async Task CreateTheLoaiViewBag(int? selectedTheLoaiId = null)
        {
            try
            {
                var theLoais = await _context.TheLoais
                    .Where(tl => tl.TrangThai)
                    .Select(tl => new { tl.TheLoaiId, tl.TenTheLoai })
                    .ToListAsync();
                
                ViewBag.TheLoais = new SelectList(theLoais, "TheLoaiId", "TenTheLoai", selectedTheLoaiId);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Lỗi khi tải danh sách thể loại: {ex.Message}");
                ViewBag.TheLoais = new SelectList(new List<object>(), "TheLoaiId", "TenTheLoai", selectedTheLoaiId);
            }
        }

        // Helper method để upload hình ảnh
        private async Task<string> UploadImageAsync(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return string.Empty;

            // Validate file type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };
            var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            
            if (!allowedExtensions.Contains(fileExtension))
            {
                throw new ArgumentException($"Chỉ chấp nhận file hình ảnh: {string.Join(", ", allowedExtensions)}");
            }

            // Validate file size (max 5MB)
            if (imageFile.Length > 5 * 1024 * 1024)
            {
                throw new ArgumentException("File quá lớn! Tối đa 5MB.");
            }

            try
            {
                // Tạo thư mục uploads nếu chưa tồn tại
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Tạo thư mục con cho hình ảnh sách
                var bookImagesFolder = Path.Combine(uploadsFolder, "books");
                if (!Directory.Exists(bookImagesFolder))
                {
                    Directory.CreateDirectory(bookImagesFolder);
                }

                // Tạo tên file duy nhất
                var fileName = Guid.NewGuid().ToString() + fileExtension;
                var filePath = Path.Combine(bookImagesFolder, fileName);

                // Lưu file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                // Trả về đường dẫn tương đối
                return "/uploads/books/" + fileName;
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Lỗi khi upload file: {ex.Message}");
            }
        }

        private void DeleteImage(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return;

            var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, imagePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
} 