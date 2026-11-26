# QuanCafe v4 — đăng nhập 2 lối, banner quảng cáo nhỏ, thêm 20 món

## 1. Cách cập nhật
1. Sao lưu dự án hiện tại (hoặc commit git).
2. Giải nén file zip này rồi **chép đè** toàn bộ nội dung thư mục `QuanCafe/` vào thư mục dự án của bạn (thư mục có `Program.cs`).
3. Mở lại Visual Studio, **Build → Rebuild** rồi chạy. Lần chạy đầu ứng dụng tự thêm 20 món vào database (chỉ một lần).
   - Nếu tài khoản SQL của ứng dụng không có quyền thêm dữ liệu: mở `Migrations/ThemMon_v4.sql` trong SSMS, chọn database `QuanCafe` rồi Execute.

> Lưu ý: mình **chưa build / chạy thử được** bản này vì môi trường của mình không có .NET. Mình đã đọc lại code kỹ và kiểm tra cú pháp JS, nhưng bạn hãy build và chạy thử theo mục 5; có lỗi gì cứ gửi lại mình sửa.

## 2. Đăng nhập (2 lối riêng)
| Vai trò | Địa chỉ | Tên đăng nhập | Mật khẩu |
|---|---|---|---|
| Quản lý | `/QuanLy/DangNhap` | `ADMIN` | `nhombinhminh` |
| Nhân viên | `/NhanVien/DangNhap` | `NHANVIEN` | `nhanvien123` |

- Tài khoản **nhân viên do mình tự đặt** vì bạn chưa nêu. Đổi ở `appsettings.json`, mục `"TaiKhoan"` (không cần sửa code).
- Tên đăng nhập không phân biệt hoa/thường; mật khẩu có phân biệt.
- Sai 5 lần liên tiếp thì khóa lối đó 1 phút (chống dò mật khẩu).
- Đường dẫn chung `/DangNhap` chuyển về lối nhân viên. Cả hai vai trò sau khi đăng nhập đều vào `/Menu/Dashboard` (giao diện khác nhau theo vai trò).
- Khách hàng không thấy đường dẫn nào dẫn tới các trang này. Nếu khách tự gõ `/Menu/Dashboard`, `/Ban/DanhSachQr`, `/Revenue`... sẽ bị chuyển về trang đăng nhập; gọi thẳng các API `/api/...` của quán sẽ nhận lỗi 401/403.
- Nút **Đăng xuất** (menu avatar góc phải) đăng xuất thật.

## 3. Ai được làm gì
| Chức năng | Nhân viên | Quản lý |
|---|:--:|:--:|
| Quản lý đơn hàng (nhận đơn, chuẩn bị, giao, hủy, thanh toán) | ✔ | ✘ (không có mục này) |
| Mã QR các bàn | ✔ | ✔ |
| Kho (sổ tiền) | ✔ | ✔ |
| Xem doanh thu hôm nay | ✔ | ✔ |
| Kiểm tra kho hàng | ✔ **chỉ xem** (không có nút +/−) | ✔ nhập thêm / giảm |
| Yêu cầu hỗ trợ | ✔ | ✔ |
| Cập nhật thực đơn, Ảnh mã QR, Quảng cáo, Combo, Duyệt món tùy thích, Sale theo ngày | ✘ | ✔ |

Quyền được **kiểm tra ở máy chủ** (`[Authorize]` trên controller), không chỉ ẩn nút. Mọi chức năng cũ vẫn chạy y như trước, chỉ thêm việc phân quyền.

## 4. Banner quảng cáo
Banner lớn ở đầu trang thực đơn được thay bằng **thẻ nhỏ nổi ở góc dưới bên trái** (xuất hiện sau ~1 giây), có **nút X** ở góc trên để đóng. Khách đóng rồi thì không hiện lại trong cùng phiên duyệt web; khi quản lý đổi ảnh quảng cáo thì thẻ hiện lại một lần. Quản lý vẫn đổi ảnh / đường dẫn ở **Quảng cáo** như cũ.

## 5. 20 món mới (tổng cộng khoảng 30 món, 9 chủ đề)
- **Cà phê**: Cà phê sữa đá, Cappuccino, Cold Brew cam
- **Trà**: Trà vải hoa hồng, Hồng trà chanh mật ong
- **Trà sữa**: Trà sữa trân châu đường đen, Trà sữa Thái xanh
- **Matcha**: Matcha dâu tây
- **Sinh tố**: Sinh tố dâu chuối
- **Đá xay** (loại mới): Chocolate đá xay, Cookies & Cream đá xay, Cà phê đá xay
- **Nước ép** (loại mới): Nước ép cam tươi, Nước ép dứa, Nước ép cà rốt táo
- **Soda** (loại mới): Soda chanh dây, Soda việt quất
- **Bánh ngọt** (loại mới): Tiramisu, Croissant bơ, Cheesecake chanh dây

Mỗi món có giá, mô tả, tồn kho 30–50. Các **đồ uống** mới cũng dùng được trong "Tự tạo món" (bánh ngọt thì không). Ảnh là **ảnh minh họa vẽ sẵn**; thay bằng ảnh thật ở *Cập nhật thực đơn → sửa món*. Việc thêm món chạy **một lần** (đánh dấu trong bảng `he_thong_da_chay`), nên bạn xóa món nào thì món đó không tự mọc lại. Ô "Loại" trong form món đã có đủ 9 loại.

## 6. Danh sách thử nhanh
1. Chưa đăng nhập, mở `/Menu/Dashboard` → bị chuyển sang trang đăng nhập nhân viên.
2. Đăng nhập nhân viên → thấy "Quản lý đơn hàng" + 5 tác vụ; "Kiểm tra kho hàng" không có nút +/−.
3. Đăng xuất, đăng nhập `ADMIN` / `nhombinhminh` → không có "Quản lý đơn hàng"; có đủ 11 tác vụ; kho có nút +/−.
4. Trang thực đơn khách: thẻ quảng cáo nhỏ ở góc dưới, bấm X thì đóng; menu có đủ 9 nhóm món.

## 7. Lưu ý bảo mật
Mật khẩu đang để dạng chữ thường trong `appsettings.json` cho đơn giản (hợp với đồ án). Khi đưa lên chạy thật nên đổi mật khẩu, dùng HTTPS và đưa mật khẩu vào biến môi trường / user-secrets.

## 8. File thay đổi / thêm mới
- Mới: `Helpers/PhanQuyen.cs`, `Controllers/DangNhapController.cs`, `ViewModels/DangNhapViewModel.cs`, `Views/DangNhap/Index.cshtml`, `wwwroot/css/dang-nhap.css`, `wwwroot/css/phan-quyen.css`, `wwwroot/js/qc-popup.js`, `Migrations/ThemMon_v4.sql`, 20 ảnh trong `wwwroot/images/menu/`.
- Sửa: `Program.cs`, `appsettings.json`, `Helpers/DatabaseUpgrade.cs`, `Helpers/LoaiMon.cs`, `Views/QuanLy/Dashboard.cshtml`, `Views/QuanLy/_QuanLyMoRong.cshtml`, `Views/Menu/Index.cshtml`, `wwwroot/css/khach.css`, `wwwroot/css/quan-ly-mo-rong.css`, `wwwroot/js/dashboard.js`, và thêm `[Authorize]` vào các controller: `QuanLy`, `Ban`, `Combo`, `DuyetMon`, `HoTroQuanLy`, `KhoTien`, `NhanVien`, `QrThanhToan`, `QuangCao`, `Revenue`.
