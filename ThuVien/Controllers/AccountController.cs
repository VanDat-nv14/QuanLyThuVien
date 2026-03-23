using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.ViewModels;

namespace ThuVien.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly SignInManager<TaiKhoan> _signInManager;
        private readonly ThuVienDbContext _context;

        public AccountController(UserManager<TaiKhoan> userManager, SignInManager<TaiKhoan> signInManager, ThuVienDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
                
                if (result.Succeeded)
                {
                    var user = await _userManager.FindByEmailAsync(model.Email);
                    if (user != null && user.TrangThai)
                    {
                        // Cập nhật lần đăng nhập cuối
                        user.LanDangNhapCuoi = DateTime.Now;
                        await _userManager.UpdateAsync(user);
                        
                        return RedirectToAction("Index", "Home");
                    }
                    else
                    {
                        await _signInManager.SignOutAsync();
                        ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa.");
                    }
                }
                else if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Tài khoản bị khóa do đăng nhập sai quá nhiều lần.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
                }
            }
            
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new TaiKhoan
                {
                    UserName = model.Email,
                    Email = model.Email,
                    HoTen = model.HoTen,
                    VaiTro = VaiTro.DocGia,
                    TrangThai = true
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "DocGia");
                    
                    // Tạo thông tin DocGia
                    var docGia = new DocGia
                    {
                        TaiKhoanId = user.Id,
                        MaDocGia = $"DG{DateTime.Now:yyyyMMddHHmmss}",
                        SoDienThoai = "",
                        DiaChi = "",
                        NgayDangKy = DateTime.Now,
                        TrangThai = true
                    };
                    
                    _context.DocGias.Add(docGia);
                    await _context.SaveChangesAsync();
                    
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Home");
                }
                
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogoutPost()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var model = new ProfileViewModel
            {
                HoTen = user.HoTen,
                Email = user.Email!,
                VaiTro = user.VaiTro.ToString(),
                LanDangNhapCuoi = user.LanDangNhapCuoi,
                NgayTaoTaiKhoan = user.NgayTao,
                TrangThaiTaiKhoan = user.TrangThai
            };

            // Lấy thống kê cho độc giả
            if (User.IsInRole("DocGia"))
            {
                var docGia = _context.DocGias.FirstOrDefault(dg => dg.TaiKhoanId == user.Id);
                if (docGia == null)
                {
                    // Tự động tạo DocGia nếu chưa có
                    docGia = new DocGia
                    {
                        TaiKhoanId = user.Id,
                        MaDocGia = $"DG{DateTime.Now:yyyyMMddHHmmss}",
                        SoDienThoai = "",
                        DiaChi = "",
                        NgayDangKy = DateTime.Now,
                        TrangThai = true
                    };
                    _context.DocGias.Add(docGia);
                    await _context.SaveChangesAsync();
                }
                
                if (docGia != null)
                {
                    model.SachDangMuon = _context.LichSuMuonTras
                        .Count(ls => ls.DocGiaId == docGia.DocGiaId && ls.TrangThai == TrangThaiMuonTra.DangMuon);
                    
                    model.DangKyChoDuyet = _context.DangKyMuons
                        .Count(dk => dk.DocGiaId == docGia.DocGiaId && dk.TrangThai == TrangThaiDangKy.ChoDuyet);
                    
                    model.SachDaTra = _context.LichSuMuonTras
                        .Count(ls => ls.DocGiaId == docGia.DocGiaId && ls.TrangThai == TrangThaiMuonTra.DaTra);
                }
            }

            // Tự động tạo ThuThu nếu là thủ thư và chưa có record
            if (User.IsInRole("ThuThu"))
            {
                var thuThu = _context.ThuThus.FirstOrDefault(tt => tt.TaiKhoanId == user.Id);
                if (thuThu == null)
                {
                    thuThu = new ThuThu
                    {
                        TaiKhoanId = user.Id,
                        MaThuThu = $"LIB{DateTime.Now:yyyyMMddHHmmss}",
                        SoDienThoai = "",
                        NgayVaoLam = DateTime.Now,
                        TrangThai = true
                    };
                    _context.ThuThus.Add(thuThu);
                    await _context.SaveChangesAsync();
                }
            }

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    user.HoTen = model.HoTen;
                    var result = await _userManager.UpdateAsync(user);
                    
                    if (result.Succeeded)
                    {
                        TempData["Success"] = "Cập nhật thông tin thành công!";
                        return RedirectToAction("Profile");
                    }
                    
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            
            return View(model);
        }
    }
} 