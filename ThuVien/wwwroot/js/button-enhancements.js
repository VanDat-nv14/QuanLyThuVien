// Button Enhancements for ThuVien Project
// Cải thiện UX cho các nút trong dự án

document.addEventListener('DOMContentLoaded', function() {
    // Cải thiện các nút xóa
    enhanceDeleteButtons();
    
    // Cải thiện các nút cập nhật trạng thái
    enhanceStatusToggleButtons();
    
    // Cải thiện các nút đăng ký mượn
    enhanceBorrowButtons();
    
    // Cải thiện các nút đặt chỗ
    enhanceReservationButtons();
    
    // Thêm loading states cho các form
    enhanceFormSubmissions();
    
    // Cải thiện các nút navigation
    enhanceNavigationButtons();
});

// Cải thiện các nút xóa
function enhanceDeleteButtons() {
    const deleteButtons = document.querySelectorAll('a[href*="/Delete"], button[onclick*="delete"], .btn-danger[onclick*="confirm"]');
    
    deleteButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            const isConfirmed = confirm('Bạn có chắc chắn muốn thực hiện hành động này? Hành động này không thể hoàn tác.');
            if (!isConfirmed) {
                e.preventDefault();
                return false;
            }
            
            // Thêm loading state
            const originalText = this.innerHTML;
            this.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Đang xử lý...';
            this.disabled = true;
            
            // Khôi phục sau 3 giây nếu có lỗi
            setTimeout(() => {
                this.innerHTML = originalText;
                this.disabled = false;
            }, 3000);
        });
    });
}

// Cải thiện các nút cập nhật trạng thái
function enhanceStatusToggleButtons() {
    const toggleButtons = document.querySelectorAll('[onclick*="toggle"], [onclick*="status"]');
    
    toggleButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            const isConfirmed = confirm('Bạn có muốn thay đổi trạng thái này?');
            if (!isConfirmed) {
                e.preventDefault();
                return false;
            }
        });
    });
}

// Cải thiện các nút đăng ký mượn
function enhanceBorrowButtons() {
    const borrowButtons = document.querySelectorAll('[onclick*="dangKy"], [onclick*="borrow"]');
    
    borrowButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            // Kiểm tra xem người dùng đã đăng nhập chưa
            if (!document.querySelector('[data-user-id]')) {
                alert('Vui lòng đăng nhập để thực hiện chức năng này.');
                e.preventDefault();
                return false;
            }
        });
    });
}

// Cải thiện các nút đặt chỗ
function enhanceReservationButtons() {
    const reservationButtons = document.querySelectorAll('[onclick*="datCho"], [onclick*="reserve"]');
    
    reservationButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            const isConfirmed = confirm('Bạn có muốn đặt chỗ tài nguyên này? Bạn sẽ được thông báo khi có sẵn.');
            if (!isConfirmed) {
                e.preventDefault();
                return false;
            }
        });
    });
}

// Cải thiện form submissions
function enhanceFormSubmissions() {
    const forms = document.querySelectorAll('form');
    
    forms.forEach(form => {
        form.addEventListener('submit', function(e) {
            const submitButton = form.querySelector('button[type="submit"]');
            if (submitButton) {
                const originalText = submitButton.innerHTML;
                submitButton.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Đang xử lý...';
                submitButton.disabled = true;
                
                // Khôi phục sau 5 giây nếu có lỗi
                setTimeout(() => {
                    submitButton.innerHTML = originalText;
                    submitButton.disabled = false;
                }, 5000);
            }
        });
    });
}

// Cải thiện các nút navigation
function enhanceNavigationButtons() {
    const navButtons = document.querySelectorAll('a[href], button[onclick*="location"]');
    
    navButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            // Thêm hiệu ứng loading cho các link quan trọng
            if (this.href && (this.href.includes('/Create') || this.href.includes('/Edit') || this.href.includes('/Delete'))) {
                this.style.opacity = '0.7';
                this.style.pointerEvents = 'none';
                
                setTimeout(() => {
                    this.style.opacity = '1';
                    this.style.pointerEvents = 'auto';
                }, 1000);
            }
        });
    });
}

