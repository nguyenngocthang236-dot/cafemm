/* =====================================================================
   QuanCafe v3 - cập nhật cấu trúc database (chạy lại nhiều lần vẫn an toàn)
   Tạo: Combo, Kho tiền (sổ tiền cắt ca), cột "trạng thái duyệt" cho công thức khách lưu, Đánh giá sao.
   Ứng dụng tự chạy các lệnh này khi khởi động. File này chỉ dùng khi tài khoản SQL của ứng dụng
   không có quyền tạo bảng: mở trong SSMS, chọn database QuanCafe rồi bấm Execute.
   ===================================================================== */
USE QuanCafe;
GO

IF OBJECT_ID(N'dbo.combo', N'U') IS NULL
CREATE TABLE dbo.combo (
    idcombo      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_combo PRIMARY KEY,
    tencombo     nvarchar(100) NOT NULL,
    mota         nvarchar(300) NULL,
    gia          decimal(12,0) NOT NULL,
    hinhanh      nvarchar(255) NULL,
    hoatdong     bit NOT NULL CONSTRAINT DF_combo_hoatdong DEFAULT (1),
    thoigiantao  datetime NOT NULL CONSTRAINT DF_combo_thoigiantao DEFAULT (getdate())
)
GO

IF OBJECT_ID(N'dbo.combo_chitiet', N'U') IS NULL
CREATE TABLE dbo.combo_chitiet (
    idchitiet  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_combo_chitiet PRIMARY KEY,
    idcombo    int NOT NULL,
    idsanpham  int NOT NULL,
    soluong    int NOT NULL CONSTRAINT DF_combo_chitiet_soluong DEFAULT (1),
    CONSTRAINT FK_combo_chitiet_combo FOREIGN KEY (idcombo) REFERENCES dbo.combo (idcombo) ON DELETE CASCADE,
    CONSTRAINT FK_combo_chitiet_sanpham FOREIGN KEY (idsanpham) REFERENCES dbo.sanpham (idsanpham),
    CONSTRAINT CK_combo_chitiet_soluong CHECK (soluong > 0)
)
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_combo_chitiet_combo_sanpham' AND object_id = OBJECT_ID(N'dbo.combo_chitiet'))
    CREATE UNIQUE INDEX UX_combo_chitiet_combo_sanpham ON dbo.combo_chitiet (idcombo, idsanpham)
GO

IF OBJECT_ID(N'dbo.kho_tien', N'U') IS NULL
CREATE TABLE dbo.kho_tien (
    idkho    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_kho_tien PRIMARY KEY,
    sotien   decimal(14,0) NOT NULL,
    thoigian datetime NOT NULL CONSTRAINT DF_kho_tien_thoigian DEFAULT (getdate()),
    ghichu   nvarchar(255) NULL,
    CONSTRAINT CK_kho_tien_sotien CHECK (sotien >= 0)
)
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_kho_tien_thoigian' AND object_id = OBJECT_ID(N'dbo.kho_tien'))
    CREATE INDEX IX_kho_tien_thoigian ON dbo.kho_tien (thoigian)
GO

IF OBJECT_ID(N'dbo.cd_usersavedrecipe', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.cd_usersavedrecipe', N'ApprovalStatus') IS NULL
BEGIN
    ALTER TABLE dbo.cd_usersavedrecipe ADD
        ApprovalStatus nvarchar(20) NOT NULL CONSTRAINT DF_cd_usr_ApprovalStatus DEFAULT (N'khongcongkhai'),
        SubmittedAt    datetime NULL,
        ReviewedAt     datetime NULL,
        ReviewNote     nvarchar(200) NULL;
    EXEC (N'UPDATE dbo.cd_usersavedrecipe SET ApprovalStatus = N''choduyet'', SubmittedAt = GETDATE() WHERE IsPublic = 1');
END
GO

IF COL_LENGTH(N'dbo.cd_usersavedrecipe', N'ApprovalStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_cd_usr_ApprovalStatus' AND object_id = OBJECT_ID(N'dbo.cd_usersavedrecipe'))
    CREATE INDEX IX_cd_usr_ApprovalStatus ON dbo.cd_usersavedrecipe (ApprovalStatus)
GO

IF OBJECT_ID(N'dbo.cd_recipe_rating', N'U') IS NULL AND OBJECT_ID(N'dbo.cd_usersavedrecipe', N'U') IS NOT NULL
CREATE TABLE dbo.cd_recipe_rating (
    Id                 int IDENTITY(1,1) NOT NULL CONSTRAINT PK_cd_recipe_rating PRIMARY KEY,
    UserSavedRecipeId  int NOT NULL,
    CustomerId         uniqueidentifier NOT NULL,
    Stars              tinyint NOT NULL,
    CreatedAt          datetime NOT NULL CONSTRAINT DF_cd_rr_CreatedAt DEFAULT (getdate()),
    UpdatedAt          datetime NOT NULL CONSTRAINT DF_cd_rr_UpdatedAt DEFAULT (getdate()),
    CONSTRAINT FK_cd_rr_saved FOREIGN KEY (UserSavedRecipeId) REFERENCES dbo.cd_usersavedrecipe (Id) ON DELETE CASCADE,
    CONSTRAINT CK_cd_rr_stars CHECK (Stars BETWEEN 1 AND 5)
)
GO

IF OBJECT_ID(N'dbo.cd_recipe_rating', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_cd_rr_saved_customer' AND object_id = OBJECT_ID(N'dbo.cd_recipe_rating'))
    CREATE UNIQUE INDEX UX_cd_rr_saved_customer ON dbo.cd_recipe_rating (UserSavedRecipeId, CustomerId)
GO
