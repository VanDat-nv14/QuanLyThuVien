using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuVien.Data;
using ThuVien.Models;
using System;
using System.Threading.Tasks;

namespace ThuVien.Controllers
{
    [Authorize]
    public class TheLoaiController : Controller
    {
        private readonly ThuVienDbContext _context;

        public TheLoaiController(ThuVienDbContext context)
        {
            _context = context;
        }

        // GET: TheLoai
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Index(string? keyword, string? trangThai, int page = 1)
        {
            // Lưu các tham số tìm kiếm vào ViewBag
            ViewBag.CurrentKeyword = keyword;
            ViewBag.CurrentTrangThai = trangThai;
            ViewBag.CurrentPage = page;

            var query = _context.TheLoais
                .Include(tl => tl.TaiNguyens)
                .AsQueryable();

            // Tìm kiếm theo từ khóa
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(tl => 
                    tl.TenTheLoai.Contains(keyword) || 
                    (tl.MoTa != null && tl.MoTa.Contains(keyword))
                );
            }

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(trangThai))
            {
                bool isActive = trangThai.ToLower() == "true";
                query = query.Where(tl => tl.TrangThai == isActive);
            }

            // Sắp xếp và phân trang
            var theLoais = await query
                .OrderBy(tl => tl.TenTheLoai)
                .Skip((page - 1) * 12)
                .Take(12)
                .ToListAsync();

            // Đếm tổng số để phân trang
            var totalCount = await query.CountAsync();
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / 12);

            return View(theLoais);
        }

        // GET: TheLoai/Details/5
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Details(int id)
        {
            var theLoai = await _context.TheLoais
                .Include(tl => tl.TaiNguyens)
                .FirstOrDefaultAsync(tl => tl.TheLoaiId == id);

            if (theLoai == null)
            {
                return NotFound();
            }

            return View(theLoai);
        }

        // GET: TheLoai/Create
        [Authorize(Roles = "QuanTri,ThuThu")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: TheLoai/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Create([Bind("TenTheLoai,MoTa,TrangThai")] TheLoai theLoai)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra tên thể loại đã tồn tại chưa
                var existingTheLoai = await _context.TheLoais
                    .FirstOrDefaultAsync(tl => tl.TenTheLoai.ToLower() == theLoai.TenTheLoai.ToLower());
                
                if (existingTheLoai != null)
                {
                    ModelState.AddModelError("TenTheLoai", "Tên thể loại đã tồn tại.");
                    return View(theLoai);
                }

                _context.Add(theLoai);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm thể loại thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(theLoai);
        }

        // GET: TheLoai/Edit/5
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Edit(int id)
        {
            var theLoai = await _context.TheLoais.FindAsync(id);
            if (theLoai == null)
            {
                return NotFound();
            }
            return View(theLoai);
        }

        // POST: TheLoai/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Edit(int id, [Bind("TheLoaiId,TenTheLoai,MoTa,TrangThai")] TheLoai theLoai)
        {
            if (id != theLoai.TheLoaiId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Kiểm tra tên thể loại đã tồn tại chưa (trừ thể loại hiện tại)
                    var existingTheLoai = await _context.TheLoais
                        .FirstOrDefaultAsync(tl => tl.TenTheLoai.ToLower() == theLoai.TenTheLoai.ToLower() 
                                                 && tl.TheLoaiId != theLoai.TheLoaiId);
                    
                    if (existingTheLoai != null)
                    {
                        ModelState.AddModelError("TenTheLoai", "Tên thể loại đã tồn tại.");
                        return View(theLoai);
                    }

                    _context.Update(theLoai);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật thể loại thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TheLoaiExists(theLoai.TheLoaiId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(theLoai);
        }

        // GET: TheLoai/Delete/5
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> Delete(int id)
        {
            var theLoai = await _context.TheLoais
                .Include(tl => tl.TaiNguyens)
                .FirstOrDefaultAsync(tl => tl.TheLoaiId == id);

            if (theLoai == null)
            {
                return NotFound();
            }

            // Kiểm tra xem thể loại có sách nào không
            if (theLoai.TaiNguyens.Any())
            {
                TempData["Error"] = "Không thể xóa thể loại này vì đang có sách thuộc thể loại này.";
                return RedirectToAction(nameof(Index));
            }

            return View(theLoai);
        }

        // POST: TheLoai/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QuanTri,ThuThu")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var theLoai = await _context.TheLoais
                .Include(tl => tl.TaiNguyens)
                .FirstOrDefaultAsync(tl => tl.TheLoaiId == id);

            if (theLoai == null)
            {
                return NotFound();
            }

            // Kiểm tra xem thể loại có sách nào không
            if (theLoai.TaiNguyens.Any())
            {
                TempData["Error"] = "Không thể xóa thể loại này vì đang có sách thuộc thể loại này.";
                return RedirectToAction(nameof(Index));
            }

            _context.TheLoais.Remove(theLoai);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Xóa thể loại thành công!";
            return RedirectToAction(nameof(Index));
        }

        private bool TheLoaiExists(int id)
        {
            return _context.TheLoais.Any(e => e.TheLoaiId == id);
        }
    }
} 