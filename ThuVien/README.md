# Hệ Thống Quản Lý Thư Viện Thời Gian Thực

## Mô tả
Hệ thống quản lý thư viện hiện đại với các tính năng thời gian thực, được xây dựng bằng ASP.NET Core 8.0 MVC và SQL Server.

## Công nghệ sử dụng
- **Backend**: ASP.NET Core 8.0 MVC
- **Database**: SQL Server (Server Name: DatNguyen)
- **ORM**: Entity Framework Core 8.0 (Code First)
- **Authentication**: ASP.NET Core Identity
- **Realtime**: WebSocket thuần
- **Frontend**: Bootstrap 5, FontAwesome, Toastr.js
- **Kiến trúc**: MVC Pattern, Repository Pattern, Service Layer

## Tính năng chính

### 🔐 Phân quyền người dùng
- **Quản trị viên**: Toàn quyền quản lý hệ thống
- **Thủ thư**: Quản lý mượn/trả sách, duyệt đăng ký
- **Độc giả**: Đăng ký mượn sách, xem lịch sử

### 📚 Quản lý tài nguyên
- Quản lý sách và tài liệu học tập
- Phân loại theo thể loại
- Theo dõi số lượng tồn kho
- Cảnh báo tài nguyên sắp hết

### 📝 Đăng ký mượn/trả realtime
- Đăng ký mượn sách online
- Duyệt/từ chối đăng ký tức thì
- Thông báo realtime cho tất cả bên liên quan
- Quản lý lịch sử mượn trả

### 🔔 Hệ thống thông báo thời gian thực
- WebSocket thuần cho thông báo tức thì
- Thông báo đa dạng: thông tin, cảnh báo, xác nhận
- Badge đếm thông báo chưa đọc
- Toast notifications với âm thanh

### 📋 Đặt chỗ và gia hạn
- Đặt chỗ khi tài nguyên hết
- Thông báo khi có sẵn trở lại
- Tối ưu phân phối tài nguyên

## Cấu trúc Database (3NF)

### Bảng chính:
- **AspNetUsers** (TaiKhoan): Quản lý người dùng và phân quyền
- **DocGias**: Thông tin độc giả
- **ThuThus**: Thông tin thủ thư
- **TaiNguyens**: Sách và tài liệu
- **TheLoais**: Phân loại tài nguyên
- **DangKyMuons**: Đăng ký mượn sách
- **LichSuMuonTras**: Lịch sử mượn trả
- **DatChos**: Đặt chỗ tài nguyên
- **ThongBaos**: Thông báo hệ thống

## Cài đặt và chạy

### Yêu cầu hệ thống:
- .NET 8.0 SDK
- SQL Server (tên server: DatNguyen)
- Visual Studio 2022 hoặc VS Code

### Bước 1: Clone dự án
```bash
git clone <repository-url>
cd ThuVien
```

### Bước 2: Cấu hình Database
Kiểm tra connection string trong `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=DatNguyen;Database=ThuVienDB;Trusted_Connection=true;MultipleActiveResultSets=true;TrustServerCertificate=true;"
  }
}
```

### Bước 3: Cài đặt packages
```bash
dotnet restore
```

### Bước 4: Tạo database
```bash
dotnet ef database update
```

### Bước 5: Chạy ứng dụng
```bash
dotnet run
```

Ứng dụng sẽ chạy tại: `https://localhost:7228` hoặc `http://localhost:5169`

## Tài khoản mặc định

Hệ thống tự động tạo các tài khoản demo:

### 👑 Quản trị viên
- **Email**: admin@library.system
- **Mật khẩu**: Admin@2024

### 👨‍💼 Thủ thư
- **Email**: librarian@library.system
- **Mật khẩu**: Librarian@2024

### 👤 Độc giả
- **Email**: reader@library.system
- **Mật khẩu**: Reader@2024

## Tính năng Realtime

### WebSocket Connection
- URL: `wss://localhost:7228/ws`
- Tự động kết nối khi đăng nhập
- Reconnect tự động khi mất kết nối
- Ping/Pong để duy trì kết nối

### Các loại thông báo realtime:
1. **Đăng ký mượn mới** → Gửi cho thủ thư
2. **Duyệt/từ chối đăng ký** → Gửi cho độc giả
3. **Tài nguyên sắp hết** → Gửi cho quản trị
4. **Tài nguyên có sẵn** → Gửi cho người đặt chỗ

## API Endpoints

### Authentication
- `GET /Account/Login` - Trang đăng nhập
- `POST /Account/Login` - Xử lý đăng nhập
- `GET /Account/Register` - Trang đăng ký
- `POST /Account/Register` - Xử lý đăng ký

### Tài nguyên
- `GET /TaiNguyen` - Danh sách tài nguyên
- `GET /TaiNguyen/Details/{id}` - Chi tiết tài nguyên
- `POST /TaiNguyen/Create` - Thêm tài nguyên (Thủ thư+)
- `POST /TaiNguyen/CapNhatSoLuong` - Cập nhật số lượng
- `POST /TaiNguyen/DatCho` - Đặt chỗ tài nguyên

### Đăng ký mượn
- `GET /DangKy` - Danh sách đăng ký (Độc giả)
- `GET /DangKy/QuanLy` - Quản lý đăng ký (Thủ thư+)
- `POST /DangKy/Create` - Tạo đăng ký mượn
- `POST /DangKy/Duyet` - Duyệt đăng ký
- `POST /DangKy/TuChoi` - Từ chối đăng ký

## Cấu trúc thư mục

```
ThuVien/
├── Controllers/          # MVC Controllers
├── Models/              # Entity Models
├── ViewModels/          # View Models
├── Views/               # Razor Views
├── Services/            # Business Logic Services
├── Data/                # DbContext và Database config
├── wwwroot/             # Static files
│   ├── css/            # Stylesheets
│   ├── js/             # JavaScript files
│   └── lib/            # Third-party libraries
└── Migrations/          # EF Core Migrations
```

## Tối ưu hóa và Performance

### Realtime Optimization
- WebSocket connection pooling
- Efficient message routing
- Automatic reconnection
- Memory management cho connections

### Database Optimization
- Indexing cho các trường thường query
- Lazy loading cho navigation properties
- Pagination cho danh sách lớn
- Caching cho static data

### UI/UX Optimization
- Responsive design với Bootstrap
- Progressive loading
- Toast notifications
- Auto-refresh cho realtime data

## Bảo mật

### Authentication & Authorization
- ASP.NET Core Identity
- Role-based access control
- Secure password policies
- CSRF protection

### Data Security
- SQL injection prevention (EF Core)
- XSS protection
- Secure WebSocket connections
- Input validation

## Troubleshooting

### Lỗi thường gặp:

1. **Lỗi kết nối database**:
   - Kiểm tra SQL Server có chạy không
   - Xác nhận tên server trong connection string

2. **Lỗi migration**:
   ```bash
   dotnet ef migrations remove
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

3. **Lỗi WebSocket**:
   - Kiểm tra HTTPS certificate
   - Xem browser console để debug

## Đóng góp

1. Fork dự án
2. Tạo feature branch
3. Commit changes
4. Push to branch
5. Create Pull Request

## License

MIT License - xem file LICENSE để biết thêm chi tiết.

## Liên hệ

- **Developer**: [Tên của bạn]
- **Email**: [Email của bạn]
- **GitHub**: [GitHub profile]

---

**Cảm ơn bạn đã sử dụng Hệ Thống Quản Lý Thư Viện!** 📚✨ 