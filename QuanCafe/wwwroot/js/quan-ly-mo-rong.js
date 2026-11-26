/* =========================================================
   quan-ly-mo-rong.js — 4 mục mới ở "Các tác vụ khác" trên Dashboard quản lý
     1) Quảng cáo           GET/POST/DELETE /api/quang-cao
     2) Combo               GET/POST/PUT/DELETE /api/combo
     3) Kho (tiền cắt ca)   GET/POST/DELETE /api/kho-tien
     4) Duyệt món tùy thích GET /api/duyet-mon[/dem] · POST /api/duyet-mon/{id}/duyet|tu-choi|go
   Dùng goiApi / hienToast / dinhDangTien do dashboard.js chia sẻ qua window.QuanCafeDashboard.
   ========================================================= */
(function () {
  'use strict';

  // ---------- Tiện ích chung ----------
  function dash() { return window.QuanCafeDashboard || {}; }
  function toast(noiDung, laLoi, thoiGian) { var d = dash(); if (d.hienToast) d.hienToast(noiDung, laLoi, thoiGian); }
  function goi(phuongThuc, url, body) {
    var d = dash();
    if (!d.goiApi) return Promise.reject(new Error('Trang chưa tải xong, hãy tải lại trang.'));
    return d.goiApi(phuongThuc, url, body);
  }
  function tien(so) {
    var d = dash();
    if (d.dinhDangTien) return d.dinhDangTien(so);
    return Math.round(Number(so) || 0).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '.') + 'đ';
  }
  function $(id) { return document.getElementById(id); }
  function el(tag, cls, text) {
    var e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
  }
  function nut(text, cls, onClick) {
    var b = el('button', cls, text);
    b.type = 'button';
    b.addEventListener('click', onClick);
    return b;
  }
  function baoLoi(p, noiDung) { p.textContent = noiDung; p.hidden = false; }
  function anLoi(p) { p.textContent = ''; p.hidden = true; }
  function dinhDangNgayGio(iso) {
    var d = new Date(iso);
    if (isNaN(d.getTime())) return '';
    function hai(n) { return (n < 10 ? '0' : '') + n; }
    return hai(d.getDate()) + '/' + hai(d.getMonth() + 1) + '/' + d.getFullYear() + ' ' + hai(d.getHours()) + ':' + hai(d.getMinutes());
  }

  // ---------- Ô nhập tiền: chỉ nhận chữ số, tự thêm dấu "." mỗi 3 chữ số (10000 -> 10.000) ----------
  function laySoTien(input) {
    var chuSo = input.value.replace(/\D/g, '');
    return chuSo === '' ? null : Number(chuSo);
  }
  function dinhDangONhapTien(input) {
    var viTri = input.selectionStart == null ? input.value.length : input.selectionStart;
    var soChuSoBenPhai = input.value.slice(viTri).replace(/\D/g, '').length;
    var chuSo = input.value.replace(/\D/g, '').replace(/^0+(?=\d)/, '').slice(0, 12);
    var moi = chuSo.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
    input.value = moi;

    // Đặt lại con trỏ để vẫn đứng cạnh chữ số vừa gõ
    var pos = moi.length, dem = 0;
    while (dem < soChuSoBenPhai && pos > 0) {
      pos -= 1;
      if (/\d/.test(moi.charAt(pos))) dem += 1;
    }
    try { input.setSelectionRange(pos, pos); } catch (e) { /* ô chưa hiển thị: bỏ qua */ }
  }
  document.addEventListener('input', function (e) {
    if (e.target && e.target.matches && e.target.matches('[data-tien]')) dinhDangONhapTien(e.target);
  });
  document.addEventListener('keydown', function (e) {
    var o = e.target;
    if (!o || !o.matches || !o.matches('[data-tien]')) return;
    // Chặn ký tự không phải số (phím điều hướng / Ctrl+... vẫn dùng được)
    if (e.key && e.key.length === 1 && !/\d/.test(e.key) && !e.ctrlKey && !e.metaKey && !e.altKey) e.preventDefault();
  });

  // ---------- Đóng / mở cửa sổ ----------
  var CAC_MODAL = ['modal-qc', 'modal-combo', 'modal-so-quy', 'modal-duyet'];
  function mo(id) { $(id).hidden = false; }
  function dong(id) { $(id).hidden = true; }
  document.addEventListener('click', function (e) {
    var n = e.target.closest ? e.target.closest('[data-dong]') : null;
    if (n) dong(n.dataset.dong);
  });
  CAC_MODAL.forEach(function (id) {
    var m = $(id);
    if (m) m.addEventListener('mousedown', function (e) { if (e.target === m) dong(id); });
  });
  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    CAC_MODAL.forEach(function (id) { var m = $(id); if (m && !m.hidden) dong(id); });
  });

  // =========================================================
  // 1) QUẢNG CÁO
  // =========================================================
  (function quangCao() {
    var nutMo = $('nut-quang-cao');
    if (!nutMo || !$('modal-qc')) return;

    var vung = $('qc-vung'), xemTruoc = $('qc-xem-truoc'), trong = $('qc-trong');
    var oFile = $('qc-file'), oLink = $('qc-link'), pLoi = $('qc-loi');
    var nutLuu = $('qc-luu'), nutGo = $('qc-go');

    var daCo = false, urlHienTai = null, fileMoi = null, urlTam = null, dangLuu = false;

    function boChon() {
      if (urlTam) { URL.revokeObjectURL(urlTam); urlTam = null; }
      fileMoi = null;
      oFile.value = '';
    }
    function ve() {
      var nguon = fileMoi ? urlTam : (daCo ? urlHienTai : null);
      if (nguon) { xemTruoc.src = nguon; xemTruoc.hidden = false; trong.hidden = true; }
      else { xemTruoc.removeAttribute('src'); xemTruoc.hidden = true; trong.hidden = false; }
      nutGo.hidden = !daCo;
      nutLuu.disabled = dangLuu;
      nutGo.disabled = dangLuu;
    }
    function napTuMayChu(d) {
      daCo = !!(d && d.coAnh);
      urlHienTai = (d && d.url) || null;
      oLink.value = (d && d.link) || '';
    }

    nutMo.addEventListener('click', function () {
      anLoi(pLoi); boChon(); mo('modal-qc'); ve();
      goi('GET', '/api/quang-cao?t=' + Date.now())
        .then(function (d) { napTuMayChu(d); ve(); })
        .catch(function (err) { baoLoi(pLoi, err.message); });
    });

    vung.addEventListener('click', function () { if (!dangLuu) oFile.click(); });
    vung.addEventListener('keydown', function (e) {
      if ((e.key === 'Enter' || e.key === ' ') && !dangLuu) { e.preventDefault(); oFile.click(); }
    });
    oFile.addEventListener('change', function () {
      anLoi(pLoi);
      var f = oFile.files[0];
      if (!f) return;
      var ok = /^image\/(jpeg|png|webp)$/.test(f.type) || (f.type === '' && /\.(png|jpe?g|webp)$/i.test(f.name || ''));
      if (!ok) { baoLoi(pLoi, 'Chỉ chấp nhận ảnh JPG, PNG, WEBP.'); oFile.value = ''; return; }
      if (f.size > 5 * 1024 * 1024) { baoLoi(pLoi, 'Ảnh quá lớn, chỉ nhận ảnh dưới 5MB.'); oFile.value = ''; return; }
      boChon();
      fileMoi = f;
      urlTam = URL.createObjectURL(f);
      ve();
    });

    nutLuu.addEventListener('click', function () {
      if (dangLuu) return;
      anLoi(pLoi);
      if (!fileMoi && !daCo) { baoLoi(pLoi, 'Bạn chưa chọn ảnh quảng cáo.'); return; }

      var fd = new FormData();
      if (fileMoi) fd.append('anh', fileMoi);
      fd.append('link', oLink.value.trim());

      dangLuu = true; ve();
      goi('POST', '/api/quang-cao', fd)
        .then(function (d) {
          boChon();
          napTuMayChu(d);
          toast('Đã lưu quảng cáo.');
        })
        .catch(function (err) { baoLoi(pLoi, err.message); })
        .then(function () { dangLuu = false; ve(); });
    });

    nutGo.addEventListener('click', function () {
      if (dangLuu || !daCo) return;
      if (!window.confirm('Gỡ quảng cáo? Giao diện khách sẽ trở về như cũ.')) return;
      dangLuu = true; ve();
      goi('DELETE', '/api/quang-cao')
        .then(function () {
          boChon();
          napTuMayChu(null);
          toast('Đã gỡ quảng cáo.');
        })
        .catch(function (err) { baoLoi(pLoi, err.message); })
        .then(function () { dangLuu = false; ve(); });
    });
  })();

  // =========================================================
  // 2) COMBO
  // =========================================================
  (function combo() {
    var nutMo = $('nut-combo');
    if (!nutMo || !$('modal-combo')) return;

    var khungDs = $('combo-ds-khung'), khungForm = $('combo-form-khung'), vungDs = $('combo-ds');
    var oTen = $('combo-ten'), oMoTa = $('combo-mota'), oGia = $('combo-gia'), pTinh = $('combo-tinh-tien');
    var vungMon = $('combo-ds-mon'), oHoatDong = $('combo-hoat-dong'), pLoi = $('combo-loi');
    var xemTruoc = $('combo-xem-truoc'), oFile = $('combo-file'), nutChonAnh = $('combo-chon-anh'), nutBoAnh = $('combo-bo-anh');
    var nutLuu = $('combo-luu');

    var dsCombo = [];
    var dsSanPham = [];
    var dangSua = null;         // id combo đang sửa, null = thêm mới
    var soLuongChon = {};       // id món -> số lượng trong combo (0 = không chọn)
    var fileAnh = null, urlTam = null, anhCu = null, xoaAnh = false;
    var dangLuu = false;

    function hienDs() { khungDs.hidden = false; khungForm.hidden = true; }
    function hienForm() { khungDs.hidden = true; khungForm.hidden = false; }

    function taiDs() {
      return goi('GET', '/api/combo').then(function (d) { dsCombo = d || []; veDs(); });
    }

    function veDs() {
      vungDs.textContent = '';
      if (!dsCombo.length) { vungDs.appendChild(el('p', 'mr-trong', 'Chưa có combo nào. Bấm "Thêm combo" để tạo.')); return; }

      dsCombo.forEach(function (c) {
        var the = el('div', 'mr-combo-the');
        var anh = el('img', 'mr-thumb'); anh.alt = ''; anh.src = c.anh || '/images/placeholder.svg';
        the.appendChild(anh);

        var giua = el('div');
        var ten = el('div', 'mr-combo-the__ten', c.ten);
        if (!c.hoatDong) ten.appendChild(el('span', 'mr-nhan-tat', 'Đang tắt'));
        giua.appendChild(ten);
        giua.appendChild(el('div', 'mr-combo-the__mon', c.mons.map(function (m) { return m.soLuong + ' ' + m.ten; }).join(' + ')));
        var gia = el('div', 'mr-combo-the__gia', tien(c.gia));
        if (c.giaGoc > c.gia) gia.appendChild(el('s', null, tien(c.giaGoc)));
        giua.appendChild(gia);
        the.appendChild(giua);

        var hang = el('div', 'mr-hang-nut');
        hang.appendChild(nut('Sửa', 'nut-chan nut-chan--vien', function () { moForm(c); }));
        hang.appendChild(nut('Xóa', 'nut-chan nut-chan--phu', function () { xoaCombo(c); }));
        the.appendChild(hang);
        vungDs.appendChild(the);
      });
    }

    function xoaCombo(c) {
      if (!window.confirm('Xóa combo "' + c.ten + '"? Đơn đã đặt trước đó không bị ảnh hưởng.')) return;
      goi('DELETE', '/api/combo/' + c.id)
        .then(function () { toast('Đã xóa combo.'); return taiDs(); })
        .catch(function (err) { toast(err.message, true); });
    }

    // ----- Form -----
    function boChonAnh() {
      if (urlTam) { URL.revokeObjectURL(urlTam); urlTam = null; }
      fileAnh = null;
      oFile.value = '';
    }
    function veAnh() {
      var nguon = fileAnh ? urlTam : (anhCu && !xoaAnh ? anhCu : null);
      if (nguon) { xemTruoc.src = nguon; xemTruoc.hidden = false; } else { xemTruoc.removeAttribute('src'); xemTruoc.hidden = true; }
      nutBoAnh.hidden = !nguon;
    }

    function tinhTien() {
      var goc = 0, soMon = 0;
      dsSanPham.forEach(function (s) {
        var sl = soLuongChon[s.id] || 0;
        if (sl > 0) { goc += s.gia * sl; soMon += sl; }
      });
      var gia = laySoTien(oGia) || 0;
      if (!soMon) { pTinh.textContent = 'Chưa chọn món nào.'; return; }
      var cau = 'Giá lẻ nếu mua riêng: ' + tien(goc) + '.';
      if (gia > 0 && gia < goc) cau += ' Khách tiết kiệm ' + tien(goc - gia) + '.';
      else if (gia > goc) cau += ' Giá combo đang CAO hơn giá lẻ ' + tien(gia - goc) + '.';
      pTinh.textContent = cau;
    }

    function veDsMon() {
      vungMon.textContent = '';
      dsSanPham.forEach(function (s) {
        var sl = soLuongChon[s.id] || 0;
        var hang = el('div', 'mr-mon' + (sl > 0 ? ' mr-mon--chon' : ''));

        var trai = el('div');
        trai.appendChild(el('div', 'mr-mon__ten', s.ten));
        trai.appendChild(el('div', 'mr-mon__gia', (s.loai ? s.loai + ' · ' : '') + tien(s.gia)));
        hang.appendChild(trai);

        var dieuChinh = el('div', 'mr-sl');
        var giam = nut('−', null, function () { doiSl(s.id, -1); }); giam.setAttribute('aria-label', 'Giảm ' + s.ten);
        var so = el('span', null, String(sl));
        var tang = nut('+', null, function () { doiSl(s.id, +1); }); tang.setAttribute('aria-label', 'Thêm ' + s.ten);
        dieuChinh.appendChild(giam); dieuChinh.appendChild(so); dieuChinh.appendChild(tang);
        hang.appendChild(dieuChinh);
        vungMon.appendChild(hang);
      });
    }
    function doiSl(id, delta) {
      anLoi(pLoi);
      var moi = (soLuongChon[id] || 0) + delta;
      if (moi < 0) moi = 0;
      if (moi > 50) moi = 50;
      soLuongChon[id] = moi;
      var cuon = vungMon.scrollTop;
      veDsMon();
      vungMon.scrollTop = cuon;
      tinhTien();
    }

    function moForm(c) {
      anLoi(pLoi);
      dangSua = c ? c.id : null;
      boChonAnh();
      anhCu = c && c.anh ? c.anh : null;   // chưa có ảnh riêng thì API trả null
      xoaAnh = false;

      soLuongChon = {};
      if (c) c.mons.forEach(function (m) { soLuongChon[m.idSanPham] = m.soLuong; });

      oTen.value = c ? c.ten : '';
      oMoTa.value = c && c.moTa ? c.moTa : '';
      oGia.value = c ? String(Math.round(c.gia)) : '';
      if (c) dinhDangONhapTien(oGia);
      oHoatDong.checked = c ? c.hoatDong : true;
      $('modal-combo-tieu-de').textContent = c ? 'Sửa combo' : 'Thêm combo';

      hienForm();
      veAnh();
      vungMon.textContent = '';
      vungMon.appendChild(el('p', 'mr-trong', 'Đang tải danh sách món...'));
      goi('GET', '/api/sanpham').then(function (d) {
        dsSanPham = d || [];
        veDsMon();
        tinhTien();
      }).catch(function (err) { baoLoi(pLoi, err.message); });
    }

    function quayLai() {
      boChonAnh();
      $('modal-combo-tieu-de').textContent = 'Combo';
      hienDs();
    }

    oGia.addEventListener('input', function () { anLoi(pLoi); tinhTien(); });
    oTen.addEventListener('input', function () { anLoi(pLoi); });
    nutChonAnh.addEventListener('click', function () { oFile.click(); });
    nutBoAnh.addEventListener('click', function () { boChonAnh(); xoaAnh = true; veAnh(); });
    oFile.addEventListener('change', function () {
      anLoi(pLoi);
      var f = oFile.files[0];
      if (!f) return;
      var ok = /^image\/(jpeg|png|webp)$/.test(f.type) || (f.type === '' && /\.(png|jpe?g|webp)$/i.test(f.name || ''));
      if (!ok) { baoLoi(pLoi, 'Chỉ chấp nhận ảnh JPG, PNG, WEBP.'); oFile.value = ''; return; }
      if (f.size > 5 * 1024 * 1024) { baoLoi(pLoi, 'Ảnh quá lớn, chỉ nhận ảnh dưới 5MB.'); oFile.value = ''; return; }
      boChonAnh();
      fileAnh = f;
      urlTam = URL.createObjectURL(f);
      xoaAnh = false;
      veAnh();
    });

    $('combo-huy').addEventListener('click', quayLai);
    $('combo-them').addEventListener('click', function () { moForm(null); });

    nutLuu.addEventListener('click', function () {
      if (dangLuu) return;
      anLoi(pLoi);

      var ten = oTen.value.trim();
      var gia = laySoTien(oGia);
      var items = [];
      dsSanPham.forEach(function (s) {
        var sl = soLuongChon[s.id] || 0;
        if (sl > 0) items.push({ idSanPham: s.id, soLuong: sl });
      });

      if (!ten) { baoLoi(pLoi, 'Bạn chưa nhập tên combo.'); return; }
      if (!gia || gia <= 0) { baoLoi(pLoi, 'Bạn chưa nhập giá combo.'); return; }
      if (!items.length) { baoLoi(pLoi, 'Combo cần có ít nhất một món.'); return; }

      var fd = new FormData();
      fd.append('ten', ten);
      fd.append('moTa', oMoTa.value.trim());
      fd.append('gia', String(gia));
      fd.append('hoatDong', oHoatDong.checked ? 'true' : 'false');
      fd.append('itemsJson', JSON.stringify(items));
      if (fileAnh) fd.append('anh', fileAnh);
      if (dangSua !== null) fd.append('xoaAnh', xoaAnh ? 'true' : 'false');

      dangLuu = true; nutLuu.disabled = true;
      goi(dangSua === null ? 'POST' : 'PUT', dangSua === null ? '/api/combo' : '/api/combo/' + dangSua, fd)
        .then(function () {
          toast('Đã lưu combo.');
          quayLai();
          return taiDs();
        })
        .catch(function (err) { baoLoi(pLoi, err.message); })
        .then(function () { dangLuu = false; nutLuu.disabled = false; });
    });

    nutMo.addEventListener('click', function () {
      quayLai();
      mo('modal-combo');
      vungDs.textContent = '';
      vungDs.appendChild(el('p', 'mr-trong', 'Đang tải...'));
      taiDs().catch(function (err) { vungDs.textContent = ''; vungDs.appendChild(el('p', 'mr-loi', err.message)); });
    });
  })();

  // =========================================================
  // 3) KHO (sổ tiền cắt ca)
  // =========================================================
  (function kho() {
    var nutMo = $('nut-so-quy');
    if (!nutMo || !$('modal-so-quy')) return;

    var oTien = $('sq-tien'), oGhiChu = $('sq-ghi-chu'), pLoi = $('sq-loi');
    var nutLuu = $('sq-luu'), oLoc = $('sq-loc-ngay'), nutTatCa = $('sq-loc-tat-ca');
    var bang = $('sq-bang'), pTrong = $('sq-trong');
    var dangLuu = false;

    function tai() {
      var url = '/api/kho-tien' + (oLoc.value ? '?ngay=' + encodeURIComponent(oLoc.value) : '');
      return goi('GET', url).then(function (ds) {
        bang.textContent = '';
        pTrong.hidden = ds.length > 0;
        ds.forEach(function (k) {
          var tr = el('tr');
          tr.appendChild(el('td', 'mr-bang__phai', tien(k.soTien)));
          tr.appendChild(el('td', null, k.gio));
          tr.appendChild(el('td', null, k.ngay));
          tr.appendChild(el('td', null, k.ghiChu || ''));
          var tdXoa = el('td');
          var x = nut('Xóa', 'mr-bang__xoa', function () {
            if (!window.confirm('Xóa dòng ' + tien(k.soTien) + ' lúc ' + k.gio + ' ngày ' + k.ngay + '?')) return;
            goi('DELETE', '/api/kho-tien/' + k.id)
              .then(function () { toast('Đã xóa dòng.'); return tai(); })
              .catch(function (err) { toast(err.message, true); });
          });
          tdXoa.appendChild(x);
          tr.appendChild(tdXoa);
          bang.appendChild(tr);
        });
      });
    }

    nutMo.addEventListener('click', function () {
      anLoi(pLoi);
      mo('modal-so-quy');
      oTien.focus();
      tai().catch(function (err) { baoLoi(pLoi, err.message); });
    });

    function luu() {
      if (dangLuu) return;
      anLoi(pLoi);
      var so = laySoTien(oTien);
      if (so === null) { baoLoi(pLoi, 'Bạn chưa nhập số tiền.'); oTien.focus(); return; }

      dangLuu = true; nutLuu.disabled = true;
      goi('POST', '/api/kho-tien', { soTien: so, ghiChu: oGhiChu.value.trim() })
        .then(function () {
          toast('Đã ghi ' + tien(so) + ' vào kho.');
          oTien.value = ''; oGhiChu.value = '';
          return tai();
        })
        .catch(function (err) { baoLoi(pLoi, err.message); })
        .then(function () { dangLuu = false; nutLuu.disabled = false; oTien.focus(); });
    }
    nutLuu.addEventListener('click', luu);
    [oTien, oGhiChu].forEach(function (o) {
      o.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); luu(); } });
    });

    oLoc.addEventListener('change', function () { tai().catch(function (err) { baoLoi(pLoi, err.message); }); });
    nutTatCa.addEventListener('click', function () { oLoc.value = ''; tai().catch(function (err) { baoLoi(pLoi, err.message); }); });
  })();

  // =========================================================
  // 4) DUYỆT MÓN TÙY THÍCH (+ số thông báo trên nút)
  // =========================================================
  (function duyet() {
    var nutMo = $('nut-duyet-mon');
    if (!nutMo || !$('modal-duyet')) return;

    var soNut = $('so-cho-duyet'), soTab = $('duyet-tab-cho-so');
    var tabCho = $('duyet-tab-cho'), tabDa = $('duyet-tab-da'), vung = $('duyet-ds');
    var tabHienTai = 'choduyet';

    function capNhatSo(n) {
      soNut.textContent = n > 99 ? '99+' : String(n);
      soNut.hidden = n <= 0;
      soTab.textContent = String(n);
      soTab.hidden = n <= 0;
    }
    function taiSo() {
      return goi('GET', '/api/duyet-mon/dem').then(function (d) { capNhatSo((d && d.choDuyet) || 0); });
    }

    function xuLy(url, body, thanhCong) {
      goi('POST', url, body)
        .then(function () { toast(thanhCong); return Promise.all([tai(), taiSo()]); })
        .catch(function (err) { toast(err.message, true); tai(); taiSo(); });
    }

    function ve(ds) {
      vung.textContent = '';
      if (!ds.length) {
        vung.appendChild(el('p', 'mr-trong', tabHienTai === 'choduyet' ? 'Không có món nào chờ duyệt.' : 'Chưa có món nào đang được đăng.'));
        return;
      }
      ds.forEach(function (m) {
        var the = el('div', 'mr-duyet-the');
        the.appendChild(el('div', 'mr-duyet-the__ten', m.ten));
        the.appendChild(el('div', 'mr-duyet-the__dong', 'Món nền: ' + m.monNen + (m.tuyChon.length ? ' · ' + m.tuyChon.join(', ') : '')));
        if (m.ghiChu) the.appendChild(el('div', 'mr-duyet-the__dong', 'Ghi chú: ' + m.ghiChu));
        the.appendChild(el('div', 'mr-duyet-the__dong', 'Gửi lúc ' + dinhDangNgayGio(m.guiLuc)));
        the.appendChild(el('div', 'mr-duyet-the__gia', tien(m.gia)));

        var hang = el('div', 'mr-duyet-the__nut');
        if (tabHienTai === 'choduyet') {
          hang.appendChild(nut('Duyệt', 'nut-chan nut-chan--chinh', function () {
            xuLy('/api/duyet-mon/' + m.id + '/duyet', undefined, 'Đã duyệt "' + m.ten + '". Món đã hiện cho khách.');
          }));
          hang.appendChild(nut('Từ chối', 'nut-chan nut-chan--vien', function () {
            hang.textContent = '';
            var o = el('input', 'mr-o'); o.type = 'text'; o.maxLength = 200; o.placeholder = 'Lý do (không bắt buộc)';
            var ly = el('div', 'mr-duyet-the__ly-do');
            ly.appendChild(o);
            ly.appendChild(nut('Xác nhận từ chối', 'nut-chan nut-chan--phu', function () {
              xuLy('/api/duyet-mon/' + m.id + '/tu-choi', { lyDo: o.value.trim() }, 'Đã từ chối "' + m.ten + '".');
            }));
            ly.appendChild(nut('Hủy', 'nut-chan nut-chan--vien', function () { tai(); }));
            the.appendChild(ly);
            o.focus();
          }));
        } else {
          the.appendChild(el('div', 'mr-duyet-the__dong',
            m.soDanhGia > 0 ? '★ ' + Number(m.soSao).toFixed(1).replace('.', ',') + ' (' + m.soDanhGia + ' đánh giá)' : 'Chưa có đánh giá'));
          hang.appendChild(nut('Gỡ khỏi Món tùy thích', 'nut-chan nut-chan--phu', function () {
            if (!window.confirm('Gỡ "' + m.ten + '" khỏi Món tùy thích?')) return;
            xuLy('/api/duyet-mon/' + m.id + '/go', undefined, 'Đã gỡ "' + m.ten + '".');
          }));
        }
        the.appendChild(hang);
        vung.appendChild(the);
      });
    }

    function tai() {
      return goi('GET', '/api/duyet-mon?trangThai=' + tabHienTai).then(ve);
    }

    function chonTab(tt) {
      tabHienTai = tt;
      tabCho.classList.toggle('mr-tab__nut--dang', tt === 'choduyet');
      tabDa.classList.toggle('mr-tab__nut--dang', tt === 'daduyet');
      vung.textContent = '';
      vung.appendChild(el('p', 'mr-trong', 'Đang tải...'));
      tai().catch(function (err) { vung.textContent = ''; vung.appendChild(el('p', 'mr-loi', err.message)); });
    }
    tabCho.addEventListener('click', function () { chonTab('choduyet'); });
    tabDa.addEventListener('click', function () { chonTab('daduyet'); });

    nutMo.addEventListener('click', function () {
      mo('modal-duyet');
      chonTab('choduyet');
      taiSo().catch(function () {});
    });

    // Số thông báo trên nút: tải ngay khi mở trang rồi cập nhật mỗi 15 giây (cùng nhịp làm mới danh sách đơn)
    taiSo().catch(function () {});
    setInterval(function () {
      taiSo().catch(function () {});
      var m = $('modal-duyet');
      if (m && !m.hidden && tabHienTai === 'choduyet' && !vung.querySelector('input')) tai().catch(function () {});
    }, 15000);
  })();
})();
