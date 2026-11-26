-- Chạy file này trong SSMS (database QuanCafe) để bật tính năng
-- "Size / Đường / Đá / Sữa / Topping" cho trang chi tiết món của khách
-- và trang quản lý /Topping.
-- An toàn khi chạy lại nhiều lần (có kiểm tra OBJECT_ID / IF NOT EXISTS trước khi tạo & seed).

IF OBJECT_ID('dbo.tuychonmon', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tuychonmon
    (
        idtuychon INT IDENTITY(1,1) NOT NULL,
        loai      VARCHAR(10)     NOT NULL,   -- 'size' | 'duong' | 'da' | 'sua' | 'topping'
        ten       NVARCHAR(100)   NOT NULL,
        gia       DECIMAL(12, 0)  NOT NULL CONSTRAINT DF__tuychonmon__gia DEFAULT (0),
        macdinh   BIT             NOT NULL CONSTRAINT DF__tuychonmon__macdinh DEFAULT (0),
        dangban   BIT             NOT NULL CONSTRAINT DF__tuychonmon__dangban DEFAULT (1),
        thutu     INT             NOT NULL CONSTRAINT DF__tuychonmon__thutu DEFAULT (0),
        CONSTRAINT PK__tuychonmon PRIMARY KEY (idtuychon),
        CONSTRAINT CK__tuychonmon__loai CHECK (loai IN ('size', 'duong', 'da', 'sua', 'topping'))
    );
END
GO

IF OBJECT_ID('dbo.chitiettuychon', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.chitiettuychon
    (
        idchitiettuychon INT IDENTITY(1,1) NOT NULL,
        idchitiet        INT             NOT NULL,
        loai             VARCHAR(10)     NOT NULL,
        ten              NVARCHAR(100)   NOT NULL,
        gia              DECIMAL(12, 0)  NOT NULL CONSTRAINT DF__chitiettuychon__gia DEFAULT (0),
        CONSTRAINT PK__chitiettuychon PRIMARY KEY (idchitiettuychon),
        CONSTRAINT FK__chitiettuychon__idchitiet FOREIGN KEY (idchitiet)
            REFERENCES dbo.chitietdon (idchitiet) ON DELETE CASCADE
    );
    CREATE INDEX IX_chitiettuychon_idchitiet ON dbo.chitiettuychon (idchitiet);
END
GO

-- Seed 9 lựa chọn cố định (size/đường/đá/sữa) — chỉ chèn nếu bảng đang trống,
-- để không tạo trùng mỗi lần chạy lại và không ghi đè giá quản lý đã chỉnh sau này.
IF NOT EXISTS (SELECT 1 FROM dbo.tuychonmon WHERE loai IN ('size', 'duong', 'da', 'sua'))
BEGIN
    INSERT INTO dbo.tuychonmon (loai, ten, gia, macdinh, dangban, thutu) VALUES
        ('size',  N'Size M',    0,    1, 1, 1),
        ('size',  N'Size L',    5000, 0, 1, 2),
        ('duong', N'Đường 50%', 0,    1, 1, 1),
        ('duong', N'Đường 75%', 0,    0, 1, 2),
        ('duong', N'Đường 100%',0,    0, 1, 3),
        ('da',    N'Nhiều đá',  0,    1, 1, 1),
        ('da',    N'Ít đá',     3000, 0, 1, 2),
        ('sua',   N'Vừa đủ sữa',0,    1, 1, 1),
        ('sua',   N'Nhiều sữa', 5000, 0, 1, 2);
END
GO
