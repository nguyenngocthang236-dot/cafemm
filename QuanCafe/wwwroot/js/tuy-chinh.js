/* tuy-chinh.js - giao diện "Tự tạo món". Gọi API /api/custom-drinks/... */
(function () {
  'use strict';
  var API = '/api/custom-drinks';

  function tien(n) { return Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '.') + 'đ'; }
  function $(root, sel) { return root.querySelector(sel); }
  function el(tag, cls, text) {
    var e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
  }

  var toastEl, toastTimer;
  function toast(msg, loi) {
    toastEl = toastEl || document.querySelector('[data-toast]');
    if (!toastEl) return;
    toastEl.textContent = msg;
    toastEl.classList.toggle('toast--loi', !!loi);
    toastEl.classList.add('toast--hien');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toastEl.classList.remove('toast--hien'); }, 2800);
  }

  function goi(method, url, body) {
    var opt = { method: method, headers: { 'Accept': 'application/json' }, credentials: 'same-origin' };
    if (body !== undefined) { opt.headers['Content-Type'] = 'application/json'; opt.body = JSON.stringify(body); }
    return fetch(url, opt).then(function (res) {
      if (res.status === 204) return null;
      return res.json().catch(function () { return null; }).then(function (data) {
        if (!res.ok) {
          var msg = (data && (data.loi || data.title || data.detail)) || 'Có lỗi xảy ra, bạn thử lại nhé.';
          if (res.status === 401) msg = 'Bạn cần quét QR tại bàn trước khi đặt hàng.';
          var err = new Error(msg); err.status = res.status; throw err;
        }
        return data;
      });
    });
  }

  // Giỏ hàng là MỘT: lấy tổng số phần (món thường + món tự tạo + combo) rồi cập nhật số trên biểu tượng giỏ hàng.
  function capNhatSoGio(root) {
    var url = root && root.dataset ? root.dataset.urlDem : null;
    if (!url) return;
    goi('GET', url).then(function (d) {
      if (!d) return;
      document.querySelectorAll('[data-gio-so]').forEach(function (e) {
        e.textContent = String(d.tongSoLuong);
        e.classList.toggle('gio__so--rong', d.tongSoLuong === 0);
      });
    }).catch(function () { /* bỏ qua: chỉ là con số trang trí */ });
  }

  // Hộp hỏi lại "Bạn có chắc chắn?" (thay cho window.confirm để đúng giao diện). Trả về Promise<boolean>.
  function xacNhan(noiDung, nhanCo) {
    return new Promise(function (xong) {
      var nen = el('div', 'tc-xn');
      nen.setAttribute('role', 'dialog');
      nen.setAttribute('aria-modal', 'true');
      var hop = el('div', 'tc-xn__hop');
      hop.appendChild(el('p', 'tc-xn__nd', noiDung));
      var hang = el('div', 'tc-xn__nut');
      var khong = el('button', 'nut nut--vien', 'Không'); khong.type = 'button';
      var co = el('button', 'nut nut--chinh', nhanCo || 'Chắc chắn'); co.type = 'button';
      hang.appendChild(khong); hang.appendChild(co);
      hop.appendChild(hang);
      nen.appendChild(hop);
      document.body.appendChild(nen);
      co.focus();

      function dong(kq) {
        document.removeEventListener('keydown', phim);
        if (nen.parentNode) nen.parentNode.removeChild(nen);
        xong(kq);
      }
      function phim(e) { if (e.key === 'Escape') dong(false); }
      document.addEventListener('keydown', phim);
      khong.addEventListener('click', function () { dong(false); });
      co.addEventListener('click', function () { dong(true); });
      nen.addEventListener('mousedown', function (e) { if (e.target === nen) dong(false); });
    });
  }

  function hienLoi(root, msg) {
    var box = $(root, '[data-tc-loi]');
    if (!box) { toast(msg, true); return; }
    box.textContent = msg || '';
    box.hidden = !msg;
  }

  // ======================= Trang tạo món =======================
  function khoiTaoTao(root) {
    var idMon = parseInt(root.dataset.id, 10);
    var ton = parseInt(root.dataset.ton, 10) || 1;
    var vung = $(root, '[data-tc-nhom]');
    var elGia = $(root, '[data-tc-gia]');
    var elMoTa = $(root, '[data-tc-mo-ta]');
    var nutThem = $(root, '[data-tc-them]');
    var elSl = $(root, '[data-tc-sl]');
    var menu = null;
    var chon = {};      // optionId -> số lượng
    var soLy = 1;
    var maxLy = Math.max(1, Math.min(20, ton));
    var yeuCau = 0;

    function tongNhom(g) {
      return g.options.reduce(function (s, o) { return s + (chon[o.id] || 0); }, 0);
    }

    function danhSachChon() {
      return Object.keys(chon).filter(function (k) { return chon[k] > 0; })
        .map(function (k) { return { optionId: parseInt(k, 10), quantity: chon[k] }; });
    }

    function veNhom(g) {
      var box = el('div', 'tc-nhom');
      var ten = el('div', 'tc-nhom__ten', g.name);
      if (g.isRequired) ten.appendChild(el('span', 'tc-nhom__bat-buoc', 'Bắt buộc'));
      else ten.appendChild(el('small', null, '(tuỳ chọn)'));
      if (g.maxSelect > 1) ten.appendChild(el('small', null, 'tối đa ' + g.maxSelect));
      box.appendChild(ten);
      if (g.description) box.appendChild(el('div', 'tc-phu', g.description));

      var ds = el('div', 'tc-lua-chon');
      var chiMot = g.maxSelect === 1;
      g.options.forEach(function (o) {
        var gia = o.extraPrice > 0 ? ' +' + tien(o.extraPrice) : '';
        if (chiMot) {
          var chip = el('button', 'tc-chip', o.name);
          chip.type = 'button';
          if (o.extraPrice > 0) chip.appendChild(el('small', null, '+' + tien(o.extraPrice)));
          chip.setAttribute('aria-pressed', chon[o.id] ? 'true' : 'false');
          chip.addEventListener('click', function () {
            var dangChon = !!chon[o.id];
            g.options.forEach(function (x) { delete chon[x.id]; });
            if (!dangChon || g.isRequired) chon[o.id] = 1;   // nhóm bắt buộc: không cho bỏ chọn hết
            capNhat();
          });
          ds.appendChild(chip);
        } else {
          var w = el('span', 'tc-topping');
          w.dataset.co = chon[o.id] ? '1' : '0';
          w.appendChild(el('span', null, o.name + gia));
          var tru = el('button', null, '−'); tru.type = 'button'; tru.setAttribute('aria-label', 'Bớt ' + o.name);
          var sl = el('span', 'tc-topping__sl', String(chon[o.id] || 0));
          var cong = el('button', null, '+'); cong.type = 'button'; cong.setAttribute('aria-label', 'Thêm ' + o.name);
          tru.disabled = !chon[o.id];
          cong.disabled = (chon[o.id] || 0) >= o.maxQuantity || tongNhom(g) >= g.maxSelect;
          tru.addEventListener('click', function () {
            if ((chon[o.id] || 0) > 0) { chon[o.id]--; if (!chon[o.id]) delete chon[o.id]; capNhat(); }
          });
          cong.addEventListener('click', function () { chon[o.id] = (chon[o.id] || 0) + 1; capNhat(); });
          w.appendChild(tru); w.appendChild(sl); w.appendChild(cong);
          ds.appendChild(w);
        }
      });
      box.appendChild(ds);
      return box;
    }

    function ve() {
      vung.textContent = '';
      menu.groups.forEach(function (g) { vung.appendChild(veNhom(g)); });
    }

    function capNhat() {
      ve();
      elSl.value = soLy;
      var id = ++yeuCau;
      goi('POST', API + '/quote', { baseProductId: idMon, selectedOptions: danhSachChon() })
        .then(function (q) {
          if (id !== yeuCau) return;
          hienLoi(root, '');
          elGia.textContent = tien(q.unitPrice * soLy);
          elMoTa.textContent = q.description || 'Chưa chọn gì thêm';
          nutThem.disabled = false;
        })
        .catch(function (e) {
          if (id !== yeuCau) return;
          nutThem.disabled = true;
          elGia.textContent = tien(menu.basePrice * soLy);
          elMoTa.textContent = e.message;   // ví dụ "Mức đường là bắt buộc."
        });
    }

    $(root, '[data-tc-tru]').addEventListener('click', function () { if (soLy > 1) { soLy--; capNhat(); } });
    $(root, '[data-tc-cong]').addEventListener('click', function () {
      if (soLy < maxLy) { soLy++; capNhat(); } else toast('Món này chỉ còn ' + ton + ' trong kho.', true);
    });

    nutThem.addEventListener('click', function () {
      nutThem.disabled = true;
      goi('POST', API + '/cart', { baseProductId: idMon, selectedOptions: danhSachChon(), quantity: soLy })
        .then(function () {
          toast('Đã thêm vào giỏ hàng.');
          capNhatSoGio(root);
        })
        .catch(function (e) { hienLoi(root, e.message); })
        .then(function () { nutThem.disabled = false; });
    });

    $(root, '[data-tc-luu]').addEventListener('click', function () {
      var ten = $(root, '[data-tc-ten]').value.trim();
      if (!ten) { toast('Bạn đặt tên công thức nhé.', true); return; }
      var guiDuyet = $(root, '[data-tc-cong-khai]').checked;
      goi('POST', API + '/recipes', {
        name: ten, note: null, isPublic: guiDuyet,
        baseProductId: idMon, selectedOptions: danhSachChon()
      }).then(function () {
        toast(guiDuyet ? 'Đã lưu và gửi quán duyệt. Quán duyệt xong, món sẽ hiện ở Món tùy thích.' : 'Đã lưu công thức của bạn.');
      })
        .catch(function (e) { toast(e.message, true); });
    });

    goi('GET', API + '/builder/' + idMon).then(function (m) {
      menu = m;
      m.groups.forEach(function (g) {
        g.options.forEach(function (o) { if (o.isDefault) chon[o.id] = 1; });
      });
      capNhat();
    }).catch(function (e) {
      vung.textContent = '';
      hienLoi(root, e.message);
    });
  }

  // ======================= Công thức tham khảo =======================
  function moTaOptions(opts) {
    return opts.map(function (o) { return o.optionName + (o.quantity > 1 ? ' x' + o.quantity : ''); }).join(', ');
  }

  // 3.46 -> "3,5" (dấu phẩy kiểu Việt Nam, luôn 1 chữ số thập phân)
  function soSaoText(n) { return Number(n).toFixed(1).replace('.', ','); }

  var NHAN_TRANG_THAI = {
    khongcongkhai: 'Riêng tư',
    choduyet: 'Chờ quán duyệt',
    daduyet: 'Đã đăng ở Món tùy thích',
    tuchoi: 'Quán chưa duyệt'
  };

  function khoiTaoCongThuc(root) {
    var ds = $(root, '[data-tc-ds]');
    var vungMon = $(root, '[data-tc-mon-tuy-thich]');

    // Hỏi lại cho chắc chắn rồi mới thêm vào giỏ hàng chung. Gọi urlThem (POST) với body.
    function hoiRoiThem(ten, urlThem, body) {
      xacNhan('Bạn có chắc chắn muốn thêm "' + ten + '" vào giỏ hàng không?', 'Chắc chắn thêm').then(function (dongY) {
        if (!dongY) return;
        goi('POST', urlThem, body)
          .then(function () {
            toast('Đã thêm "' + ten + '" vào giỏ hàng.');
            capNhatSoGio(root);
          })
          .catch(function (e) { hienLoi(root, e.message); toast(e.message, true); });
      });
    }

    // Cả thẻ bấm được (có hỏi lại); các nút nhỏ bên trong không kích hoạt thẻ.
    function theBamDuoc(the, hanhDong) {
      the.classList.add('tc-the--bam');
      the.tabIndex = 0;
      the.setAttribute('role', 'button');
      the.addEventListener('click', function (e) {
        if (e.target.closest && e.target.closest('button, a')) return;
        hanhDong();
      });
      the.addEventListener('keydown', function (e) {
        if (e.target !== the) return;
        if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); hanhDong(); }
      });
    }

    // ---------- Công thức của tôi ----------
    function veDs() {
      goi('GET', API + '/recipes?page=1&pageSize=50').then(function (p) {
        ds.textContent = '';
        if (!p.items.length) {
          ds.appendChild(el('p', 'tc-phu', 'Bạn chưa lưu công thức nào. Hãy tạo món rồi bấm "Lưu công thức".'));
          return;
        }
        p.items.forEach(function (r) {
          var the = el('div', 'tc-the');
          var trai = el('div');
          var dong1 = el('div', 'tc-the__ten', r.name);
          var tt = r.approvalStatus || 'khongcongkhai';
          dong1.appendChild(el('span', 'tc-nhan tc-nhan--' + tt, NHAN_TRANG_THAI[tt] || tt));
          trai.appendChild(dong1);
          trai.appendChild(el('div', 'tc-the__mo-ta', r.baseProductName + (r.options.length ? ': ' + moTaOptions(r.options) : '')));
          trai.appendChild(el('div', 'tc-the__mo-ta', 'Đã đặt ' + r.orderCount + ' lần'));
          if (tt === 'tuchoi' && r.reviewNote) trai.appendChild(el('div', 'tc-the__mo-ta tc-the__mo-ta--loi', r.reviewNote));

          var phai = el('div', 'tc-the__phai');
          phai.appendChild(el('div', 'tc-the__gia', tien(r.currentUnitPrice)));

          if (r.isAvailable) {
            var them = el('button', 'tc-the__nut', 'Thêm vào giỏ'); them.type = 'button';
            them.addEventListener('click', function () {
              hoiRoiThem(r.name, API + '/recipes/' + r.id + '/add-to-cart', { quantity: 1 });
            });
            phai.appendChild(them);
            theBamDuoc(the, function () {
              hoiRoiThem(r.name, API + '/recipes/' + r.id + '/add-to-cart', { quantity: 1 });
            });
          } else {
            phai.appendChild(el('span', 'tc-the__mo-ta', 'Tạm không đặt được'));
          }

          // Gửi quán duyệt / rút lại
          var chiaSe = el('button', 'tc-the__nut tc-the__nut--phu', (tt === 'khongcongkhai' || tt === 'tuchoi') ? 'Gửi quán duyệt' : 'Rút lại');
          chiaSe.type = 'button';
          chiaSe.addEventListener('click', function () {
            var gui = (tt === 'khongcongkhai' || tt === 'tuchoi');
            var hoi = gui
              ? 'Gửi "' + r.name + '" cho quán duyệt để đăng ở Món tùy thích?'
              : 'Rút "' + r.name + '" khỏi Món tùy thích?';
            xacNhan(hoi, gui ? 'Gửi' : 'Rút lại').then(function (dongY) {
              if (!dongY) return;
              goi('PATCH', API + '/recipes/' + r.id, { isPublic: gui })
                .then(function () { toast(gui ? 'Đã gửi quán duyệt.' : 'Đã rút lại.'); veDs(); veMon(); })
                .catch(function (e) { toast(e.message, true); });
            });
          });
          phai.appendChild(chiaSe);

          var xoa = el('button', 'tc-the__nut tc-the__nut--xoa', 'Xóa'); xoa.type = 'button';
          xoa.addEventListener('click', function () {
            xacNhan('Xóa công thức "' + r.name + '"?', 'Xóa').then(function (dongY) {
              if (!dongY) return;
              goi('DELETE', API + '/recipes/' + r.id).then(function () { veDs(); veMon(); }).catch(function (e) { hienLoi(root, e.message); });
            });
          });
          phai.appendChild(xoa);

          the.appendChild(trai); the.appendChild(phai);
          ds.appendChild(the);
        });
      }).catch(function (e) { ds.textContent = ''; hienLoi(root, e.message); });
    }

    // ---------- Món tùy thích (đã duyệt, có chấm sao) ----------
    function veSao(m, nhanSao, cacNut) {
      nhanSao.textContent = m.soDanhGia > 0
        ? '★ ' + soSaoText(m.soSao) + ' (' + m.soDanhGia + ' đánh giá)'
        : 'Chưa có đánh giá';
      cacNut.forEach(function (nut, i) {
        var bat = (m.saoCuaToi || 0) >= i + 1;
        nut.classList.toggle('tc-sao--bat', bat);
        nut.setAttribute('aria-pressed', bat ? 'true' : 'false');
      });
    }

    function veMon() {
      goi('GET', '/api/mon-tuy-thich').then(function (list) {
        vungMon.textContent = '';
        if (!list.length) {
          vungMon.appendChild(el('p', 'tc-phu', 'Chưa có món tùy thích nào được quán duyệt.'));
          return;
        }
        list.forEach(function (m) {
          var the = el('div', 'tc-the');
          var trai = el('div');
          trai.appendChild(el('div', 'tc-the__ten', m.ten));
          trai.appendChild(el('div', 'tc-the__mo-ta', m.monNen + (m.tuyChon.length ? ': ' + moTaOptions(m.tuyChon) : '')));
          if (m.ghiChu) trai.appendChild(el('div', 'tc-the__mo-ta', m.ghiChu));

          // Hàng chấm sao 1-5 + sao trung bình
          var hangSao = el('div', 'tc-sao-hang');
          var cacNut = [];
          var nhanSao = el('span', 'tc-sao-nhan');
          for (var i = 1; i <= 5; i++) {
            (function (so) {
              var nut = el('button', 'tc-sao', '★'); nut.type = 'button';
              nut.setAttribute('aria-label', 'Chấm ' + so + ' sao');
              if (m.cuaToi) { nut.disabled = true; nut.title = 'Đây là món của bạn'; }
              nut.addEventListener('click', function () {
                goi('POST', '/api/mon-tuy-thich/' + m.id + '/danh-gia', { soSao: so })
                  .then(function (kq) {
                    m.soSao = kq.soSao; m.soDanhGia = kq.soDanhGia; m.saoCuaToi = kq.saoCuaToi;
                    veSao(m, nhanSao, cacNut);
                    toast('Cảm ơn bạn đã chấm ' + so + ' sao.');
                  })
                  .catch(function (e) { toast(e.message, true); });
              });
              cacNut.push(nut);
              hangSao.appendChild(nut);
            })(i);
          }
          hangSao.appendChild(nhanSao);
          veSao(m, nhanSao, cacNut);
          trai.appendChild(hangSao);

          var phai = el('div', 'tc-the__phai');
          phai.appendChild(el('div', 'tc-the__gia', tien(m.gia)));
          if (m.datDuoc) {
            var them = el('button', 'tc-the__nut', 'Thêm vào giỏ'); them.type = 'button';
            them.addEventListener('click', function () {
              hoiRoiThem(m.ten, '/api/mon-tuy-thich/' + m.id + '/them-vao-gio', { soLuong: 1 });
            });
            phai.appendChild(them);
            theBamDuoc(the, function () {
              hoiRoiThem(m.ten, '/api/mon-tuy-thich/' + m.id + '/them-vao-gio', { soLuong: 1 });
            });
          } else {
            phai.appendChild(el('span', 'tc-the__mo-ta', 'Tạm không đặt được'));
          }

          the.appendChild(trai); the.appendChild(phai);
          vungMon.appendChild(the);
        });
      }).catch(function () { vungMon.textContent = ''; });
    }

    veDs(); veMon();
  }

  document.addEventListener('DOMContentLoaded', function () {
    var root = document.querySelector('[data-tc]');
    if (!root) return;
    var loai = root.dataset.tc;
    if (loai === 'tao') khoiTaoTao(root);
    else if (loai === 'cong-thuc') khoiTaoCongThuc(root);
  });
})();
