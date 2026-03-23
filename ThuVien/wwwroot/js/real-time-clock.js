// Real-time clock functionality
class RealTimeClock {
    constructor() {
        this.init();
    }

    init() {
        // Update time every second
        setInterval(() => {
            this.updateTime();
        }, 1000);
        
        // Initial update
        this.updateTime();
    }

    updateTime() {
        const timeElement = document.getElementById('currentTime');
        if (timeElement) {
            const now = new Date();
            const hours = now.getHours().toString().padStart(2, '0');
            const minutes = now.getMinutes().toString().padStart(2, '0');
            const seconds = now.getSeconds().toString().padStart(2, '0');
            
            // Format: dd/MM/yyyy HH:mm:ss
            const formattedDate = now.toLocaleDateString('vi-VN');
            timeElement.textContent = `${formattedDate} ${hours}:${minutes}:${seconds}`;
        }
    }
}

// Initialize when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    new RealTimeClock();
});

// Export for use in other scripts
window.RealTimeClock = RealTimeClock; 