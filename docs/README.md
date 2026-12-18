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

- Đăng nhập bằng JWT (`/api/auth/login`), mật khẩu băm BCrypt, không lưu mật khẩu gốc
- Phần quyền Admin / Viewer: mọi API đều yêu cầu đăng nhập, Viewer chỉ được xem, Admin được thêm, sửa, xóa
- Quản lí tài khảon qua `/api/users` (chỉ Admin), tài khoản Admin đầu tiên tự tạo từ cấu hình bí mật
- Giám sát thiết bị tự động bằng service chạy nền:
    - Chu kỳ cấu hình được (mặc định trong `appsettings.json` là 30s), kiểm tra mọi thiết bị đang bật
    - Thiết bị không có cổng thì ping ICMP, có cổng thì thử kết nối TCP tới cổng đó
    - Có timeout, thử lại nhiều lần, do độ trễ, phân biệt cổng đóng (`ConnectionRefused`) với không tới được máy (`TimedOut`)
    - Kiểm tra nhiều thiết bị song song, ghi database một lần cho cả vòng
    - Mỗi lần kiểm tra ghi một dòng `CheckLog`, đồng thời cập nhật `Status` và `LastCheckedAt` của thiết bị
    - Chỉ ghi log khi trạng thái đổi, một thiết bị lỗi hay database tắt không làm sập service

- Lịch sử kiểm tra và thống kê:
    - Xem lịch sử kiểm tra của từng thiết bị, có phân trang, lọc theo khoảng thời gian và theo kết quả (thành công, thất bại)
    - Thống kê một thiết bị trong N giờ gần nhất: số lần kiểm tra, tỷ lệ uptime, độ trễ trung bình, nhỏ nhất, lớn nhất, lần thất bại gần nhất
    - Tổng quan hệ thống: số thiết bị theo trạng thái, uptime chung, các thiết bị hay lỗi nhất
    - Tự động xóa CheckLog quá hạn (mặc định giữ 30 ngày) để bảng không phình mãi

Dự kiến:

- Chống nhấp nháy trạng thái (chỉ báo Offline sau vài vòng thất bại liên tiếp)
- Unit test cho phần giám sát và thống kê
- Cảnh báo khi thiết bị Offline, đổi mật khẩu, khóa hoặc xóa tài khoản, giới hạn số lần đăng nhập sai

## API hiện có
Đăng nhập (không cần token, trừ `me`):
- `POST /api/auth/login`
- `GET /api/auth/me`

Thiết bị (xem: mọi tài khoản; thêm, sửa, xóa: Admin):

- `GET /api/devices` (tham số: `page`, `pageSize`, `search`, `status`, `type`, `groupId`)
- `GET /api/devices/{id}`
- `POST /api/devices`
- `PUT /api/devices/{id}`
- `DELETE /api/devices/{id}`
Thiết bị có trường `status` (Unknown, Online, Offline) và `lastCheckedAt` do service giám sát cập nhật tự động. Muốn kiểm tra bằng ping thì để trống trường `port`, điền `port` thì kiểm tra bằng kết nối TCP.

Lịch sử và thống kê (mọi tài khoản đã đăng nhập đều xem được):

- `GET /api/devices/{id}/checks` (tham số: `page`, `pageSize`, `from`, `to`, `isUp`): lịch sử kiểm tra, mới nhất trước
- `GET /api/devices/{id}/stats` (tham số: `hours`, từ 1 đến 720, mặc định 24): uptime, độ trễ trung bình, nhỏ nhất, lớn nhất
- `GET /api/stats/overview` (tham số: `hours`, `top`): tổng quan hệ thống và các thiết bị hay lỗi nhất
Thời gian nhận vào dạng ISO có múi giờ (ví dụ 2026-12-13T09:15:00Z), thời gian trả về là UTC.

Nhóm (xem: mọi tài khoản; thêm, sửa, xóa: Admin):

- `GET /api/groups`
- `GET /api/groups/{id}`
- `POST /api/groups`
- `PUT /api/groups/{id}`
- `DELETE /api/groups/{id}`

Tài khoản (chỉ Admmin):
- `GET /api/users`
- `GET /api/users/{id}`
- `POST /api/users`

Mã trả về: 200 (thành công), 201 (tạo xong), 204 (xóa xong), 400 (dữ liệu sai), 401 (chưa đăng nhập hoặc token sai, hết hạn), 403 (đã đăng nhập nhưng không đủ quyền), 404 (không tìm thấy), 409 (trùng dữ liệu), 500 (lỗi server).

## Công nghệ

- C#, ASP.NET Core Web API (.NET 10), BackgroundService cho giám sát định kỳ và dọn log
- Entity Framework Core 10, SQL Server 2022 (chạy bằng Docker)
- Xác thực JWT (JwtBearer), băm mật khẩu BCrypt (BCrypt.Net-Next)
- Swagger (Swashbuckle), Serilog (log ra console và file)
- xUnit, Moq (viết test ở các ngày sau)

## Cấu trúc dự án

