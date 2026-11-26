/* Thông báo công việc lấy từ API hiện có; tuỳ chọn làm mới lưu theo vai trò trên trình duyệt. */
(function () {
  'use strict';
  var $ = function (id) { return document.getElementById(id); };
  var admin = window.QuanCafeVaiTro === 'admin';
  var bell = $('nut-chuong'), settings = $('nut-cai-dat');
  var tb = $('modal-thong-bao'), cd = $('modal-cai-dat');
  if (!bell || !settings || !tb || !cd) return;
  var badge = $('chuong-cham'), list = $('tb-danh-sach'), status = $('tb-trang-thai');
  var key = 'QuanCafe.thongBaoTuDong.' + window.QuanCafeVaiTro;
  var auto = true, loading = false;
  try { auto = localStorage.getItem(key) !== '0'; } catch (_) {}
  $('cd-tu-dong').checked = auto;
  function close(modal, focus) {
    modal.hidden = true;
    var trigger = modal === tb ? bell : settings;
    trigger.setAttribute('aria-expanded', 'false');
    if (focus !== false) trigger.focus();
  }
  function open(modal) {
    close(modal === tb ? cd : tb, false);
    var trigger = modal === tb ? bell : settings;
    modal.hidden = false;
    trigger.setAttribute('aria-expanded', 'true');
    modal.querySelector('[data-dong-header]').focus();
  }
  [bell, settings].forEach(function (button) { button.setAttribute('aria-haspopup', 'dialog'); button.setAttribute('aria-expanded', 'false'); });
  [tb, cd].forEach(function (modal) {
    modal.querySelector('[data-dong-header]').addEventListener('click', function () { close(modal); });
    modal.addEventListener('click', function (e) { if (e.target === modal) close(modal); });
  });
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { if (!tb.hidden) close(tb); else if (!cd.hidden) close(cd); }
  });
  function api(url) {
    return fetch(url, { credentials: 'same-origin', cache: 'no-store' }).then(function (res) {
      if (res.status === 401 || res.status === 403) throw new Error('Phiên đăng nhập hết hạn hoặc không đủ quyền.');
      if (!res.ok) throw new Error('Không lấy được dữ liệu từ máy chủ.');
      return res.json();
    });
  }
  function action(modal, id) {
    var button = $(id);
    if (button) { close(modal, false); button.click(); }
  }
  function row(title, description, id) {
    var button = document.createElement('button'); button.type = 'button'; button.className = 'tb-muc';
    var name = document.createElement('strong'); name.textContent = title;
    var detail = document.createElement('span'); detail.textContent = description;
    button.append(name, detail); button.addEventListener('click', function () { action(tb, id); }); list.appendChild(button);
  }
  function refresh() {
    if (loading) return;
    loading = true; $('tb-lam-moi').disabled = true;
    if (!list.childElementCount) status.textContent = 'Đang tải thông báo…';
    var queries = [api('/api/hotro/ban'), api('/api/sanpham')];
    if (admin) queries.push(api('/api/duyet-mon/dem'));
    Promise.allSettled(queries).then(function (results) {
      var errors = 0, count = 0;
      list.textContent = '';
      results.forEach(function (r, i) {
        if (r.status !== 'fulfilled') { errors++; return; }
        var data = r.value;
        if (i === 0) {
          var unread = Number(data.tong) || 0;
          if (unread > 0) {
            var tables = (data.ban || []).filter(function (b) { return b.chuaDoc > 0; }).map(function (b) { return b.maBan + ': ' + b.chuaDoc; });
            row(unread + ' tin nhắn hỗ trợ chưa đọc', tables.join(' · '), 'nut-ho-tro'); count += unread;
          }
        } else if (i === 1) {
          var low = data.filter(function (m) { return Number(m.tonKho) > 0 && Number(m.tonKho) <= 5; });
          var empty = data.filter(function (m) { return Number(m.tonKho) <= 0; });
          if (empty.length) { row(empty.length + ' món hết hàng', empty.map(function (m) { return m.ten; }).join(', '), 'nut-kiem-tra-kho'); count += empty.length; }
          if (low.length) { row(low.length + ' món sắp hết hàng', low.map(function (m) { return m.ten + ' (' + m.tonKho + ')'; }).join(', '), 'nut-kiem-tra-kho'); count += low.length; }
        } else {
          var pending = Number(data.choDuyet) || 0;
          if (pending > 0) { row(pending + ' món tùy thích chờ duyệt', 'Mở danh sách để xem xét và xử lý.', 'nut-duyet-mon'); count += pending; }
        }
      });
      badge.hidden = count === 0;
      bell.title = count ? 'Thông báo: ' + count + ' mục cần chú ý' : 'Thông báo';
      if (errors) status.textContent = 'Chưa tải được ' + errors + ' nguồn dữ liệu. Hãy kiểm tra kết nối hoặc đăng nhập lại.';
      else status.textContent = count ? 'Cập nhật lúc ' + new Date().toLocaleTimeString('vi-VN') + '. Các mục sẽ tự hết khi công việc đã được xử lý.' : 'Không có công việc cần chú ý.';
    }).catch(function () { status.textContent = 'Không thể đọc dữ liệu thông báo. Hãy thử lại.'; })
      .finally(function () { loading = false; $('tb-lam-moi').disabled = false; });
  }
  bell.addEventListener('click', function () { open(tb); refresh(); });
  settings.addEventListener('click', function () { $('cd-tu-dong').checked = auto; open(cd); });
  $('tb-lam-moi').addEventListener('click', refresh);
  $('cd-luu').addEventListener('click', function () {
    auto = $('cd-tu-dong').checked;
    try { localStorage.setItem(key, auto ? '1' : '0'); $('cd-trang-thai').textContent = 'Đã lưu tuỳ chọn trên trình duyệt này.'; }
    catch (_) { $('cd-trang-thai').textContent = 'Đã áp dụng cho phiên hiện tại; trình duyệt không cho phép lưu tuỳ chọn.'; }
    if (auto) refresh();
  });
  cd.querySelectorAll('[data-mo-tac-vu]').forEach(function (button) { button.addEventListener('click', function () { action(cd, button.dataset.moTacVu); }); });
  if (auto) refresh();
  setInterval(function () { if (auto && !document.hidden) refresh(); }, 15000);
})();
