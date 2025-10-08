/**
 * WASM Performance Monitoring JavaScript Module
 * Provides browser-specific performance APIs for Blazor WASM components
 */

window.wasmPerformance = {
    
    /**
     * Gets detailed memory information from browser APIs
     * Returns [wasmHeap, dotnetHeap, totalUsed] in bytes
     */
    getMemoryInfo: function() {
        try {
            // Check if performance.memory is available (Chrome/Edge)
            if (performance.memory) {
                return [
                    performance.memory.usedJSHeapSize || 0,     // WASM/JS Heap
                    performance.memory.totalJSHeapSize || 0,    // Total allocated
                    performance.memory.usedJSHeapSize || 0      // Currently used
                ];
            }
            
            // Fallback for browsers without performance.memory
            // Estimate based on WASM runtime
            const wasmMemory = this.getWasmMemoryInfo();
            return [
                wasmMemory,
                wasmMemory * 1.5, // Estimated total
                wasmMemory
            ];
        } catch (error) {
            console.warn('Memory API not available:', error);
            return [0, 0, 0];
        }
    },

    /**
     * Gets WASM-specific memory information
     */
    getWasmMemoryInfo: function() {
        try {
            // Check if WebAssembly memory is accessible
            if (typeof Module !== 'undefined' && Module.HEAP8) {
                return Module.HEAP8.length;
            }
            
            // Alternative: Try to access through global WASM instances
            const wasmInstances = this.findWasmInstances();
            if (wasmInstances.length > 0) {
                let totalMemory = 0;
                wasmInstances.forEach(instance => {
                    if (instance.exports && instance.exports.memory) {
                        totalMemory += instance.exports.memory.buffer.byteLength;
                    }
                });
                return totalMemory;
            }
            
            return 0;
        } catch (error) {
            console.warn('WASM memory info not accessible:', error);
            return 0;
        }
    },

    /**
     * Finds active WebAssembly instances
     */
    findWasmInstances: function() {
        const instances = [];
        
        // Check common global WASM variables
        const wasmGlobals = ['Module', 'wasmModule', 'dotnetWasm'];
        
        wasmGlobals.forEach(globalName => {
            if (typeof window[globalName] !== 'undefined') {
                instances.push(window[globalName]);
            }
        });
        
        return instances;
    },

    /**
     * Gets browser performance timing information
     */
    getPerformanceTimings: function() {
        try {
            const perfTiming = performance.timing;
            const navigation = performance.getEntriesByType('navigation')[0];
            
            return {
                domContentLoaded: perfTiming.domContentLoadedEventEnd - perfTiming.navigationStart,
                loadComplete: perfTiming.loadEventEnd - perfTiming.navigationStart,
                domInteractive: perfTiming.domInteractive - perfTiming.navigationStart,
                firstPaint: navigation ? navigation.loadEventEnd : 0,
                wasmCompileTime: this.getWasmCompileTime(),
                wasmInstantiateTime: this.getWasmInstantiateTime()
            };
        } catch (error) {
            console.warn('Performance timing not available:', error);
            return {
                domContentLoaded: 0,
                loadComplete: 0,
                domInteractive: 0,
                firstPaint: 0,
                wasmCompileTime: 0,
                wasmInstantiateTime: 0
            };
        }
    },

    /**
     * Estimates WASM compilation time
     */
    getWasmCompileTime: function() {
        try {
            const wasmEntries = performance.getEntriesByType('resource')
                .filter(entry => entry.name.includes('.wasm'));
            
            if (wasmEntries.length > 0) {
                return wasmEntries[0].duration;
            }
            
            return 0;
        } catch (error) {
            return 0;
        }
    },

    /**
     * Estimates WASM instantiation time  
     */
    getWasmInstantiateTime: function() {
        try {
            // Look for Blazor-specific timing marks
            const marks = performance.getEntriesByType('mark');
            const blazorMarks = marks.filter(mark => 
                mark.name.includes('blazor') || mark.name.includes('wasm')
            );
            
            if (blazorMarks.length >= 2) {
                return blazorMarks[blazorMarks.length - 1].startTime - blazorMarks[0].startTime;
            }
            
            return 0;
        } catch (error) {
            return 0;
        }
    },

    /**
     * Measures JavaScript interop performance
     */
    measureInteropLatency: function() {
        const start = performance.now();
        // Simple operation to measure call overhead
        const result = Math.random() * 1000;
        const end = performance.now();
        
        return {
            latency: end - start,
            result: result
        };
    },

    /**
     * Test method for interop benchmarking
     */
    testMethod: function(value) {
        // Perform a simple calculation to simulate work
        let result = 0;
        for (let i = 0; i < value * 10; i++) {
            result += Math.sqrt(i);
        }
        return result;
    },

    /**
     * Performs a memory allocation test
     */
    memoryStressTest: function(size = 1024) {
        try {
            const arrays = [];
            const iterations = 1000;
            
            const start = performance.now();
            
            for (let i = 0; i < iterations; i++) {
                arrays.push(new Uint8Array(size));
                
                // Occasionally clean up to test GC
                if (i % 100 === 0 && arrays.length > 50) {
                    arrays.splice(0, 50);
                }
            }
            
            const end = performance.now();
            
            // Force cleanup
            arrays.length = 0;
            
            return {
                duration: end - start,
                iterations: iterations,
                avgPerAllocation: (end - start) / iterations
            };
        } catch (error) {
            console.error('Memory stress test failed:', error);
            return {
                duration: -1,
                iterations: 0,
                avgPerAllocation: -1
            };
        }
    },

    /**
     * Monitors frame rate (FPS)
     */
    monitorFrameRate: function(callback, duration = 5000) {
        let frameCount = 0;
        let startTime = performance.now();
        let lastFrameTime = startTime;
        
        const monitor = () => {
            const currentTime = performance.now();
            frameCount++;
            
            if (currentTime - startTime >= duration) {
                const fps = Math.round(frameCount / (duration / 1000));
                callback(fps);
                return;
            }
            
            requestAnimationFrame(monitor);
        };
        
        requestAnimationFrame(monitor);
    },

    /**
     * Gets detailed browser information
     */
    getBrowserInfo: function() {
        return {
            userAgent: navigator.userAgent,
            platform: navigator.platform,
            language: navigator.language,
            hardwareConcurrency: navigator.hardwareConcurrency || 1,
            deviceMemory: navigator.deviceMemory || 'unknown',
            connection: navigator.connection ? {
                effectiveType: navigator.connection.effectiveType,
                downlink: navigator.connection.downlink,
                rtt: navigator.connection.rtt
            } : null,
            webAssemblySupported: typeof WebAssembly !== 'undefined',
            webAssemblyStreamingSupported: typeof WebAssembly.instantiateStreaming !== 'undefined'
        };
    },

    /**
     * Benchmarks DOM manipulation performance
     */
    domBenchmark: function(iterations = 1000) {
        const container = document.createElement('div');
        document.body.appendChild(container);
        
        const start = performance.now();
        
        for (let i = 0; i < iterations; i++) {
            const element = document.createElement('div');
            element.textContent = `Element ${i}`;
            element.style.background = `hsl(${i % 360}, 50%, 50%)`;
            container.appendChild(element);
        }
        
        const middle = performance.now();
        
        // Clean up
        container.remove();
        
        const end = performance.now();
        
        return {
            createAndAppend: middle - start,
            cleanup: end - middle,
            total: end - start,
            avgPerElement: (end - start) / iterations
        };
    },

    /**
     * Measures paint and layout performance
     */
    measureRenderPerformance: function() {
        return new Promise((resolve) => {
            const observer = new PerformanceObserver((list) => {
                const entries = list.getEntries();
                const paintEntries = entries.filter(entry => 
                    entry.entryType === 'paint' || entry.entryType === 'measure'
                );
                
                observer.disconnect();
                resolve(paintEntries);
            });
            
            observer.observe({ entryTypes: ['paint', 'measure'] });
            
            // Trigger a re-paint by modifying DOM
            const testElement = document.createElement('div');
            testElement.style.cssText = 'position:absolute;top:-1000px;width:100px;height:100px;background:red;';
            document.body.appendChild(testElement);
            
            setTimeout(() => {
                testElement.remove();
                setTimeout(() => resolve([]), 100); // Fallback timeout
            }, 50);
        });
    },

    /**
     * Initializes performance monitoring
     */
    initialize: function() {
        console.log('🚀 WASM Performance Monitor initialized');
        console.log('Browser capabilities:', this.getBrowserInfo());
        
        // Set up performance marks for tracking
        if (typeof performance.mark === 'function') {
            performance.mark('wasm-performance-init');
        }
        
        return true;
    }
};

// Initialize when script loads
document.addEventListener('DOMContentLoaded', function() {
    window.wasmPerformance.initialize();
});

// Also initialize immediately if DOM is already loaded
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        window.wasmPerformance.initialize();
    });
} else {
    window.wasmPerformance.initialize();
}
