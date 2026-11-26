/* =========================================================
   qr-thanh-toan.js — Ảnh mã QR thanh toán trên Dashboard quản lý

   1) Nút "Ảnh mã QR" (Các tác vụ khác): quản lý tải lên / thay / xóa ảnh QR tài khoản ngân hàng.
        GET    /api/qr-thanh-toan   -> { coAnh, url }
        POST   /api/qr-thanh-toan   -> tải ảnh (multipart, trường "anh")
        DELETE /api/qr-thanh-toan   -> xóa ảnh
   2) window.QrThanhToan.moThanhToan({...}): hiện ảnh QR khi thanh toán bằng "Chuyển khoản";
      dashboard.js gọi hàm này. Chỉ khi bấm "Đã nhận tiền, xác nhận thanh toán" mới ghi nhận thanh toán.

   File này dùng goiApi / hienToast / dinhDangTien do dashboard.js chia sẻ qua window.QuanCafeDashboard
   (chỉ dùng lúc người dùng bấm, nên thứ tự nạp file không quan trọng).
   ========================================================= */
(function () {
  'use strict';

  var URL_API = '/api/qr-thanh-toan';
  var DUNG_LUONG_TOI_DA = 5 * 1024 * 1024; // 5MB (khớp QrThanhToan.DungLuongToiDa ở server)
  var DINH_DANG_HOP_LE = ['image/jpeg', 'image/png', 'image/webp'];

  function dash() { return window.QuanCafeDashboard || null; }

  function toast(noiDung, laLoi) {
    var d = dash();
    if (d && d.hienToast) d.hienToast(noiDung, laLoi);
  }

  function goi(phuongThuc, url, body) {
    var d = dash();
    if (!d || !d.goiApi) return Promise.reject(new Error('Trang chưa tải xong, hãy tải lại trang.'));
    return d.goiApi(phuongThuc, url, body);
  }

  function dinhDangTien(so) {
    var d = dash();
    if (d && d.dinhDangTien) return d.dinhDangTien(so);
    return Math.round(Number(so) || 0).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '.') + 'đ';
  }

  // Lấy trạng thái ảnh QR hiện tại từ máy chủ (?t=... để không bao giờ dùng bản cũ trong cache)
  function layQr() {
    return goi('GET', URL_API + '?t=' + Date.now()).then(function (d) {
      return { coAnh: !!(d && d.coAnh), url: (d && d.url) || null };
    });
  }

  // ========================================================
  // 1) MODAL "Ảnh mã QR" — quản lý tải ảnh lên
  // ========================================================
  var modalAnh = document.getElementById('modal-qr-anh');
  if (modalAnh) {
    var nutMo = document.getElementById('nut-anh-ma-qr');
    var nutDongAnh = document.getElementById('nut-dong-modal-qr-anh');
    var vungAnh = document.getElementById('qr-anh-vung');
    var oXemTruoc = document.getElementById('qr-anh-xem-truoc');
    var oTrong = document.getElementById('qr-anh-trong');
    var oChonFile = document.getElementById('qr-anh-file');
    var oLoiAnh = document.getElementById('qr-anh-loi');
    var oTrangThai = document.getElementById('qr-anh-trang-thai');
    var nutXoa = document.getElementById('qr-anh-xoa');
    var nutDoi = document.getElementById('qr-anh-doi');
    var nutLuu = document.getElementById('qr-anh-luu');

    var daLuu = { coAnh: false, url: null }; // ảnh đang lưu trên máy chủ
    var fileDangChon = null;                 // File mới người dùng vừa chọn (chưa lưu)
    var urlXemTruoc = null;                  // objectURL xem trước của fileDangChon
    var dangLuu = false;
    var luotMoAnh = 0;                       // bỏ qua kết quả tải của lượt mở cũ

    var capNhatHienThi = function () {
      var nguon = fileDangChon ? urlXemTruoc : (daLuu.coAnh ? daLuu.url : null);
      if (nguon) {
        oXemTruoc.src = nguon;
        oXemTruoc.hidden = false;
        oTrong.hidden = true;
      } else {
        oXemTruoc.removeAttribute('src');
        oXemTruoc.hidden = true;
        oTrong.hidden = false;
      }
      nutXoa.hidden = !daLuu.coAnh;
      nutXoa.disabled = dangLuu;
      nutDoi.disabled = dangLuu;
      nutLuu.disabled = !fileDangChon || dangLuu;
      oTrangThai.textContent = fileDangChon
        ? 'Đã chọn ảnh mới. Bấm "Lưu ảnh" để áp dụng.'
        : (daLuu.coAnh
          ? 'Đang dùng ảnh này khi thanh toán bằng Chuyển khoản.'
          : 'Chưa có ảnh mã QR. Hãy tải lên để khách quét khi chuyển khoản.');
    };

    var baoLoi = function (noiDung) {
      oLoiAnh.textContent = noiDung;
      oLoiAnh.hidden = false;
    };
    var xoaLoi = function () {
      oLoiAnh.hidden = true;
      oLoiAnh.textContent = '';
    };

    var boChon = function () {
      if (urlXemTruoc) { URL.revokeObjectURL(urlXemTruoc); urlXemTruoc = null; }
      fileDangChon = null;
      oChonFile.value = '';
    };

    var xuLyFile = function (file) {
      xoaLoi();
      if (!file) return;

      var loaiHopLe = DINH_DANG_HOP_LE.indexOf(file.type) !== -1 ||
        (file.type === '' && /\.(png|jpe?g|webp)$/i.test(file.name || ''));
      if (!loaiHopLe) { baoLoi('Chỉ chấp nhận ảnh JPG, PNG, WEBP.'); return; }
      if (file.size > DUNG_LUONG_TOI_DA) { baoLoi('Ảnh quá lớn, chỉ nhận ảnh dưới 5MB.'); return; }

      boChon();
      fileDangChon = file;
      urlXemTruoc = URL.createObjectURL(file);
      capNhatHienThi();
    };

    var moModalAnh = function () {
      modalAnh.hidden = false;
      boChon();
      xoaLoi();
      luotMoAnh += 1;
      var luot = luotMoAnh;
      capNhatHienThi();
      layQr().then(function (qr) {
        if (luot !== luotMoAnh) return;
        daLuu = qr;
        capNhatHienThi();
      }).catch(function (err) {
        if (luot !== luotMoAnh) return;
        baoLoi((err && err.message) || 'Không tải được ảnh mã QR hiện tại.');
      });
    };

    var dongModalAnh = function () {
      modalAnh.hidden = true;
      luotMoAnh += 1;
      boChon();
    };

    if (nutMo) nutMo.addEventListener('click', moModalAnh);
    nutDongAnh.addEventListener('click', dongModalAnh);
    modalAnh.addEventListener('mousedown', function (e) { if (e.target === modalAnh) dongModalAnh(); });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && !modalAnh.hidden) dongModalAnh();
    });

    vungAnh.addEventListener('click', function () { if (!dangLuu) oChonFile.click(); });
    vungAnh.addEventListener('keydown', function (e) {
      if ((e.key === 'Enter' || e.key === ' ') && !dangLuu) { e.preventDefault(); oChonFile.click(); }
    });
    nutDoi.addEventListener('click', function () { oChonFile.click(); });
    oChonFile.addEventListener('change', function () { xuLyFile(oChonFile.files[0]); });

    ['dragenter', 'dragover'].forEach(function (ten) {
      vungAnh.addEventListener(ten, function (e) {
        e.preventDefault();
        vungAnh.classList.add('qr-vung--dang-keo');
      });
    });
    ['dragleave', 'drop'].forEach(function (ten) {
      vungAnh.addEventListener(ten, function (e) {
        e.preventDefault();
        vungAnh.classList.remove('qr-vung--dang-keo');
      });
    });
    vungAnh.addEventListener('drop', function (e) {
      var file = e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0];
      if (!dangLuu) xuLyFile(file);
    });

    nutLuu.addEventListener('click', function () {
      if (!fileDangChon || dangLuu) return;
      dangLuu = true;
      xoaLoi();
      capNhatHienThi();

      var fd = new FormData();
      fd.append('anh', fileDangChon);

      goi('POST', URL_API, fd)
        .then(function () {
          toast('Đã lưu ảnh mã QR.');
          return layQr();
        })
        .then(function (qr) {
          boChon();
          daLuu = qr;
        })
        .catch(function (err) {
          baoLoi((err && err.message) || 'Không lưu được ảnh mã QR.');
        })
        .then(function () {
          dangLuu = false;
          capNhatHienThi();
        });
    });

    nutXoa.addEventListener('click', function () {
      if (dangLuu || !daLuu.coAnh) return;
      if (!window.confirm('Xóa ảnh mã QR hiện tại? Khi chọn Chuyển khoản sẽ không còn ảnh để khách quét.')) return;

      dangLuu = true;
      xoaLoi();
      capNhatHienThi();

      goi('DELETE', URL_API)
        .then(function () {
          toast('Đã xóa ảnh mã QR.');
          return layQr();
        })
        .then(function (qr) {
          boChon();
          daLuu = qr;
        })
        .catch(function (err) {
          baoLoi((err && err.message) || 'Không xóa được ảnh mã QR.');
        })
        .then(function () {
          dangLuu = false;
          capNhatHienThi();
        });
    });
  }

  // ========================================================
  // 2) MODAL "Thanh toán chuyển khoản" — hiện ảnh QR cho khách quét
  // ========================================================
  var modalTT = document.getElementById('modal-qr-thanh-toan');
  var QrThanhToan = {
    // opts: { maBan, maDon, tong, onXacNhan: function () -> Promise }
    // onXacNhan được gọi khi quản lý bấm "Đã nhận tiền, xác nhận thanh toán".
    // Promise thành công -> đóng modal; thất bại (đã tự báo lỗi) -> modal vẫn mở để thử lại / đóng.
    moThanhToan: function () {}
  };

  if (modalTT) {
    var oThongTin = document.getElementById('qr-tt-thong-tin');
    var oTien = document.getElementById('qr-tt-tien');
    var oAnhTT = document.getElementById('qr-tt-anh');
    var oChuaCo = document.getElementById('qr-tt-chua-co');
    var nutXacNhan = document.getElementById('qr-tt-xac-nhan');
    var nutDongTT = document.getElementById('qr-tt-dong');
    var nutDongX = document.getElementById('nut-dong-modal-qr-tt');

    var dangMoTT = null;       // opts của lần mở hiện tại
    var dangXacNhan = false;
    var luotMoTT = 0;

    var dongModalTT = function () {
      modalTT.hidden = true;
      dangMoTT = null;
      luotMoTT += 1;
    };

    QrThanhToan.moThanhToan = function (opts) {
      opts = opts || {};
      dangMoTT = opts;
      dangXacNhan = false;
      luotMoTT += 1;
      var luot = luotMoTT;

      oThongTin.textContent = (opts.maBan ? 'Bàn ' + opts.maBan + ' · ' : '') + 'Đơn ' + (opts.maDon || '');
      oTien.textContent = dinhDangTien(opts.tong);
      oAnhTT.removeAttribute('src');
      oAnhTT.hidden = true;
      oChuaCo.textContent = 'Đang tải ảnh mã QR...';
      oChuaCo.hidden = false;
      nutXacNhan.disabled = false;
      modalTT.hidden = false;

      layQr().then(function (qr) {
        if (luot !== luotMoTT) return;
        if (qr.coAnh) {
          oAnhTT.src = qr.url;
          oAnhTT.hidden = false;
          oChuaCo.hidden = true;
        } else {
          oChuaCo.textContent = 'Quán chưa có ảnh mã QR. Hãy vào "Các tác vụ khác" → "Ảnh mã QR" để tải ảnh lên. ' +
            'Bạn vẫn có thể xác nhận thanh toán nếu khách đã chuyển khoản bằng cách khác.';
          oChuaCo.hidden = false;
        }
      }).catch(function () {
        if (luot !== luotMoTT) return;
        oChuaCo.textContent = 'Không tải được ảnh mã QR. Kiểm tra kết nối rồi mở lại.';
        oChuaCo.hidden = false;
      });
    };

    nutXacNhan.addEventListener('click', function () {
      if (!dangMoTT || dangXacNhan) return;
      var opts = dangMoTT;
      dangXacNhan = true;
      nutXacNhan.disabled = true;

      Promise.resolve()
        .then(function () { return opts.onXacNhan ? opts.onXacNhan() : null; })
        .then(function () {
          if (dangMoTT === opts) dongModalTT();
        })
        .catch(function () { /* dashboard.js đã hiện thông báo lỗi; giữ modal mở */ })
        .then(function () {
          dangXacNhan = false;
          nutXacNhan.disabled = false;
        });
    });

    nutDongTT.addEventListener('click', dongModalTT);
    nutDongX.addEventListener('click', dongModalTT);
    modalTT.addEventListener('mousedown', function (e) { if (e.target === modalTT) dongModalTT(); });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && !modalTT.hidden) dongModalTT();
    });
  }

  window.QrThanhToan = QrThanhToan;
})();
