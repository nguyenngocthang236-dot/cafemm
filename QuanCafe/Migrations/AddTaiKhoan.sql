-- Chạy trên database đang kết nối với QuanCafe nếu ứng dụng không có quyền CREATE TABLE.
-- Không xóa hoặc thay đổi bảng hiện có. Tài khoản cũ được ứng dụng khởi tạo bằng mật khẩu đã băm.
IF OBJECT_ID(N'dbo.taikhoan_hethong', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.taikhoan_hethong (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_taikhoan_hethong PRIMARY KEY,
        TenDangNhap nvarchar(50) NOT NULL,
        TenChuan nvarchar(50) NOT NULL,
        VaiTro nvarchar(20) NOT NULL,
        MatKhauHash nvarchar(512) NOT NULL,
        PhienBan uniqueidentifier NOT NULL,
        CONSTRAINT CK_taikhoan_hethong_vaitro CHECK (VaiTro IN (N'Admin', N'NhanVien')),
        CONSTRAINT UQ_taikhoan_hethong_ten UNIQUE (TenChuan)
    );
END;
