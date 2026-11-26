/* =========================================================
   qc-popup.js — Quảng cáo dạng thẻ nhỏ nổi ở góc dưới trang thực đơn của khách.
   - Hiện nhẹ nhàng sau khoảng 1 giây khi vào trang.
   - Khách bấm nút X thì đóng; trong cùng phiên duyệt web (tab) sẽ không hiện lại.
   - Khi quản lý đổi ảnh quảng cáo (địa chỉ ảnh đổi), thẻ sẽ hiện lại một lần cho ảnh mới.
   ========================================================= */
(function () {
  'use strict';

  var popup = document.getElementById('qc-popup');
  if (!popup) return;

  var nutDong = document.getElementById('qc-popup-dong');
  var khoaAnh = popup.getAttribute('data-qc-khoa') || '';
  var KHOA_LUU = 'qc-popup-da-dong';

  function daDong() {
    try { return window.sessionStorage.getItem(KHOA_LUU) === khoaAnh; } catch (e) { return false; }
  }

  function ghiNhoDaDong() {
    try { window.sessionStorage.setItem(KHOA_LUU, khoaAnh); } catch (e) { /* trình duyệt chặn lưu: chỉ đóng ở lần này */ }
  }

  function dong() {
    ghiNhoDaDong();
    popup.classList.remove('qc-popup--hien');
    window.setTimeout(function () { popup.hidden = true; }, 260);
  }

  if (daDong()) return;

  if (nutDong) nutDong.addEventListener('click', dong);

  window.setTimeout(function () {
    popup.hidden = false;
    // Hai lần requestAnimationFrame để trình duyệt kịp vẽ trạng thái ẩn trước khi chạy hiệu ứng trượt lên.
    window.requestAnimationFrame(function () {
      window.requestAnimationFrame(function () { popup.classList.add('qc-popup--hien'); });
    });
  }, 1000);
})();
