using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using ThuVien.ViewModels;

namespace ThuVien.Controllers
{
    [Authorize(Roles = "QuanTri")]
    public class UserManagementController : Controller
    {
        private readonly UserManager<TaiKhoan> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ThuVienDbContext _context;

        public UserManagementController(
            UserManager<TaiKhoan> userManager,
            RoleManager<IdentityRole> roleManager,
            ThuVienDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: UserManagement
        public async Task<IActionResult> Index(string? searchTerm, string? roleFilter, int page = 1)
        {
            var query = _userManager.Users.AsQueryable();

            // Filter by search term
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(u => u.HoTen.Contains(searchTerm) || u.Email.Contains(searchTerm));
            }

            // Filter by role
            if (!string.IsNullOrEmpty(roleFilter))
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(roleFilter);
                var userIds = usersInRole.Select(u => u.Id);
                query = query.Where(u => userIds.Contains(u.Id));
            }

            // Pagination
            int pageSize = 10;
            var totalUsers = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalUsers / pageSize);

            var users = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Get user roles and additional info
            var userViewModels = new List<UserManagementViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var userViewModel = new UserManagementViewModel
                {
                    Id = user.Id,
                    HoTen = user.HoTen,
                    Email = user.Email!,
                    VaiTro = user.VaiTro,
                    TrangThai = user.TrangThai,
                    NgayTao = user.NgayTao,
                    LanDangNhapCuoi = user.LanDangNhapCuoi,
                    Roles = roles.ToList()
                };

