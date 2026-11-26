using Microsoft.EntityFrameworkCore;
using QuanCafe.Models;

namespace QuanCafe.Helpers;

/// <summary>
/// Tự tạo các bảng / cột mới của bản v3 khi ứng dụng khởi động (Combo, Kho tiền, Duyệt món tùy thích, Đánh giá sao)
/// và thêm 20 món mới của bản v4 (một lần duy nhất; file chạy tay: Migrations/ThemMon_v4.sql).
///
/// - Mọi câu lệnh đều "chạy lại nhiều lần vẫn an toàn": chỉ tạo khi chưa có (IF OBJECT_ID ... IS NULL / COL_LENGTH ... IS NULL).
/// - Không xóa, không sửa dữ liệu cũ (trừ việc chuyển các công thức đã đánh dấu "công khai" từ bản trước sang trạng thái
///   "chờ duyệt", một lần duy nhất ngay lúc thêm cột).
/// - Lỗi (ví dụ tài khoản SQL không có quyền tạo bảng) chỉ ghi log, ứng dụng vẫn chạy. Khi đó chạy tay file
///   Migrations/CapNhat_v3.sql trong SSMS (nội dung giống hệt các câu lệnh dưới đây).
/// Mỗi phần tử của <see cref="Batches"/> được chạy như một lô riêng (tương đương một đoạn giữa hai dòng GO).
/// </summary>
public static class DatabaseUpgrade
{
    public static readonly string[] Batches =
    {
        // ---------- Combo ----------
        """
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
        """,
        """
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
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_combo_chitiet_combo_sanpham' AND object_id = OBJECT_ID(N'dbo.combo_chitiet'))
            CREATE UNIQUE INDEX UX_combo_chitiet_combo_sanpham ON dbo.combo_chitiet (idcombo, idsanpham)
        """,

        // ---------- Kho (sổ tiền cắt ca) ----------
        """
        IF OBJECT_ID(N'dbo.kho_tien', N'U') IS NULL
        CREATE TABLE dbo.kho_tien (
            idkho    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_kho_tien PRIMARY KEY,
            sotien   decimal(14,0) NOT NULL,
            thoigian datetime NOT NULL CONSTRAINT DF_kho_tien_thoigian DEFAULT (getdate()),
            ghichu   nvarchar(255) NULL,
            CONSTRAINT CK_kho_tien_sotien CHECK (sotien >= 0)
        )
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_kho_tien_thoigian' AND object_id = OBJECT_ID(N'dbo.kho_tien'))
            CREATE INDEX IX_kho_tien_thoigian ON dbo.kho_tien (thoigian)
        """,

        // ---------- Duyệt món tùy thích: thêm cột trạng thái duyệt cho công thức khách đã lưu ----------
        """
        IF OBJECT_ID(N'dbo.cd_usersavedrecipe', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.cd_usersavedrecipe', N'ApprovalStatus') IS NULL
        BEGIN
            ALTER TABLE dbo.cd_usersavedrecipe ADD
                ApprovalStatus nvarchar(20) NOT NULL CONSTRAINT DF_cd_usr_ApprovalStatus DEFAULT (N'khongcongkhai'),
                SubmittedAt    datetime NULL,
                ReviewedAt     datetime NULL,
                ReviewNote     nvarchar(200) NULL;
            EXEC (N'UPDATE dbo.cd_usersavedrecipe SET ApprovalStatus = N''choduyet'', SubmittedAt = GETDATE() WHERE IsPublic = 1');
        END
        """,
        """
        IF COL_LENGTH(N'dbo.cd_usersavedrecipe', N'ApprovalStatus') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_cd_usr_ApprovalStatus' AND object_id = OBJECT_ID(N'dbo.cd_usersavedrecipe'))
            CREATE INDEX IX_cd_usr_ApprovalStatus ON dbo.cd_usersavedrecipe (ApprovalStatus)
        """,

        // ---------- Đánh giá sao (1-5) cho món tùy thích đã được duyệt ----------
        """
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
        """,
        """
        IF OBJECT_ID(N'dbo.cd_recipe_rating', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_cd_rr_saved_customer' AND object_id = OBJECT_ID(N'dbo.cd_recipe_rating'))
            CREATE UNIQUE INDEX UX_cd_rr_saved_customer ON dbo.cd_recipe_rating (UserSavedRecipeId, CustomerId)
        """,

        // ---------- Thêm 20 món mới (chạy MỘT lần, đánh dấu trong dbo.he_thong_da_chay) ----------
        """
        IF OBJECT_ID(N'dbo.he_thong_da_chay', N'U') IS NULL
        CREATE TABLE dbo.he_thong_da_chay (
            ten      nvarchar(100) NOT NULL CONSTRAINT PK_he_thong_da_chay PRIMARY KEY,
            thoigian datetime NOT NULL CONSTRAINT DF_he_thong_da_chay_thoigian DEFAULT (getdate())
        )
        """,
        """
        SET XACT_ABORT ON;
        IF NOT EXISTS (SELECT 1 FROM dbo.he_thong_da_chay WHERE ten = N'them_20_mon_v4')
        BEGIN
            BEGIN TRAN;

            -- Thêm 20 món mới (tổng cộng khoảng 30 món). Món nào đã có cùng tên thì bỏ qua, không thêm trùng.
            INSERT dbo.sanpham (tensanpham, loai, gia, hinhanh, conhang, mota, soluongton)
            SELECT v.ten, v.loai, v.gia, v.hinh, 1, v.mota, v.ton
            FROM (VALUES
                (N'Cà phê sữa đá', N'Cà phê', 29000, 'images/menu/cafe-sua-da.jpg', N'Cà phê phin đậm vị pha cùng sữa đặc, uống lạnh với đá viên.', 40),
                (N'Cappuccino', N'Cà phê', 45000, 'images/menu/cappuccino.jpg', N'Espresso hòa quyện sữa nóng và lớp bọt sữa mịn, tạo hình chiếc lá trên mặt ly.', 45),
                (N'Cold Brew cam', N'Cà phê', 49000, 'images/menu/cold-brew-cam.jpg', N'Cà phê ủ lạnh 12 giờ kết hợp nước cam vắt, vị chua nhẹ và thơm mát.', 38),
                (N'Trà vải hoa hồng', N'Trà', 42000, 'images/menu/tra-vai-hoa-hong.jpg', N'Trà thơm hương hoa hồng, thêm vải thiều ngọt mát và đá lạnh.', 50),
                (N'Hồng trà chanh mật ong', N'Trà', 38000, 'images/menu/hong-tra-chanh-mat-ong.jpg', N'Hồng trà đậm vị cùng chanh tươi và mật ong, chua ngọt dễ uống.', 42),
                (N'Trà sữa trân châu đường đen', N'Trà sữa', 45000, 'images/menu/tra-sua-tran-chau-duong-den.jpg', N'Trà sữa thơm béo cùng trân châu nấu đường đen dẻo dai.', 40),
                (N'Trà sữa Thái xanh', N'Trà sữa', 40000, 'images/menu/tra-sua-thai-xanh.jpg', N'Trà xanh kiểu Thái pha sữa, vị thanh béo và thơm nhẹ.', 45),
                (N'Matcha dâu tây', N'Matcha', 55000, 'images/menu/matcha-dau-tay.jpg', N'Ba lớp dâu tây xay, sữa tươi và matcha; khuấy đều rồi thưởng thức.', 38),
                (N'Sinh tố dâu chuối', N'Sinh tố', 45000, 'images/menu/sinh-to-dau-chuoi.jpg', N'Dâu tây và chuối xay mịn cùng sữa chua, vị ngọt thanh.', 50),
                (N'Chocolate đá xay', N'Đá xay', 52000, 'images/menu/chocolate-da-xay.jpg', N'Sô-cô-la đậm đà xay cùng đá, phủ kem tươi và sốt sô-cô-la.', 42),
                (N'Cookies & Cream đá xay', N'Đá xay', 55000, 'images/menu/cookies-cream-da-xay.jpg', N'Bánh quy cacao xay cùng sữa và đá, phủ kem tươi và một quả cherry.', 40),
                (N'Cà phê đá xay', N'Đá xay', 49000, 'images/menu/ca-phe-da-xay.jpg', N'Cà phê xay cùng đá mát lạnh, phủ kem tươi và sốt caramel.', 45),
                (N'Nước ép cam tươi', N'Nước ép', 39000, 'images/menu/nuoc-ep-cam.jpg', N'Cam tươi vắt tại quầy, vị chua ngọt tự nhiên.', 50),
                (N'Nước ép dứa', N'Nước ép', 35000, 'images/menu/nuoc-ep-dua.jpg', N'Dứa chín ép tươi, vị ngọt thanh và thơm mát.', 42),
                (N'Nước ép cà rốt táo', N'Nước ép', 39000, 'images/menu/nuoc-ep-ca-rot-tao.jpg', N'Cà rốt và táo ép lạnh, vị ngọt dịu và dễ uống.', 38),
                (N'Soda chanh dây', N'Soda', 35000, 'images/menu/soda-chanh-day.jpg', N'Chanh dây chua ngọt cùng soda có ga, sảng khoái ngày nóng.', 45),
                (N'Soda việt quất', N'Soda', 38000, 'images/menu/soda-viet-quat.jpg', N'Siro việt quất tím mọng cùng soda mát lạnh, điểm thêm lá bạc hà.', 40),
                (N'Tiramisu', N'Bánh ngọt', 48000, 'images/menu/tiramisu.jpg', N'Bánh nhiều lớp vị cà phê và kem phô mai mascarpone, rắc bột cacao.', 30),
                (N'Croissant bơ', N'Bánh ngọt', 35000, 'images/menu/croissant-bo.jpg', N'Bánh sừng bò nướng giòn thơm bơ, hợp dùng kèm cà phê.', 30),
                (N'Cheesecake chanh dây', N'Bánh ngọt', 52000, 'images/menu/cheesecake-chanh-day.jpg', N'Bánh phô mai mềm mịn phủ thạch chanh dây chua nhẹ.', 30)
            ) AS v(ten, loai, gia, hinh, mota, ton)
            WHERE NOT EXISTS (SELECT 1 FROM dbo.sanpham AS s WHERE s.tensanpham = v.ten);

            INSERT dbo.he_thong_da_chay (ten) VALUES (N'them_20_mon_v4');
            COMMIT;
        END
        """,
        """
        SET XACT_ABORT ON;
        -- Cho các ĐỒ UỐNG mới dùng được tính năng "Tự tạo món" (bánh ngọt thì không). Chỉ chạy khi các bảng cd_* đã có.
        -- (Tách thành hai tầng IF để SQL Server không biên dịch câu lệnh dùng bảng cd_* khi bảng chưa tồn tại.)
        IF OBJECT_ID(N'dbo.cd_baseproduct', N'U') IS NOT NULL
           AND OBJECT_ID(N'dbo.cd_baseproduct_optiongroup', N'U') IS NOT NULL
           AND OBJECT_ID(N'dbo.cd_optiongroup', N'U') IS NOT NULL
           AND EXISTS (SELECT 1 FROM dbo.he_thong_da_chay WHERE ten = N'them_20_mon_v4')
           AND NOT EXISTS (SELECT 1 FROM dbo.he_thong_da_chay WHERE ten = N'them_20_mon_v4_tuytao')
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.cd_optiongroup)
            BEGIN
                BEGIN TRAN;

                INSERT dbo.cd_baseproduct (Idsanpham)
                SELECT s.idsanpham
                FROM dbo.sanpham AS s
                WHERE s.tensanpham IN (N'Cà phê sữa đá', N'Cappuccino', N'Cold Brew cam', N'Trà vải hoa hồng', N'Hồng trà chanh mật ong', N'Trà sữa trân châu đường đen', N'Trà sữa Thái xanh', N'Matcha dâu tây', N'Sinh tố dâu chuối', N'Chocolate đá xay', N'Cookies & Cream đá xay', N'Cà phê đá xay', N'Nước ép cam tươi', N'Nước ép dứa', N'Nước ép cà rốt táo', N'Soda chanh dây', N'Soda việt quất')
                  AND NOT EXISTS (SELECT 1 FROM dbo.cd_baseproduct AS b WHERE b.Idsanpham = s.idsanpham);

                -- Gán các nhóm tuỳ chọn (Size, Mức đường, Mức đá, Loại sữa, Topping/Extra); Nước ép và Soda thì bỏ nhóm "Loại sữa".
                INSERT dbo.cd_baseproduct_optiongroup (Idsanpham, OptionGroupId, SortOrder)
                SELECT s.idsanpham, g.Id, g.SortOrder
                FROM dbo.sanpham AS s
                JOIN dbo.cd_baseproduct AS b ON b.Idsanpham = s.idsanpham
                CROSS JOIN dbo.cd_optiongroup AS g
                WHERE s.tensanpham IN (N'Cà phê sữa đá', N'Cappuccino', N'Cold Brew cam', N'Trà vải hoa hồng', N'Hồng trà chanh mật ong', N'Trà sữa trân châu đường đen', N'Trà sữa Thái xanh', N'Matcha dâu tây', N'Sinh tố dâu chuối', N'Chocolate đá xay', N'Cookies & Cream đá xay', N'Cà phê đá xay', N'Nước ép cam tươi', N'Nước ép dứa', N'Nước ép cà rốt táo', N'Soda chanh dây', N'Soda việt quất')
                  AND g.IsActive = 1
                  AND NOT (s.loai IN (N'Nước ép', N'Soda') AND g.Name = N'Loại sữa')
                  AND NOT EXISTS (SELECT 1 FROM dbo.cd_baseproduct_optiongroup AS x WHERE x.Idsanpham = s.idsanpham AND x.OptionGroupId = g.Id);

                INSERT dbo.he_thong_da_chay (ten) VALUES (N'them_20_mon_v4_tuytao');
                COMMIT;
            END
        END
        """
    };

    /// <summary>Chạy một lần lúc khởi động. Không bao giờ ném lỗi ra ngoài.</summary>
    public static async Task RunAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var conn = db.Database.GetDbConnection();
            await conn.OpenAsync();
            try
            {
                foreach (var sql in Batches)
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = sql;
                    cmd.CommandTimeout = 60;
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            finally
            {
                await conn.CloseAsync();
            }

            logger.LogInformation("Đã kiểm tra / cập nhật cấu trúc database cho bản v3 (combo, kho tiền, duyệt món tùy thích, đánh giá sao).");
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Không tự cập nhật được cấu trúc database v3. Hãy chạy file Migrations/CapNhat_v3.sql trong SSMS (database QuanCafe) rồi chạy lại ứng dụng.");
        }
    }
}
