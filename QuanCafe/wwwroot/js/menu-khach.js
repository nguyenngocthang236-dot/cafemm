/* menu-khach.js — trang Thực đơn của khách: nút "Thêm vào giỏ" của Combo.
   Gọi POST /GioHang/ThemCombo (idCombo, soLuong) giống cách trang chi tiết món gọi POST /GioHang/Them. */
(function () {
  'use strict';

  var toastEl = null;
  var toastTimer = null;

  function hienToast(noiDung, laLoi) {
    toastEl = toastEl || document.querySelector('[data-toast]');
    if (!toastEl) return;
    toastEl.textContent = noiDung;
    toastEl.classList.toggle('toast--loi', Boolean(laLoi));
    toastEl.classList.add('toast--hien');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toastEl.classList.remove('toast--hien'); }, 2600);
  }

  function capNhatGio(tong) {
    document.querySelectorAll('[data-gio-so]').forEach(function (el) {
      el.textContent = String(tong);
      el.classList.toggle('gio__so--rong', tong === 0);
    });
  }

  document.addEventListener('click', function (e) {
    var nut = e.target.closest ? e.target.closest('[data-them-combo]') : null;
    if (!nut || nut.disabled) return;

    nut.disabled = true;
    var body = new URLSearchParams();
    body.set('idCombo', nut.dataset.themCombo);
    body.set('soLuong', '1');

    fetch('/GioHang/ThemCombo', {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'Accept': 'application/json' },
      credentials: 'same-origin',
      body: body.toString()
    })
      .then(function (res) { return res.json(); })
      .then(function (kq) {
        if (kq && kq.ok) {
          capNhatGio(Number(kq.tongSoLuong) || 0);
          hienToast('Đã thêm combo vào giỏ hàng.');
        } else {
          hienToast((kq && kq.thongBao) || 'Không thêm được combo, bạn thử lại nhé.', true);
        }
      })
      .catch(function () { hienToast('Không kết nối được. Bạn thử lại nhé.', true); })
      .then(function () { nut.disabled = false; });
  });
})();