                // Get additional info based on role
                if (user.VaiTro == VaiTro.DocGia)
                {
                    var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user.Id);
                    if (docGia != null)
                    {
                        userViewModel.MaNguoiDung = docGia.MaDocGia;
                        userViewModel.SoDienThoai = docGia.SoDienThoai;
                        userViewModel.DiaChi = docGia.DiaChi;
                    }
                }
                else if (user.VaiTro == VaiTro.ThuThu)
                {
                    var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user.Id);
                    if (thuThu != null)
                    {
                        userViewModel.MaNguoiDung = thuThu.MaThuThu;
                        userViewModel.SoDienThoai = thuThu.SoDienThoai;
                    }
                }

                userViewModels.Add(userViewModel);
            }

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalUsers = totalUsers;

            // Get available roles for filter
            ViewBag.Roles = new SelectList(await _roleManager.Roles.ToListAsync(), "Name", "Name");

            return View(userViewModels);
        }

        // GET: UserManagement/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var userViewModel = new UserManagementViewModel
            {
                Id = user.Id,
                HoTen = user.HoTen,
                Email = user.Email!,
                VaiTro = user.VaiTro,
                TrangThai = user.TrangThai,
                NgayTao = user.NgayTao,
                LanDangNhapCuoi = user.LanDangNhapCuoi,
                Roles = roles.ToList()
            };

            // Get additional info based on role
            if (user.VaiTro == VaiTro.DocGia)
            {
                var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user.Id);
                if (docGia != null)
                {
                    userViewModel.MaNguoiDung = docGia.MaDocGia;
                    userViewModel.SoDienThoai = docGia.SoDienThoai;
                    userViewModel.DiaChi = docGia.DiaChi;
                    userViewModel.NgayDangKy = docGia.NgayDangKy;
                }
            }
            else if (user.VaiTro == VaiTro.ThuThu)
            {
                var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user.Id);
                if (thuThu != null)
                {
                    userViewModel.MaNguoiDung = thuThu.MaThuThu;
                    userViewModel.SoDienThoai = thuThu.SoDienThoai;
                    userViewModel.NgayVaoLam = thuThu.NgayVaoLam;
                }
            }

            return View(userViewModel);
        }

        // GET: UserManagement/Create
        public IActionResult Create()
        {
            ViewBag.VaiTros = new SelectList(Enum.GetValues(typeof(VaiTro)), "VaiTro");
            return View();
        }

        // POST: UserManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new TaiKhoan
                {
                    UserName = model.Email,
                    Email = model.Email,
                    HoTen = model.HoTen,
                    VaiTro = model.VaiTro,
                    TrangThai = model.TrangThai,
                    NgayTao = DateTime.Now
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                
                if (result.Succeeded)
                {
                    // Add to role based on VaiTro
                    string roleName = model.VaiTro switch
                    {
                        VaiTro.QuanTri => "QuanTri",
                        VaiTro.ThuThu => "ThuThu",
                        VaiTro.DocGia => "DocGia",
                        _ => "DocGia"
                    };

                    await _userManager.AddToRoleAsync(user, roleName);

                    // Create additional info based on role
                    if (model.VaiTro == VaiTro.DocGia)
                    {
                        var docGia = new DocGia
                        {
                            TaiKhoanId = user.Id,
                            MaDocGia = $"DG{DateTime.Now:yyyyMMddHHmmss}",
                            SoDienThoai = model.SoDienThoai ?? "",
                            DiaChi = model.DiaChi ?? "",
                            NgayDangKy = DateTime.Now,
                            TrangThai = true
                        };
                        _context.DocGias.Add(docGia);
                    }
                    else if (model.VaiTro == VaiTro.ThuThu)
                    {
                        var thuThu = new ThuThu
                        {
                            TaiKhoanId = user.Id,
                            MaThuThu = $"LIB{DateTime.Now:yyyyMMddHHmmss}",
                            SoDienThoai = model.SoDienThoai ?? "",
                            NgayVaoLam = DateTime.Now,
                            TrangThai = true
                        };
                        _context.ThuThus.Add(thuThu);
                    }

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Tạo người dùng thành công!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            ViewBag.VaiTros = new SelectList(Enum.GetValues(typeof(VaiTro)), "VaiTro");
            return View(model);
        }

        // GET: UserManagement/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var model = new EditUserViewModel
            {
                Id = user.Id,
                HoTen = user.HoTen,
                Email = user.Email ?? "",
                VaiTro = user.VaiTro,
                TrangThai = user.TrangThai
            };

            // Get additional info based on role
            if (user.VaiTro == VaiTro.DocGia)
            {
                var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user.Id);
                if (docGia != null)
                {
                    model.SoDienThoai = docGia.SoDienThoai;
                    model.DiaChi = docGia.DiaChi;
                }
            }
            else if (user.VaiTro == VaiTro.ThuThu)
            {
                var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user.Id);
                if (thuThu != null)
                {
                    model.SoDienThoai = thuThu.SoDienThoai;
                }
            }

            ViewBag.VaiTros = new SelectList(Enum.GetValues(typeof(VaiTro)), "VaiTro");
            return View(model);
        }

        // POST: UserManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, EditUserViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    return NotFound();
                }

                user.HoTen = model.HoTen;
                user.VaiTro = model.VaiTro;
                user.TrangThai = model.TrangThai;

                var result = await _userManager.UpdateAsync(user);
                
                if (result.Succeeded)
                {
                    // Update additional info based on role
                    if (model.VaiTro == VaiTro.DocGia)
                    {
                        var docGia = await _context.DocGias.FirstOrDefaultAsync(dg => dg.TaiKhoanId == user.Id);
                        if (docGia != null)
                        {
                            docGia.SoDienThoai = model.SoDienThoai ?? "";
                            docGia.DiaChi = model.DiaChi ?? "";
                        }
                    }
                    else if (model.VaiTro == VaiTro.ThuThu)
                    {
                        var thuThu = await _context.ThuThus.FirstOrDefaultAsync(tt => tt.TaiKhoanId == user.Id);
                        if (thuThu != null)
                        {
                            thuThu.SoDienThoai = model.SoDienThoai ?? "";
                        }
                    }

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Cập nhật người dùng thành công!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            ViewBag.VaiTros = new SelectList(Enum.GetValues(typeof(VaiTro)), "VaiTro");
            return View(model);
        }

        // POST: UserManagement/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng" });
            }

            // Check if user is trying to delete themselves
            var currentUser = await _userManager.GetUserAsync(User);
            if (user.Id == currentUser?.Id)
            {
                return Json(new { success = false, message = "Không thể xóa tài khoản của chính mình" });
            }

            var result = await _userManager.DeleteAsync(user);
            
            if (result.Succeeded)
            {
                return Json(new { success = true, message = "Xóa người dùng thành công" });
            }

            return Json(new { success = false, message = "Có lỗi xảy ra khi xóa người dùng" });
        }

        // POST: UserManagement/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng" });
            }

            // Check if user is trying to toggle their own status
            var currentUser = await _userManager.GetUserAsync(User);
            if (user.Id == currentUser?.Id)
            {
                return Json(new { success = false, message = "Không thể thay đổi trạng thái tài khoản của chính mình" });
            }

            user.TrangThai = !user.TrangThai;
            var result = await _userManager.UpdateAsync(user);
            
            if (result.Succeeded)
            {
                var status = user.TrangThai ? "kích hoạt" : "khóa";
                return Json(new { success = true, message = $"Đã {status} người dùng thành công", newStatus = user.TrangThai });
            }

            return Json(new { success = false, message = "Có lỗi xảy ra khi thay đổi trạng thái" });
        }

        // POST: UserManagement/ResetPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng" });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
            
            if (result.Succeeded)
            {
                return Json(new { success = true, message = "Đặt lại mật khẩu thành công" });
            }

            return Json(new { success = false, message = "Có lỗi xảy ra khi đặt lại mật khẩu" });
        }

        // GET: UserManagement/UserStats
        public async Task<IActionResult> UserStats()
        {
            var quanTriUsers = await _userManager.GetUsersInRoleAsync("QuanTri");
            var thuThuUsers = await _userManager.GetUsersInRoleAsync("ThuThu");
            var docGiaUsers = await _userManager.GetUsersInRoleAsync("DocGia");

            var stats = new UserStatsViewModel
            {
                TotalUsers = await _userManager.Users.CountAsync(),
                ActiveUsers = await _userManager.Users.CountAsync(u => u.TrangThai),
                InactiveUsers = await _userManager.Users.CountAsync(u => !u.TrangThai),
                QuanTriCount = quanTriUsers,
                ThuThuCount = thuThuUsers,
                DocGiaCount = docGiaUsers,
                NewUsersThisMonth = await _userManager.Users.CountAsync(u => u.NgayTao >= DateTime.Now.AddMonths(-1)),
                UsersLoggedInToday = await _userManager.Users.CountAsync(u => u.LanDangNhapCuoi >= DateTime.Today)
            };

            return View(stats);
        }
    }
} 