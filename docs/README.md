# NetMonitor

API quản lý và theo dõi thiết bị mạng (router, switch, server), viết bằng ASP.NET Core.

Mình làm đồ án này để tự học backend .NET và tận dụng kiến thức mạng đã học ở trường. Ý tưởng: lưu danh sách thiết bị vào database, cứ vài phút ping thử xem máy nào còn sống, ghi lại lịch sử, rồi tính tỷ lệ uptime và báo khi có thiết bị ngừng hoạt động. Dự án đang làm dần theo từng ngày, tiến độ ghi ở mục Lộ trình bên dưới.

## Chức năng

Đã có:

- Khung solution chia 4 lớp (Domain, Application, Infrastructure, Api)
- 4 bảng trong SQL Server: DeviceGroup, Device, CheckLog, User
- Migration tạo database và dữ liệu mẫu (1 nhóm, 3 thiết bị)
- Swagger để xem và thử API
- CRUD thiết bị qua '/api/devices':
    - Xem danh sách có phân trang kèm tổng số dòng và tổng số trang
    - Tìm kiếm theo tên, địa chỉ IP, vị trí
    - Lọc theo trạng thái, loại thiết bị, nhóm
    - Xem chi tiết, thêm, sửa, xóa 
- Kiểm tra dữ liệu đầu vào (tên, địa chỉ IP, cổng, loại thiết bị, nhóm tồn tại)
- Dùng DTO tách khỏi entity, cấu trúc controller, service, repository

- Chặn trùng địa chỉ IP thiết bị (nhận ra cả IPv6 viết khác dạng) và trùng tên nhóm, kiểm tra trong code và bằng unique index trong database
- Kiểm tra dữ liệu đầu vào (tên, địa chỉ IP, cổng, loại thiết bị, nhóm tồn tại), sai thì trả 400 kèm lỗi từng trường
- Xử lý lỗi tập trung: lỗi bất ngờ trả về JSON gọn kèm traceId, không lộ chi tiết nội bộ;      trùng dữ liệu trả 409
- Ghi log bằng Serilog ra màn hình và file theo ngày

- Đăng nhập bằng JWT (/api/auth/login), mật khẩu băm BCrypt, không lưu mật khẩu gốc
- Phần quyền Admin / Viewer: mọi API đều yêu cầu đăng nhập, Viewer chỉ được xem, Admin được thêm, sửa, xóa
- Quản lí tài khảon qua /api/users (chỉ Admin), tài khoản Admin đầu tiên tự tạo từ cấu hình bí mật
- 

Dự kiến:

- Đăng nhập bằng JWT, phân quyền Admin / Viewer
- Service chạy nền kiểm tra thiết bị định kỳ (ping ICMP, kiểm tra cổng TCP) và lưu lịch sử
- Thống kê uptime, thiết bị hay lỗi nhất

## API hiện có
**Đăng nhập (không cần token, trừ `me`):
- POST /api/auth/login
- GET /api/auth/me

Thiết bị (xem: mọi tài khoản; thêm, sửa, xóa: Admin):

- GET /api/devices (tham số: page, pageSize, search, status, type, groupId)
- GET /api/devices/{id}
- POST /api/devices
- PUT /api/devices/{id}
- DELETE /api/devices/{id}

Nhóm:

- GET /api/groups
- GET /api/groups/{id}
- POST /api/groups
- PUT /api/groups/{id}
- DELETE /api/groups/{id}

Tài khoản (chỉ Admmin):
- GET /api/users
- GET /api/users/{id}
- POST /api/users

Mã trả về: 200 (thành công), 201 (tạo xong), 204 (xóa xong), 400 (dữ liệu sai), 401 (chưa đăng nhập hoặc token sai, hết hạn), 403 (đã đăng nhập nhưng không đủ quyền), 404 (không tìm thấy), 409 (trùng dữ liệu), 500 (lỗi server).

## Công nghệ

- C#, ASP.NET Core Web API (.NET 10)
- Entity Framework Core 10, SQL Server 2022 (chạy bằng Docker)
- Xác thực JWT (JwtBearer), băm mật khẩu BCrypt (BCrypt.Net-Next)
- Swagger (Swashbuckle), Serilog (log ra console và file)
- xUnit, Moq (viết test ở các ngày sau)

## Cấu trúc dự án

```
NetMonitor/
├── src/
│   ├── NetMonitor.Domain/          entity, enum
│   ├── NetMonitor.Application/     logic nghiệp vụ, DTO, interface
│   ├── NetMonitor.Infrastructure/  EF Core, DbContext, repository, băm mật khẩu
│   └── NetMonitor.Api/             controller, middleware, tạo và kiểm tra token, Program.cs
├── tests/
│   └── NetMonitor.Tests/           unit test
└── docs/                           ghi chép từng ngày
```

Các lớp ngoài phụ thuộc vào lớp lõi: Api dùng Application và Infrastructure, Infrastructure dùng Application, Application dùng Domain. Domain không tham chiếu project nào khác.

## Mô hình dữ liệu

