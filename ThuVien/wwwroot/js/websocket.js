let websocket = null;
let reconnectInterval = null;
let isReconnecting = false;

function initWebSocket() {
    connectWebSocket();
}

function connectWebSocket() {
    if (websocket && websocket.readyState === WebSocket.OPEN) {
        return;
    }

    const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
    const wsUrl = `${protocol}//${window.location.host}/ws`;

    try {
        websocket = new WebSocket(wsUrl);

        websocket.onopen = function(event) {
            console.log('WebSocket connected');
            isReconnecting = false;
            if (reconnectInterval) {
                clearInterval(reconnectInterval);
                reconnectInterval = null;
            }
            
            // Subscribe to notifications
            sendMessage('subscribe', 'notifications');
            
            // Send ping to keep connection alive
            setInterval(() => {
                if (websocket && websocket.readyState === WebSocket.OPEN) {
                    sendMessage('ping');
                }
            }, 30000);
        };

        websocket.onmessage = function(event) {
            try {
                const data = JSON.parse(event.data);
                handleWebSocketMessage(data);
            } catch (error) {
                console.error('Error parsing WebSocket message:', error);
            }
        };

        websocket.onclose = function(event) {
            console.log('WebSocket disconnected');
            websocket = null;
            
            if (!isReconnecting) {
                reconnectWebSocket();
            }
        };

        websocket.onerror = function(error) {
            console.error('WebSocket error:', error);
        };

    } catch (error) {
        console.error('Error creating WebSocket:', error);
        reconnectWebSocket();
    }
}

function reconnectWebSocket() {
    if (isReconnecting) return;
    
    isReconnecting = true;
    console.log('Attempting to reconnect WebSocket...');
    
    reconnectInterval = setInterval(() => {
        if (!websocket || websocket.readyState === WebSocket.CLOSED) {
            connectWebSocket();
        }
    }, 5000);
}

function sendMessage(type, channel = null, data = null) {
    if (websocket && websocket.readyState === WebSocket.OPEN) {
        const message = {
            type: type,
            channel: channel,
            data: data
        };
        websocket.send(JSON.stringify(message));
    }
}

function handleWebSocketMessage(data) {
    switch (data.type) {
        case 'notification':
            handleNotification(data.data);
            break;
        case 'message':
            handleMessage(data.content);
            break;
        case 'broadcast':
            handleBroadcast(data.content);
            break;
        case 'pong':
            // Handle ping-pong
            break;
        case 'subscribed':
            console.log(`Subscribed to channel: ${data.channel}`);
            break;
        default:
            console.log('Unknown message type:', data.type);
    }
}

function handleNotification(notification) {
    // Update notification badge
    updateNotificationBadge();
    
    // Show toast notification
    const iconClass = notification.icon || 'fas fa-info-circle';
    const colorClass = notification.color || 'primary';
    
    toastr.options = {
        "closeButton": true,
        "progressBar": true,
        "positionClass": "toast-top-right",
        "timeOut": "5000"
    };
    
    const toastrMethod = getToastrMethod(colorClass);
    toastr[toastrMethod](`<i class="${iconClass}"></i> ${notification.noiDung}`, notification.tieuDe);
    
    // Add to notification dropdown
    addToNotificationDropdown(notification);
    
    // Play notification sound (optional)
    playNotificationSound();
}

function handleMessage(message) {
    console.log('Received message:', message);
}

function handleBroadcast(message) {
    toastr.info(message, 'Thông báo hệ thống');
}

function updateNotificationBadge() {
    fetch('/Home/GetUnreadNotificationCount')
        .then(response => response.json())
        .then(data => {
            const badge = document.getElementById('notificationBadge');
            if (data.count > 0) {
                badge.textContent = data.count;
                badge.style.display = 'block';
            } else {
                badge.style.display = 'none';
            }
        })
        .catch(error => console.error('Error fetching notification count:', error));
}

function addToNotificationDropdown(notification) {
    const notificationList = document.getElementById('notificationList');
    
    // Remove "no notifications" message if it exists
    const noNotificationMsg = notificationList.querySelector('.text-muted');
    if (noNotificationMsg) {
        noNotificationMsg.remove();
    }
    
    // Create notification item with improved styling
    const notificationItem = document.createElement('li');
    const isUnread = !notification.daDoc;
    const unreadClass = isUnread ? 'unread-notification' : '';
    const unreadBadge = isUnread ? '<span class="badge bg-primary position-absolute top-0 end-0 mt-1 me-1" style="font-size: 0.6rem;">Mới</span>' : '';
    
    notificationItem.innerHTML = `
        <a class="dropdown-item notification-item ${unreadClass}" href="#" onclick="markAsRead(${notification.id || 0}, this)" data-id="${notification.id || 0}">
            <div class="position-relative">
                ${unreadBadge}
                <div class="d-flex align-items-start">
                    <div class="flex-shrink-0 me-3">
                        <div class="notification-icon-wrapper">
                            <i class="${notification.icon || 'fas fa-info-circle'} text-${notification.color || 'primary'}"></i>
                        </div>
                    </div>
                    <div class="flex-grow-1" style="min-width: 0;">
                        <div class="d-flex justify-content-between align-items-start mb-1">
                            <h6 class="dropdown-item-title mb-0 text-truncate" style="max-width: 200px;">${notification.tieuDe}</h6>
                            <small class="text-muted ms-2 flex-shrink-0">${formatDateTime(notification.ngayTao)}</small>
                        </div>
                        <p class="dropdown-item-text text-muted small mb-0" style="display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; line-height: 1.3;">${notification.noiDung}</p>
                    </div>
                </div>
            </div>
        </a>
    `;
    
    // Insert at the beginning (most recent first)
    notificationList.insertBefore(notificationItem, notificationList.firstChild);
    
    // Keep only the latest 10 notifications
    while (notificationList.children.length > 10) {
        notificationList.removeChild(notificationList.lastChild);
    }
    
    // Add hover effect
    const notificationLink = notificationItem.querySelector('.notification-item');
    notificationLink.addEventListener('mouseenter', function() {
        this.style.backgroundColor = '#f8f9fa';
    });
    notificationLink.addEventListener('mouseleave', function() {
        this.style.backgroundColor = '';
    });
}

