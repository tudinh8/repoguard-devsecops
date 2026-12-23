# Threat model RepoGuard

## 1. Hệ thống
RepoGuard là API nhận link repo GitHub công khai, tải về và quét bí mật bằng Gitleaks.
Có hai phần cần bảo vệ: ứng dụng khi chạy, và đường phát hành code (CI/CD).
Ranh giới tin cậy: Internet, container trên Azure, và nội dung repo bên ngoài.

## 2. Bảng mối đe dọa (STRIDE)