```
NetMonitor/
├── src/
│   ├── NetMonitor.Domain/          entity, enum
│   ├── NetMonitor.Application/     logic nghiệp vụ, DTO, interface, logic một vòng giám sát và thống kê
│   ├── NetMonitor.Infrastructure/  EF Core, DbContext, repository, băm mật khẩu, ping và kiểm tra cổng
│   └── NetMonitor.Api/             controller, middleware, tạo và kiểm tra token, Program.cs
├── tests/
│   └── NetMonitor.Tests/           unit test
└── docs/                           ghi chép từng ngày
```

Các lớp ngoài phụ thuộc vào lớp lõi: Api dùng Application và Infrastructure, Infrastructure dùng Application, Application dùng Domain. Domain không tham chiếu project nào khác.

## Mô hình dữ liệu

- `DeviceGroup` 1 - n `Device`: một nhóm có nhiều thiết bị. Xóa nhóm thì thiết bị giữ lại, chỉ bỏ liên kết nhóm. Tên nhóm không được trùng.
- `Device` 1 - n `CheckLog`: mỗi lần service giám sát kiểm tra thiết bị ghi một dòng log (có hay không, độ trễ, lỗi, thời điểm UTC). Xóa thiết bị thì log xóa theo. Địa chỉ IP thiết bị không được trùng.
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
Lần chạy đầu tiên, terminal in dòng "Đã tạo tài khoản Admin đầu tiên". Tài khoản này chỉ được tạo khi bảng Users đang trống. Ngay sau khi khởi động, service giám sát bắt đầu kiểm tra thiết bị và in dòng tóm tắt sau mỗi chu kỳ.

6. Mở `http://localhost:<port>/swagger` để thử API. Cổng xem ở dòng `Now listening on` trong terminal (máy mình là 5145). Gọi `POST /api/auth/login` bằng tài khoản Admin ở bước 3, copy `token` trong kết quả, bấm nút Authorize ở góc trên Swagger, dán token (không cần gõ chữ `Bearer`), rồi thử các API khác.

## Cấu hình giám sát

Mục `Monitoring` trong `src/NetMonitor.Api/appsettings.json`:

- `Enabled`: bật hoặc tắt giám sát
- `IntervalSeconds`: chu kỳ giữa hai vòng kiểm tra (tối thiểu 5 giây)
- `TimeoutMs`: thời gian chờ tối đa cho một lần ping hoặc kết nối
- `Attempts`: số lần thử tối đa cho mỗi thiết bị trong một vòng
- `MaxParallelChecks`: số thiết bị kiểm tra cùng lúc
- `RetentionDays`: giữ lịch sử kiểm tra bao nhiêu ngày (mặc định 30, đặt 0 để không bao giờ xóa)
- `CleanupIntervalHours`: cứ bao nhiêu giờ thì dọn log cũ một lần

Đổi cấu hình thì phải chạy lại API. Khi thử, có thể thêm thiết bị với IP `127.0.0.1` (loopback, luôn Online khi ping), cổng đóng như `127.0.0.3:9` (Offline rất nhanh), hoặc `192.0.2.1` (dải TEST-NET không bao giờ được định tuyến, Offline sau khi hết timeout).

File log nằm ở `src/NetMonitor.Api/logs/` (mỗi ngày một file, giữ 14 ngày gần nhất, đã được Git bỏ qua).

### Gặp lỗi?

Các lỗi mình đã gặp khi làm dự án kèm cách sửa nằm trong thư mục docs: 
- [Mục lỗi ở Ngày 1](ngay-01.docx)
- [Mục lỗi ở Ngày 2](ngay-02.docx)
- [Mục lỗi ở Ngày 3](ngay-03.docx)
- [Mục lỗi ở Ngày 4](ngay-04.docx)
- [Mục lỗi ở Ngày 5](ngay-05.docx)
- Lỗi Ngày 6: không có.

## Lộ trình

- [x] Ngày 1: dựng khung solution, entity, DbContext, migration, dữ liệu mẫu
- [x] Ngày 2: CRUD thiết bị, DTO, phân trang, tìm kiếm
- [x] Ngày 3: Xử lý lỗi tập trung, ghi log, quản lý nhóm, chặn trùng IP
- [x] Ngày 4: Đăng nhập JWT, phân quyền Admin / Viewer
- [x] Ngày 5: Service chạy nền kiểm tra thiết bị định kỳ (ping, kiểm tra cổng)
- [x] Ngày 6: API thống kê uptime
- [ ] Ngày 7: Unit test (xUnit + Moq)
- [ ] Ngày 8: Docker Compose (API + SQL Server)

## Nhật ký học

Ghi chép từng ngày nằm trong thư mục [docs]():

- [Ngày 1: dựng khung dự án](ngay-01.docx)
- [Ngày 2: CRUD thiết bị, DTO, phân trang, tìm kiếm](ngay-02.docx)
- [Ngày 3: xử lý lỗi tập trung, ghi log, quản lý nhóm, chặn trùng IP](ngay-03.docx)
- [Ngày 4: đăng nhập JWT, băm mật khẩu BCrypt, phân quyền](ngay-04.docx)
- [Ngày 5: service chạy nền kiểm tra thiết bị định kỳ](ngay-05.docx)
- [Ngày 6: lịch sử kiểm tra, thống kê uptime, dọn log cũ](ngay-06.docx)

## Tác giả

Võ Gia Kiệt - [GitHub](https://github.com/VGK23)
