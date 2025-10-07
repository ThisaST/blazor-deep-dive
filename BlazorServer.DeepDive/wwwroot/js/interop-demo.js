// JavaScript Interop Demo Module
// This module demonstrates various JavaScript interop patterns with Blazor

export class InteropDemo {
    
    // Simple greeting function
    static showGreeting(name) {
        alert(`Hello ${name} from JavaScript! 👋`);
        return `Greeted: ${name}`;
    }

    // Console logging with timestamp
    static logToConsole(message, level = 'info') {
        const timestamp = new Date().toISOString();
        console[level](`[${timestamp}] Blazor says: ${message}`);
        return { logged: true, timestamp, level };
    }

    // DOM manipulation
    static highlightElement(selector, color = 'yellow') {
        const element = document.querySelector(selector);
        if (element) {
            const originalColor = element.style.backgroundColor;
            element.style.backgroundColor = color;
            element.style.transition = 'background-color 0.3s';
            
            setTimeout(() => {
                element.style.backgroundColor = originalColor;
            }, 1000);
            
            return { success: true, selector };
        }
        return { success: false, selector };
    }

    // Get browser information
    static getBrowserInfo() {
        return {
            userAgent: navigator.userAgent,
            platform: navigator.platform,
            language: navigator.language,
            cookiesEnabled: navigator.cookieEnabled,
            onLine: navigator.onLine,
            screenWidth: screen.width,
            screenHeight: screen.height,
            windowWidth: window.innerWidth,
            windowHeight: window.innerHeight,
            timestamp: new Date().toISOString()
        };
    }

    // Perform calculation (to measure perf)
    static performCalculation(iterations) {
        const start = performance.now();
        let result = 0;
        
        for (let i = 0; i < iterations; i++) {
            result += Math.sqrt(i) * Math.sin(i);
        }
        
        const end = performance.now();
        const duration = end - start;
        
        return {
            result: result.toFixed(2),
            iterations,
            duration: duration.toFixed(3),
            iterationsPerMs: (iterations / duration).toFixed(2)
        };
    }

    // Local storage operations
    static setLocalStorage(key, value) {
        try {
            localStorage.setItem(key, JSON.stringify(value));
            return { success: true, key, stored: value };
        } catch (e) {
            return { success: false, error: e.message };
        }
    }

    static getLocalStorage(key) {
        try {
            const value = localStorage.getItem(key);
            return { success: true, key, value: value ? JSON.parse(value) : null };
        } catch (e) {
            return { success: false, error: e.message };
        }
    }

    // Show custom notification
    static showNotification(title, message, duration = 3000) {
        if (!("Notification" in window)) {
            return { success: false, error: "Notifications not supported" };
        }

        if (Notification.permission === "granted") {
            new Notification(title, { body: message });
            return { success: true, permission: "granted" };
        } else if (Notification.permission !== "denied") {
            Notification.requestPermission().then(permission => {
                if (permission === "granted") {
                    new Notification(title, { body: message });
                }
            });
            return { success: true, permission: "requested" };
        }
        
        return { success: false, permission: "denied" };
    }

    // Fetch data from API
    static async fetchData(url) {
        try {
            const response = await fetch(url);
            const data = await response.json();
            return { success: true, data, status: response.status };
        } catch (e) {
            return { success: false, error: e.message };
        }
    }

    // Call back to .NET (requires DotNet reference)
    static async callDotNetMethod(dotnetHelper, methodName, ...args) {
        try {
            const result = await dotnetHelper.invokeMethodAsync(methodName, ...args);
            return { success: true, result };
        } catch (e) {
            return { success: false, error: e.message };
        }
    }

    // Animate an element
    static animateElement(selector, animation) {
        const element = document.querySelector(selector);
        if (!element) {
            return { success: false, error: "Element not found" };
        }

        element.style.animation = animation;
        
        return new Promise((resolve) => {
            element.addEventListener('animationend', () => {
                element.style.animation = '';
                resolve({ success: true, selector, animation });
            }, { once: true });
        });
    }

    // Measure DOM performance
    static measureDOMPerformance(iterations) {
        const start = performance.now();
        const container = document.createElement('div');
        
        for (let i = 0; i < iterations; i++) {
            const el = document.createElement('div');
            el.textContent = `Item ${i}`;
            container.appendChild(el);
        }
        
        const createTime = performance.now() - start;
        
        // Cleanup
        container.remove();
        
        return {
            iterations,
            createTime: createTime.toFixed(3),
            avgPerElement: (createTime / iterations).toFixed(4)
        };
    }

    // Register callback for events
    static registerCallback(eventName, dotnetHelper, methodName) {
        const handler = (event) => {
            dotnetHelper.invokeMethodAsync(methodName, {
                type: event.type,
                timestamp: new Date().toISOString(),
                data: event.data || null
            });
        };

        window.addEventListener(eventName, handler);
        
        return {
            success: true,
            eventName,
            message: `Callback registered for ${eventName}`
        };
    }

    // Get performance metrics
    static getPerformanceMetrics() {
        if (!performance || !performance.timing) {
            return { success: false, error: "Performance API not available" };
        }

        const timing = performance.timing;
        const navigation = performance.navigation;

        return {
            success: true,
            dns: timing.domainLookupEnd - timing.domainLookupStart,
            tcp: timing.connectEnd - timing.connectStart,
            request: timing.responseStart - timing.requestStart,
            response: timing.responseEnd - timing.responseStart,
            domProcessing: timing.domComplete - timing.domLoading,
            loadComplete: timing.loadEventEnd - timing.navigationStart,
            navigationType: navigation.type,
            redirectCount: navigation.redirectCount
        };
    }
}

// Export for global access
window.InteropDemo = InteropDemo;