function markAsRead(notificationId, element) {
    if (notificationId > 0) {
        // Visual feedback
        if (element) {
            element.classList.remove('unread-notification');
            const badge = element.querySelector('.badge');
            if (badge) {
                badge.remove();
            }
            element.style.opacity = '0.7';
            setTimeout(() => {
                element.style.opacity = '1';
            }, 300);
        }
        
        fetch('/Home/MarkNotificationAsRead', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
            },
            body: JSON.stringify({ id: notificationId })
        })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                updateNotificationBadge();
                // Show success feedback
                if (element) {
                    const icon = element.querySelector('.notification-icon-wrapper i');
                    if (icon) {
                        const originalClass = icon.className;
                        icon.className = 'fas fa-check text-success';
                        setTimeout(() => {
                            icon.className = originalClass;
                        }, 1000);
                    }
                }
            }
        })
        .catch(error => console.error('Error marking notification as read:', error));
    }
}

function getToastrMethod(colorClass) {
    switch (colorClass) {
        case 'success': return 'success';
        case 'warning': return 'warning';
        case 'danger': return 'error';
        case 'info': return 'info';
        default: return 'info';
    }
}

function playNotificationSound() {
    // Create a simple beep sound (optional)
    try {
        const audioContext = new (window.AudioContext || window.webkitAudioContext)();
        const oscillator = audioContext.createOscillator();
        const gainNode = audioContext.createGain();
        
        oscillator.connect(gainNode);
        gainNode.connect(audioContext.destination);
        
        oscillator.frequency.value = 800;
        oscillator.type = 'sine';
        
        gainNode.gain.setValueAtTime(0.1, audioContext.currentTime);
        gainNode.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.2);
        
        oscillator.start(audioContext.currentTime);
        oscillator.stop(audioContext.currentTime + 0.2);
    } catch (error) {
        // Silent fail if audio context is not supported
    }
}

function formatDateTime(dateTime) {
    const date = new Date(dateTime);
    const now = new Date();
    const diffInMinutes = Math.floor((now - date) / 60000);
    
    if (diffInMinutes < 1) {
        return 'Vừa xong';
    } else if (diffInMinutes < 60) {
        return `${diffInMinutes} phút trước`;
    } else if (diffInMinutes < 1440) {
        const hours = Math.floor(diffInMinutes / 60);
        return `${hours} giờ trước`;
    } else {
        return date.toLocaleDateString('vi-VN', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }
}

// Initialize when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    // Load initial notifications
    updateNotificationBadge();
    loadNotifications();
    
    // Add event listener for notification dropdown opening
    const notificationDropdown = document.getElementById('notificationDropdown');
    if (notificationDropdown) {
        notificationDropdown.addEventListener('click', function() {
            // Refresh notifications when dropdown is opened
            setTimeout(() => {
                loadNotifications();
            }, 100);
        });
    }
});

// Load notifications from server
function loadNotifications() {
    fetch('/Home/GetNotifications')
        .then(response => response.json())
        .then(data => {
            if (data.success && data.notifications) {
                const notificationList = document.getElementById('notificationList');
                notificationList.innerHTML = '';
                
                if (data.notifications.length === 0) {
                    notificationList.innerHTML = '<li><span class="dropdown-item-text text-muted">Không có thông báo mới</span></li>';
                    return;
                }
                
                // Sort notifications by date (oldest first so insertBefore puts newest at top)
                const sortedNotifications = data.notifications.sort((a, b) => {
                    return new Date(a.ngayTao) - new Date(b.ngayTao);
                });
                
                sortedNotifications.forEach(notification => {
                    addToNotificationDropdown(notification);
                });
                
                // Update badge count
                updateNotificationBadge();
            }
        })
        .catch(error => console.error('Error loading notifications:', error));
}

// Mark all notifications as read
function markAllAsRead() {
    fetch('/Home/MarkAllNotificationsAsRead', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
        }
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            updateNotificationBadge();
            // Remove unread indicators from all notification items
            const notificationItems = document.querySelectorAll('.notification-item');
            notificationItems.forEach(item => {
                item.classList.remove('unread-notification');
                const badge = item.querySelector('.badge');
                if (badge) {
                    badge.remove();
                }
            });
            
            // Show success feedback
            toastr.success('Đã đánh dấu tất cả thông báo là đã đọc', 'Thành công');
        }
    })
    .catch(error => console.error('Error marking all notifications as read:', error));
}

// View all notifications (redirect to notifications page)
function viewAllNotifications() {
    window.location.href = '/Home/Notifications';
} 