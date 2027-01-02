# Threat model RepoGuard

## 1. Hệ thống
RepoGuard là API nhận link repo GitHub công khai, tải về và quét bí mật bằng Gitleaks.
Có hai phần cần bảo vệ: ứng dụng khi chạy, và đường phát hành code (CI/CD).
Ranh giới tin cậy: Internet, container trên Azure, và nội dung repo bên ngoài.

## 2. Bảng mối đe dọa (STRIDE)

| ID | STRIDE | Mối đe dọa | Biện pháp | Trạng thái |
|---|---|---|---|---|
| T1 | S | Ai cũng gọi được API, không biết ai là ai | API key, so sánh thời gian cố định, fail closed | Xong (ảnh 20) |
| T2 | S | Image giả thay cho image thật | Ký Cosign theo digest, tự verify | Xong (ảnh 15a) |
| T3 | T | URL độc hại, chèn tham số vào lệnh git, trỏ đến địa chỉ nội bộ (SSRF) | Danh sách cho phép chỉ github.com/owner/repo, truyền tham số kiểu danh sách, có bài test | Xong (ảnh 11, 11a) |
| T4 | T | Sửa trực tiếp main hoặc merge code chưa kiểm tra | Ruleset, bắt buộc PR, check bắt buộc | Xong (ảnh 02, 13, 17) |
| T5 | T | Thư viện hoặc action bị chèn mã độc | Dependabot, dependency-audit, SBOM, Trivy | Một phần (action ghim theo tag, chưa ghim SHA) |
| T6 | R | Không truy vết được ai quét repo nào, ai sửa gì | Lịch sử PR và Actions; log ứng dụng chưa có | Một phần |
| T7 | I | Secret lọt vào code hoặc lịch sử commit, tfstate bị commit | Gitleaks, push protection, .gitignore | Xong (ảnh 09) |
| T8 | I | Kết quả quét lộ nội dung secret, thông báo lỗi lộ chi tiết nội bộ | Gitleaks chạy với --redact, lỗi trả về chung chung | Xong |
| T9 | D | Repo khổng lồ hoặc gọi API dồn dập làm treo dịch vụ | Timeout 90 giây, clone nông, giới hạn 5 lần/phút theo IP (ảnh 20); còn thiếu giới hạn số lần quét đồng thời | Một phần |
| T10 | E | Repo độc khai thác git hoặc Gitleaks để chạy lệnh | Chạy bằng user không phải root, thư mục tạm xóa sau quét; chưa cô lập mạng | Một phần |
| T11 | E | Workflow có quyền quá rộng bị lợi dụng | permissions tối thiểu, quyền ghi package chỉ cấp cho job ký | Xong |
| T12 | T/I | Cấu hình cloud sai (mở SSH ra Internet) | Checkov trong pipeline | Xong (ảnh 18) |
| T13 | ? | [Mối đe dọa do bạn tự nghĩ ra, điền vào đây] | [Biện pháp] | [Trạng thái] |
| T14 | ? | [Mối đe dọa do bạn tự nghĩ ra, điền vào đây] | [Biện pháp] | [Trạng thái] |
| T15 | I | [Lộ API key hoặc secret trong file trạng thái Terraform] | [.gitignore chặn tfstate; Gitleaks; hướng phát triển: lưu state từ xa có mã hóa] | Một phần |
| T16 | D | [Tiêu tốn tiền cloud ngoài ý muốn (Denial of Wallet)] | [Ngân sách và cảnh báo, min_replicas = 0, xóa hạ tầng sau demo] | Xong |
| T17 | I | [Lộ tài liệu API và thiếu header bảo mật trong phản hồi] | [OpenAPI chỉ bật ở Development; header nosniff, same-origin, no-store; ZAP chạy mỗi PR] | Xong (ảnh 28, 28b) | 

## 3. Rủi ro còn lại và hướng phát triển
- API key dùng chung chưa phân biệt được từng người dùng; hướng phát triển là key theo người dùng hoặc đăng nhập OAuth.
- Giới hạn tần suất theo IP cần đọc IP thật từ X-Forwarded-For khi chạy phía sau bộ cân bằng tải của cloud.
- Chưa có log ứng dụng và cảnh báo (sẽ làm ở giai đoạn giám sát).
