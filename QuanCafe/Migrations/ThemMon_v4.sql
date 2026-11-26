/* =====================================================================
   QuanCafe v4 - Thêm 20 món mới (tổng cộng khoảng 30 món, 9 chủ đề)
   Chủ đề: Cà phê, Trà, Trà sữa, Matcha, Sinh tố, Đá xay, Nước ép, Soda, Bánh ngọt.

   Ứng dụng TỰ CHẠY các lệnh này khi khởi động (xem Helpers/DatabaseUpgrade.cs) và chỉ chạy MỘT LẦN
   (đánh dấu trong bảng dbo.he_thong_da_chay) nên bạn xóa món đi thì món không tự mọc lại.
   File này chỉ dùng khi tài khoản SQL của ứng dụng không có quyền tạo bảng / thêm dữ liệu:
   mở trong SSMS, chọn database QuanCafe rồi bấm Execute. Chạy lại nhiều lần vẫn an toàn.

   Ảnh của các món nằm sẵn trong wwwroot/images/menu (là ảnh minh họa, có thể thay bằng ảnh thật
   ở trang quản lý: Cập nhật thực đơn -> sửa món -> chọn ảnh).
   ===================================================================== */
USE QuanCafe;
GO

IF OBJECT_ID(N'dbo.he_thong_da_chay', N'U') IS NULL
CREATE TABLE dbo.he_thong_da_chay (
    ten      nvarchar(100) NOT NULL CONSTRAINT PK_he_thong_da_chay PRIMARY KEY,
    thoigian datetime NOT NULL CONSTRAINT DF_he_thong_da_chay_thoigian DEFAULT (getdate())
)
GO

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
GO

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
GO

-- Kiểm tra nhanh: số món theo từng loại
SELECT loai, COUNT(*) AS SoMon FROM dbo.sanpham GROUP BY loai ORDER BY loai;
GO