// Hàm tiện ích để hiển thị thông báo
function showNotification(message, type = 'info') {
    const notification = document.createElement('div');
    notification.className = `alert alert-${type} alert-dismissible fade show position-fixed`;
    notification.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';
    notification.innerHTML = `
        ${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    
    document.body.appendChild(notification);
    
    // Tự động ẩn sau 5 giây
    setTimeout(() => {
        if (notification.parentNode) {
            notification.remove();
        }
    }, 5000);
}

// Hàm tiện ích để xác nhận hành động
function confirmAction(message, callback) {
    if (confirm(message)) {
        callback();
    }
}

// Hàm tiện ích để disable/enable button
function toggleButtonState(button, disabled = true, loadingText = 'Đang xử lý...') {
    if (disabled) {
        button.disabled = true;
        button.dataset.originalText = button.innerHTML;
        button.innerHTML = `<i class="fas fa-spinner fa-spin"></i> ${loadingText}`;
    } else {
        button.disabled = false;
        button.innerHTML = button.dataset.originalText || button.innerHTML;
    }
}

// Cải thiện các modal
function enhanceModals() {
    const modals = document.querySelectorAll('.modal');
    
    modals.forEach(modal => {
        // Thêm hiệu ứng fade in/out
        modal.addEventListener('show.bs.modal', function() {
            this.style.opacity = '0';
            setTimeout(() => {
                this.style.opacity = '1';
            }, 10);
        });
        
        // Cải thiện UX khi đóng modal
        modal.addEventListener('hidden.bs.modal', function() {
            const forms = this.querySelectorAll('form');
            forms.forEach(form => form.reset());
        });
    });
}

// Cải thiện các dropdown
function enhanceDropdowns() {
    const dropdowns = document.querySelectorAll('.dropdown-toggle');
    
    dropdowns.forEach(dropdown => {
        dropdown.addEventListener('click', function(e) {
            // Thêm hiệu ứng ripple
            const ripple = document.createElement('span');
            ripple.className = 'ripple';
            ripple.style.cssText = `
                position: absolute;
                border-radius: 50%;
                background: rgba(255, 255, 255, 0.3);
                transform: scale(0);
                animation: ripple 0.6s linear;
                pointer-events: none;
            `;
            
            const rect = this.getBoundingClientRect();
            const size = Math.max(rect.width, rect.height);
            ripple.style.width = ripple.style.height = size + 'px';
            ripple.style.left = (e.clientX - rect.left - size / 2) + 'px';
            ripple.style.top = (e.clientY - rect.top - size / 2) + 'px';
            
            this.appendChild(ripple);
            
            setTimeout(() => {
                ripple.remove();
            }, 600);
        });
    });
}

// Thêm CSS cho hiệu ứng ripple
const style = document.createElement('style');
style.textContent = `
    @keyframes ripple {
        to {
            transform: scale(4);
            opacity: 0;
        }
    }
    
    .btn {
        position: relative;
        overflow: hidden;
    }
    
    .btn:focus {
        box-shadow: 0 0 0 0.2rem rgba(0, 123, 255, 0.25);
    }
    
    .btn:disabled {
        cursor: not-allowed;
        opacity: 0.6;
    }
    
    .btn-loading {
        pointer-events: none;
    }
    
    .btn-loading::after {
        content: '';
        position: absolute;
        width: 16px;
        height: 16px;
        margin: auto;
        border: 2px solid transparent;
        border-top-color: #ffffff;
        border-radius: 50%;
        animation: button-loading-spinner 1s ease infinite;
    }
    
    @keyframes button-loading-spinner {
        from {
            transform: rotate(0turn);
        }
        to {
            transform: rotate(1turn);
        }
    }
`;
document.head.appendChild(style);

// Khởi tạo các cải thiện khi trang load
window.addEventListener('load', function() {
    enhanceModals();
    enhanceDropdowns();
    
    // Thêm tooltip cho các nút
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
}); 