- `DeviceGroup` 1 - n `Device`: một nhóm có nhiều thiết bị. Xóa nhóm thì thiết bị giữ lại, chỉ bỏ liên kết nhóm. Tên nhóm không được trùng.
- `Device` 1 - n `CheckLog`: mỗi lần kiểm tra thiết bị ghi một dòng log. Xóa thiết bị thì log xóa theo. Địa chỉ IP thiết bị không được trùng.
- `User`: tài khoản đăng nhập, có vai trò Admin hoặc Viewer. Tên đăng nhập không được trùng, mật khẩu chỉ lưu dạng băm BCrypt.

## Chạy thử

### Cần có

- .NET SDK 10
- Docker Desktop (đang chạy)
- Git
- Công cụ migration: `dotnet tool install --global dotnet-ef --version "10.0.*"`

### Các bước

1. Lấy code về:

```bash
git clone https://github.com/VGK23/NetMonitor.git
cd NetMonitor
```

2. Chạy SQL Server bằng Docker:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<mat-khau>" -p 1433:1433 --name sql-dev -d mcr.microsoft.com/mssql/server:2022-latest
```

Mật khẩu cần ít nhất 8 ký tự, có chữ hoa, chữ thường, số và ký tự đặc biệt, nếu không container sẽ tự tắt. Kiểm tra bằng `docker ps`, phải thấy `sql-dev` ở trạng thái `Up`.

3. Lưu chuỗi kết nối bằng user-secrets để không lộ mật khẩu (file mẫu ở `src/NetMonitor.Api/appsettings.Example.json`):

```bash
dotnet user-secrets init --project src/NetMonitor.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=NetMonitor;User Id=sa;Password=<mat-khau>;TrustServerCertificate=True" --project src/NetMonitor.Api
dotnet user-secrets set "Jwt:Key" "<chuoi-bi-mat-dai-it-nhat-32-ky-tu>" --project src/NetMonitor.Api
dotnet user-secrets set "Seed:AdminUsername" "admin" --project src/NetMonitor.Api
dotnet user-secrets set "Seed:AdminPassword" "<mat-khau-admin-it-nhat-8-ky-tu>" --project src/NetMonitor.Api
```
Tạo khóa ngẫu nhiên bằng `openssl rand -base64 48`. Khóa này dùng để ký token, ai có khóa là tự tạo được token Admin nên không được đưa lên GitHub. Thiếu hoặc quá ngắn khóa thì API báo lỗi ngay khi khởi động.

4. Tạo database:

```bash
dotnet ef database update -p src/NetMonitor.Infrastructure -s src/NetMonitor.Api
```

5. Chạy API:

```bash
dotnet run --project src/NetMonitor.Api
```
Lần chạy đầu tiên, terminal in dòng "Đã tạo tài khoản Admin đầu tiên". Tài khoản này chỉ được tạo khi bảng Users đang trống.

6. Mở `http://localhost:<port>/swagger` để thử API. Cổng xem ở dòng `Now listening on` trong terminal (máy mình là 5145). Gọi `POST /api/auth/login` bằng tài khoản Admin ở bước 3, copy `token` trong kết quả, bấm nút Authorize ở góc trên Swagger, dán token (không cần gõ chữ `Bearer`), rồi thử các API khác.

File log nằm ở `src/NetMonitor.Api/logs/` (mỗi ngày một file, giữ 14 ngày gần nhất, đã được Git bỏ qua).

### Gặp lỗi?

Các lỗi mình đã gặp khi làm dự án kèm cách sửa nằm trong thư mục docs: 
- [Mục lỗi ở Ngày 1](ngay-01.docx)
- [Mục lỗi ở Ngày 2](ngay-02.docx)
- [Mục lỗi ở Ngày 3](ngay-03.docx)
- [Mục lỗi ở Ngày 4](ngay-04.docx)

## Lộ trình

- [x] Ngày 1: dựng khung solution, entity, DbContext, migration, dữ liệu mẫu
- [x] Ngày 2: CRUD thiết bị, DTO, phân trang, tìm kiếm
- [x] Ngày 3: Xử lý lỗi tập trung, ghi log, quản lý nhóm, chặn trùng IP
- [x] Đăng nhập JWT, phân quyền Admin / Viewer
- [ ] Service chạy nền kiểm tra thiết bị định kỳ
- [ ] API thống kê uptime
- [ ] Unit test (xUnit + Moq)
- [ ] Docker Compose (API + SQL Server)

## Nhật ký học

Ghi chép từng ngày nằm trong thư mục [docs]():

- [Ngày 1: dựng khung dự án](ngay-01.docx)
- [Ngày 2: CRUD thiết bị, DTO, phân trang, tìm kiếm](ngay-02.docx)
- [Ngày 3: xử lý lỗi tập trung, ghi log, quản lý nhóm, chặn trùng IP](ngay-03.docx)
- [Ngày 4: đăng nhập JWT, băm mật khẩu BCrypt, phân quyền](ngay-04.docx)

## Tác giả

Võ Gia Kiệt - [GitHub](https://github.com/VGK23)
