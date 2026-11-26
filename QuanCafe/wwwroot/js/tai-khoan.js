(function () {
  'use strict';
  var modal = document.getElementById('modal-cai-dat');
  var menu = document.getElementById('tk-menu');
  if (!modal || !menu) return;
  var forms = Array.from(modal.querySelectorAll('[data-tk-form]'));
  var select = document.getElementById('tk-nhan-vien');
  function message(form, text, error) {
    var status = form.querySelector('.tk-ket-qua');
    status.textContent = text; status.dataset.loi = String(!!error);
  }
  function reset() {
    forms.forEach(function (form) { form.hidden = true; form.reset(); message(form, '', false); });
    menu.hidden = false;
  }
  function request(url, options) {
    return fetch(url, Object.assign({ credentials: 'same-origin', cache: 'no-store' }, options)).then(async function (res) {
      var data;
      try { data = await res.json(); } catch (_) { data = {}; }
      if (!res.ok) throw new Error(data.loi || (res.status === 400 ? 'Yêu cầu không hợp lệ. Hãy tải lại trang.' : 'Không thực hiện được. Hãy kiểm tra kết nối và quyền đăng nhập.'));
      return data;
    });
  }
  async function loadStaff(form) {
    if (!select) return;
    select.replaceChildren(new Option('Đang tải...', ''));
    select.disabled = true;
    var submit = form.querySelector('[type=submit]'); submit.disabled = true;
    try {
      var list = await request('/api/tai-khoan/nhan-vien');
      select.replaceChildren(new Option(list.length ? 'Chọn nhân viên' : 'Chưa có nhân viên', ''));
      list.forEach(function (x) { select.add(new Option(x.ten, x.id)); });
      select.disabled = false; submit.disabled = !list.length;
    } catch (err) { select.replaceChildren(new Option('Không tải được danh sách', '')); message(form, err.message, true); }
  }
  menu.querySelectorAll('[data-tk-mo]').forEach(function (button) {
    button.addEventListener('click', function () {
      reset(); var form = forms.find(function (f) { return f.dataset.tkForm === button.dataset.tkMo; });
      if (!form) return;
      menu.hidden = true; form.hidden = false;
      if (form.dataset.tkForm === 'dat-lai') loadStaff(form);
      else form.querySelector('input:not([type=hidden])').focus();
    });
  });
  forms.forEach(function (form) {
    form.querySelector('[data-tk-quay-lai]').addEventListener('click', reset);
    form.addEventListener('submit', async function (e) {
      e.preventDefault();
      var submit = form.querySelector('[type=submit]');
      if (submit.disabled) return;
      if (form.elements.matKhauMoi.value !== form.elements.xacNhan.value) { message(form, 'Xác nhận mật khẩu mới không khớp.', true); return; }
      var body = new FormData(form);
      submit.disabled = true; message(form, 'Đang lưu...', false);
      try {
        var data = await request(form.getAttribute('action'), { method: 'POST', body: body });
        form.reset(); message(form, data.thongBao || 'Đã lưu.', false);
        if (data.dangNhap) { window.alert(data.thongBao); window.location.assign(data.dangNhap); }
      } catch (err) { message(form, err.message, true); }
      finally { submit.disabled = false; }
    });
  });
  // Xóa mật khẩu đã nhập khi đóng/mở lại hộp thoại, không lưu mật khẩu vào trình duyệt.
  document.getElementById('nut-cai-dat').addEventListener('click', reset);
  new MutationObserver(function () { if (modal.hidden) reset(); }).observe(modal, { attributes: true, attributeFilter: ['hidden'] });
})();
