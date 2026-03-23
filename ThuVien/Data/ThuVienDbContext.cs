using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ThuVien.Models;

namespace ThuVien.Data
{
    public class ThuVienDbContext : IdentityDbContext<TaiKhoan>
    {
        public ThuVienDbContext(DbContextOptions<ThuVienDbContext> options) : base(options)
        {
        }

        // DbSets
        public DbSet<DocGia> DocGias { get; set; }
        public DbSet<ThuThu> ThuThus { get; set; }
        public DbSet<TaiNguyen> TaiNguyens { get; set; }
        public DbSet<TheLoai> TheLoais { get; set; }
        public DbSet<DangKyMuon> DangKyMuons { get; set; }
        public DbSet<LichSuMuonTra> LichSuMuonTras { get; set; }
        public DbSet<DatCho> DatChos { get; set; }
        public DbSet<ThongBao> ThongBaos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure TaiKhoan relationships
            modelBuilder.Entity<DocGia>()
                .HasOne(d => d.TaiKhoan)
                .WithOne(t => t.DocGia)
                .HasForeignKey<DocGia>(d => d.TaiKhoanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ThuThu>()
                .HasOne(t => t.TaiKhoan)
                .WithOne(tk => tk.ThuThu)
                .HasForeignKey<ThuThu>(t => t.TaiKhoanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure TaiNguyen relationships
            modelBuilder.Entity<TaiNguyen>()
                .HasOne(tn => tn.TheLoai)
                .WithMany(tl => tl.TaiNguyens)
                .HasForeignKey(tn => tn.TheLoaiId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure DangKyMuon relationships
            modelBuilder.Entity<DangKyMuon>()
                .HasOne(dk => dk.DocGia)
                .WithMany(dg => dg.DangKyMuons)
                .HasForeignKey(dk => dk.DocGiaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DangKyMuon>()
                .HasOne(dk => dk.TaiNguyen)
                .WithMany(tn => tn.DangKyMuons)
                .HasForeignKey(dk => dk.TaiNguyenId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DangKyMuon>()
                .HasOne(dk => dk.ThuThuXuLy)
                .WithMany(tt => tt.DangKyMuonsXuLy)
                .HasForeignKey(dk => dk.ThuThuXuLyId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure LichSuMuonTra relationships
            modelBuilder.Entity<LichSuMuonTra>()
                .HasOne(ls => ls.DocGia)
                .WithMany(dg => dg.LichSuMuonTras)
                .HasForeignKey(ls => ls.DocGiaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LichSuMuonTra>()
                .HasOne(ls => ls.TaiNguyen)
                .WithMany(tn => tn.LichSuMuonTras)
                .HasForeignKey(ls => ls.TaiNguyenId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LichSuMuonTra>()
                .HasOne(ls => ls.ThuThuChoMuon)
                .WithMany(tt => tt.LichSuMuonTrasXuLy)
                .HasForeignKey(ls => ls.ThuThuChoMuonId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LichSuMuonTra>()
                .HasOne(ls => ls.ThuThuNhanTra)
                .WithMany()
                .HasForeignKey(ls => ls.ThuThuNhanTraId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure DatCho relationships
            modelBuilder.Entity<DatCho>()
                .HasOne(dc => dc.DocGia)
                .WithMany(dg => dg.DatChos)
                .HasForeignKey(dc => dc.DocGiaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DatCho>()
                .HasOne(dc => dc.TaiNguyen)
                .WithMany(tn => tn.DatChos)
                .HasForeignKey(dc => dc.TaiNguyenId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure ThongBao relationships
            modelBuilder.Entity<ThongBao>()
                .HasOne(tb => tb.TaiKhoan)
                .WithMany()
                .HasForeignKey(tb => tb.TaiKhoanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure unique constraints
            modelBuilder.Entity<DocGia>()
                .HasIndex(d => d.MaDocGia)
                .IsUnique();

            modelBuilder.Entity<ThuThu>()
                .HasIndex(t => t.MaThuThu)
                .IsUnique();

            modelBuilder.Entity<TaiNguyen>()
                .HasIndex(t => t.MaTaiNguyen)
                .IsUnique();

            modelBuilder.Entity<TheLoai>()
                .HasIndex(t => t.TenTheLoai)
                .IsUnique();

            // Seed initial data
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Seed TheLoai
            modelBuilder.Entity<TheLoai>().HasData(
                new TheLoai { TheLoaiId = 1, TenTheLoai = "Khoa học máy tính", MoTa = "Sách về lập trình, thuật toán, AI" },
                new TheLoai { TheLoaiId = 2, TenTheLoai = "Toán học", MoTa = "Sách về toán học các cấp" },
                new TheLoai { TheLoaiId = 3, TenTheLoai = "Văn học", MoTa = "Tiểu thuyết, thơ ca, văn học" },
                new TheLoai { TheLoaiId = 4, TenTheLoai = "Kinh tế", MoTa = "Sách về kinh tế, quản trị" },
                new TheLoai { TheLoaiId = 5, TenTheLoai = "Khoa học tự nhiên", MoTa = "Vật lý, hóa học, sinh học" }
            );
        }
    }
} 