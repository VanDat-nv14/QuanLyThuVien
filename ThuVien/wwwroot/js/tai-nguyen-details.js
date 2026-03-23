// JavaScript for TaiNguyen Details page
document.addEventListener('DOMContentLoaded', function() {
    // Initialize tooltips if any
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
});

function showDangKyModal(taiNguyenId, tenTaiNguyen) {
    document.getElementById('taiNguyenId').value = taiNguyenId;
    document.getElementById('tenTaiNguyen').textContent = tenTaiNguyen;
    
    // Set default dates
    const today = new Date();
    const tomorrow = new Date(today);
    tomorrow.setDate(tomorrow.getDate() + 1);
    const weekLater = new Date(today);
    weekLater.setDate(weekLater.getDate() + 8);
    
    document.getElementById('ngayMuon').value = tomorrow.toISOString().split('T')[0];
    document.getElementById('ngayTra').value = weekLater.toISOString().split('T')[0];
    
    new bootstrap.Modal(document.getElementById('dangKyModal')).show();
}

function showUpdateQuantityModal(taiNguyenId, currentQuantity) {
    document.getElementById('updateTaiNguyenId').value = taiNguyenId;
    document.getElementById('currentQuantity').value = currentQuantity;
    document.getElementById('newQuantity').value = currentQuantity;
    
    new bootstrap.Modal(document.getElementById('updateQuantityModal')).show();
}

function datCho(taiNguyenId) {
    if (confirm('Bạn có muốn đặt chỗ tài nguyên này?')) {
        fetch('/TaiNguyen/DatCho', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
            },
            body: JSON.stringify({ id: taiNguyenId })
        })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                toastr.success(data.message);
                // Update button state
                setTimeout(() => location.reload(), 1000);
            } else {
                toastr.error(data.message);
            }
        })
        .catch(error => {
            toastr.error('Có lỗi xảy ra');
            console.error('Error:', error);
        });
    }
}

// Handle đăng ký form
document.getElementById('dangKyForm').addEventListener('submit', function(e) {
    e.preventDefault();
    
    const formData = {
        taiNguyenId: document.getElementById('taiNguyenId').value,
        ngayMuonDuKien: document.getElementById('ngayMuon').value,
        ngayTraDuKien: document.getElementById('ngayTra').value,
        soLuong: document.getElementById('soLuong').value
    };
    
    fetch('/DangKy/Create', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(formData)
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            bootstrap.Modal.getInstance(document.getElementById('dangKyModal')).hide();
            toastr.success(data.message);
        } else {
            toastr.error(data.message);
        }
    })
    .catch(error => {
        toastr.error('Có lỗi xảy ra');
        console.error('Error:', error);
    });
});

// Handle update quantity form
document.getElementById('updateQuantityForm').addEventListener('submit', function(e) {
    e.preventDefault();
    
    const taiNguyenId = document.getElementById('updateTaiNguyenId').value;
    const soLuongMoi = document.getElementById('newQuantity').value;
    
    fetch('/TaiNguyen/CapNhatSoLuong', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
        },
        body: JSON.stringify({ id: taiNguyenId, soLuongMoi: soLuongMoi })
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            bootstrap.Modal.getInstance(document.getElementById('updateQuantityModal')).hide();
            toastr.success(data.message);
            // Reload page to show updated quantity
            setTimeout(() => location.reload(), 1000);
        } else {
            toastr.error(data.message);
        }
    })
    .catch(error => {
        toastr.error('Có lỗi xảy ra');
        console.error('Error:', error);
    });
});