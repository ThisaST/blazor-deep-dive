# Blazor Technical Deep Dive - Internal Mechanisms

## 🔬 This Document

This document explains the **actual internal workings** of Blazor - the things you won't find in typical tutorials. We reference real .NET source code and explain the algorithms and data structures that make Blazor work.

---

## 1. Component Rendering Pipeline

### 1.1 The Rendering Process (End-to-End)

```
User Action (e.g., button click)
    ↓
Event Handler Invoked
    ↓
StateHasChanged() called (implicitly or explicitly)
    ↓
Renderer.AddToRenderQueue(componentId)
    ↓
[Render batching - waits for current execution context to complete]
    ↓
Renderer.ProcessRenderQueue()
    ↓
Component.BuildRenderTree(RenderTreeBuilder)
    ↓
RenderTreeBuilder produces sequence of frames
    ↓
Renderer.ComputeDiff(oldTree, newTree)
    ↓
Generate RenderBatch with edit operations
    ↓
[Platform-specific divergence]
    ├─ Server: Serialize RenderBatch → Send via SignalR → Client applies edits
    └─ WASM: Directly apply edits to DOM
```

### 1.2 RenderTreeBuilder Internals

When you write Razor markup:
```razor
<div class="container">
    <h1>@Title</h1>
    <button @onclick="HandleClick">Click me</button>
</div>
```

The Razor compiler generates C# code that looks like this:
```csharp
protected override void BuildRenderTree(RenderTreeBuilder builder)
{
    builder.OpenElement(0, "div");
    builder.AddAttribute(1, "class", "container");
    
    builder.OpenElement(2, "h1");
    builder.AddContent(3, Title);
    builder.CloseElement();
    
    builder.OpenElement(4, "button");
    builder.AddAttribute(5, "onclick", EventCallback.Factory.Create(this, HandleClick));
    builder.AddContent(6, "Click me");
    builder.CloseElement();
    
    builder.CloseElement();
}
```

**Key Points:**
- **Sequence numbers** (0, 1, 2, 3...) must be compile-time constants
- They're used for efficient diffing between renders
- Missing or duplicate sequence numbers break the diff algorithm
- The sequence doesn't need to be contiguous, just increasing within a scope

### 1.3 RenderTree Frame Structure

Internally, the render tree is an array of `RenderTreeFrame` structs:

```csharp
internal struct RenderTreeFrame
{
    public RenderTreeFrameType FrameType; // Element, Text, Component, Attribute, etc.
    public int Sequence;
    public string ElementName;           // For Element frames
    public string AttributeName;         // For Attribute frames
    public object AttributeValue;
    public int ComponentId;              // For Component frames
    public int EventHandlerId;           // For event attributes
    // ... more fields
}
```

**Frame Types:**
- `Element`: Opening tag (e.g., `<div>`)
- `Text`: Text content
- `Attribute`: Element attribute
- `Component`: Child component
- `Region`: Logical grouping
- `ElementReferenceCapture`: @ref directive
- `ComponentReferenceCapture`: @ref on component
- `Markup`: Raw HTML
- `NamedEvent`: Named event handler

Example frame array for `<div class="foo">Hello</div>`:
```
[0] Element { ElementName: "div", Sequence: 0 }
[1] Attribute { AttributeName: "class", AttributeValue: "foo", Sequence: 1 }
[2] Text { TextContent: "Hello", Sequence: 2 }
```

### 1.4 The Diff Algorithm

Blazor uses a variant of the **Myers' diff algorithm**, optimized for tree structures.

**Basic principle:**
1. Walk both trees (old and new) in parallel
2. At each position, compare frames by:
   - Sequence number
   - Frame type
   - Element name (for elements)
   - Component type (for components)

3. Generate minimal set of edit operations:
   - `PrependFrame`: Insert new frame
   - `RemoveFrame`: Remove frame
   - `SetAttribute`: Update attribute value
   - `RemoveAttribute`: Remove attribute
   - `UpdateText`: Change text content
   - `StepIn` / `StepOut`: Navigate tree structure
   - `UpdateMarkup`: Replace inner HTML
   - `PermutationListEntry`: Reorder with @key

**Why sequence numbers matter:**
```csharp
// ❌ BAD - sequence number inside condition
if (showMessage)
{
    <p>Message</p>  // sequence: 1
}
<button>Click</button>  // sequence: 1 when showMessage is false, 2 when true

// ✅ GOOD - stable sequence numbers
<p style="display: @(showMessage ? "block" : "none")">Message</p>  // sequence: 1
<button>Click</button>  // always sequence: 2
```

With bad sequencing, Blazor might think `<p>` was removed and `<button>` changed to `<p>`, causing unnecessary DOM operations and lost focus.

### 1.5 RenderBatch Structure

After computing the diff, Blazor creates a `RenderBatch`:

```csharp
internal readonly struct RenderBatch
{
    public ArrayRange<RenderTreeDiff> UpdatedComponents { get; }
    public ArrayRange<int> DisposedComponentIds { get; }
    public ArrayRange<int> DisposedEventHandlerIds { get; }
    public ArrayBuilderSegment<RenderTreeFrame> ReferenceFrames { get; }
    public ArrayBuilderSegment<RenderTreeEdit> Edits { get; }
}

internal readonly struct RenderTreeEdit
{
    public RenderTreeEditType Type { get; }
    public int SiblingIndex { get; }
    public int ReferenceFrameIndex { get; }
    public int MoveToSiblingIndex { get; }
    public int RemovedAttributeName { get; }
}
```

**In Blazor Server**, this entire structure is:
1. Serialized to MessagePack binary format
2. Sent over SignalR
3. Deserialized by `blazor.server.js`
4. Applied to the DOM

**In Blazor WASM**, the WASM renderer:
1. Calls directly into JavaScript via interop
2. Passes edit operations one at a time
3. JavaScript applies each edit to the DOM

---

## 2. Blazor Server: SignalR Circuit Architecture

### 2.1 What is a Circuit?

A **Circuit** is the server-side representation of a single Blazor Server user session.

```csharp
// Simplified internal structure
internal class CircuitHost
{
    private readonly Circuit _circuit;
    private readonly CircuitClientProxy _client;
    private readonly ComponentStateStore _componentStateStore;
    
    public string CircuitId { get; }
    public IReadOnlyList<ComponentDescriptor> Components { get; }
    // ... more members
}
```

**Circuit lifecycle:**
1. User requests page (HTTP GET)
2. Server performs **static prerendering** (SSR)
3. HTML sent to browser with `<script src="_framework/blazor.server.js">`
4. JavaScript initiates SignalR connection
5. SignalR performs **negotiation** (WebSocket, Server-Sent Events, or Long Polling)
6. Circuit created on server
7. Component tree initialized in circuit
8. Circuit enters **interactive mode**

**Key characteristics:**
- One circuit per browser tab/window
- Circuit stored in server memory
- Default timeout: 3 minutes of inactivity
- Circuits can be persisted across reconnections (within timeout)

### 2.2 SignalR Protocol

Blazor Server uses **binary protocol** based on MessagePack for efficiency.

**Message types:**

| Type | Direction | Purpose |
|------|-----------|---------|
| `RenderBatch` | Server → Client | DOM updates |
| `Event` | Client → Server | User interactions |
| `LocationChanged` | Client → Server | Navigation |
| `LocationChanging` | Server → Client | Can cancel navigation |
| `RenderCompleted` | Client → Server | Acknowledge render |
| `BeginInvokeDotNet` | Client → Server | JS calling .NET |
| `EndInvokeJS` | Client → Server | Result from JS interop |
| `ByteArrayBegin/Continue/End` | Both | Streaming large data |
| `Error` | Server → Client | Unhandled exceptions |

**Binary format example** (simplified):

```
RenderBatch message:
[MessageType: 1 byte]
[Batch ID: 4 bytes]
[Updated Component Count: 4 bytes]
  [Component ID: 4 bytes]
  [Edit Count: 4 bytes]
    [Edit Type: 1 byte]
    [Edit Data: variable]
  [Frame Count: 4 bytes]
    [Frame Data: variable]
[Disposed Component IDs: array]
[Disposed Event Handler IDs: array]
```

**Why MessagePack?**
- ~30% smaller than JSON
- Faster serialization/deserialization
- Binary data without base64 encoding
- Native support for .NET types

### 2.3 Connection Lifecycle & Reconnection

```
Initial Connection:
    HTTP Request → HTML Response (with circuit marker)
        ↓
    blazor.server.js loads
        ↓
    SignalR negotiation: POST /_blazor/negotiate
        ↓
    WebSocket connection: ws://server/_blazor?id=...
        ↓
    Circuit created/resumed
        ↓
    Interactive mode active

Disconnection:
    Network drops
        ↓
    blazor.server.js detects connection loss
        ↓
    Shows reconnection UI (default or custom)
        ↓
    Attempts reconnection with exponential backoff
        ↓
    Success: Resume same circuit (if within timeout)
    Failure: Page reload required
```

**Reconnection strategy:**
```javascript
// Simplified from blazor.server.js
const reconnectConfig = {
  maxRetries: 8,
  retryIntervalMilliseconds: [
    0,     // Immediate
    1000,  // 1 second
    2000,  // 2 seconds
    5000,  // 5 seconds
    10000, // 10 seconds
    20000, // 20 seconds
    30000, // 30 seconds
    60000  // 1 minute
  ]
};
```

**Circuit state during reconnection:**
- Server keeps circuit alive (within timeout)
- Queued renders are held
- Component state is preserved
- After reconnection, queued renders are sent

### 2.4 The JavaScript Side: blazor.server.js

Key responsibilities:
1. **Establish SignalR connection**
2. **Apply RenderBatch to DOM**
3. **Capture events and send to server**
4. **Handle reconnection logic**
5. **Manage event delegation**

**Event delegation strategy:**
```javascript
// Blazor doesn't attach listeners to individual elements
// Instead, it uses a single listener at document level
document.addEventListener('click', (e) => {
  const target = findEventTarget(e);
  if (target && target.hasAttribute('data-blazor-event-handler-id')) {
    const handlerId = target.getAttribute('data-blazor-event-handler-id');
    sendEventToServer(handlerId, e);
  }
});
```

Benefits:
- Fewer event listeners = better performance
- Works with dynamically added elements
- Automatic cleanup when elements removed

**Applying RenderBatch:**
```javascript
function applyRenderBatch(batch) {
  batch.updatedComponents.forEach(component => {
    const element = findElementByComponentId(component.componentId);
    component.edits.forEach(edit => {
      switch (edit.type) {
        case EditType.PrependFrame:
          insertFrame(element, edit, batch.frames);
          break;
        case EditType.RemoveFrame:
          removeChild(element, edit.siblingIndex);
          break;
        case EditType.SetAttribute:
          setAttribute(element, edit);
          break;
        // ... more edit types
      }
    });
  });
  
  // Acknowledge to server
  connection.send('RenderCompleted', batch.batchId);
}
```

---

## 3. Blazor WebAssembly: Runtime Architecture

### 3.1 The WebAssembly Runtime (Mono)

Blazor WASM runs on **Mono compiled to WebAssembly**.

**Boot sequence:**

1. **Load blazor.webassembly.js**
   ```javascript
   // Entry point
   Blazor.start();
   ```

2. **Fetch blazor.boot.json**
   ```json
   {
     "mainAssemblyName": "MyApp.dll",
     "entryAssembly": "MyApp",
     "resources": {
       "assembly": {
         "System.Private.CoreLib.dll": "sha256-...",
         "System.Runtime.dll": "sha256-...",
         "MyApp.dll": "sha256-..."
       },
       "runtime": {
         "dotnet.wasm": "sha256-...",
         "dotnet.js": "sha256-..."
       }
     }
   }
   ```

3. **Download resources in parallel**
   - `dotnet.wasm`: The WebAssembly binary (~2-3 MB)
   - `dotnet.js`: JavaScript support code
   - All DLL files needed for startup

4. **Initialize WebAssembly runtime**
   ```javascript
   // Simplified
   const wasmModule = await WebAssembly.instantiate(wasmBinary, imports);
   const exports = wasmModule.instance.exports;
   
   // Initialize Mono runtime
   await exports.mono_wasm_runtime_ready;
   ```

5. **Load .NET assemblies into WASM runtime**
   ```javascript
   // Each DLL is loaded into the runtime
   for (const dll of assemblies) {
     exports.mono_wasm_add_assembly(dll.name, dll.data);
   }
   ```

6. **Invoke Program.Main()**
   ```javascript
   exports.mono_call_static_method(
     "MyApp.Program:Main",
     []
   );
   ```

### 3.2 WASM Memory Model

WebAssembly has a **linear memory model**:

```
┌─────────────────────────────────────┐
│  WebAssembly Linear Memory          │
├─────────────────────────────────────┤
│  0x00000000 - 0x00100000  (1 MB)   │ ← Stack
│  0x00100000 - 0x00200000  (1 MB)   │ ← Static data
│  0x00200000 - 0x10000000  (~254 MB)│ ← Managed heap (.NET objects)
│  ...                                │
│  (grows dynamically up to ~2 GB)    │
└─────────────────────────────────────┘
```

**Key characteristics:**
- Memory is a contiguous array of bytes
- JavaScript and WASM share memory
- .NET GC manages the heap portion
- Memory grows in 64KB pages

**Garbage Collection in WASM:**
- Mono uses **Boehm GC** (conservative, mark-and-sweep)
- GC runs in the main thread (blocks UI)
- Typical pause times: 5-50ms
- Can be triggered manually: `GC.Collect()`

### 3.3 JavaScript Interop in WASM

**Two mechanisms:**

#### 3.3.1 Classic IJSRuntime (via JSON marshalling)

```csharp
// C# code
var result = await JSRuntime.InvokeAsync<int>("add", 5, 3);
```

Under the hood:
1. Arguments serialized to JSON
2. WASM calls JS via `mono_wasm_invoke_js_with_args`
3. JS function invoked
4. Result serialized to JSON
5. WASM deserializes result

```javascript
// Simplified implementation
function mono_wasm_invoke_js_with_args(
  functionIdentifier,
  argsJson
) {
  const func = eval(functionIdentifier); // e.g., window.add
  const args = JSON.parse(argsJson);     // Deserialize
  const result = func(...args);           // Invoke
  return JSON.stringify(result);          // Serialize
}
```

**Performance characteristics:**
- Fast (microseconds for simple calls)
- Overhead from JSON serialization
- No network latency (unlike Server)

#### 3.3.2 JSImport/JSExport (.NET 7+)

More efficient, direct binding:

```csharp
// C# code
[JSImport("globalThis.add")]
internal static partial int Add(int a, int b);
```

```javascript
// JS code
globalThis.add = (a, b) => a + b;
```

Benefits:
- No JSON marshalling
- Direct type conversion
- Better performance

### 3.4 Rendering in WASM

The renderer runs **entirely in the browser**:

```
Component.StateHasChanged()
    ↓
Renderer.AddToRenderQueue() [in WASM]
    ↓
BuildRenderTree() [in WASM]
    ↓
ComputeDiff() [in WASM]
    ↓
Apply edits directly to DOM [via JS interop]
```

**No network roundtrip!**

Each DOM operation:
```csharp
// Simplified from Blazor WASM renderer
JSRuntime.InvokeVoid(
  "Blazor._internal.applyEdit",
  editType,
  elementId,
  editData
);
```

This is much faster than Server mode:
- Server: 15-30ms per render (network latency)
- WASM: 1-5ms per render (direct local calls)

---

## 4. Advanced Rendering Concepts

### 4.1 The @key Directive

When rendering lists, Blazor needs to track which elements correspond to which data items across renders.

**Without @key:**
```razor
@foreach (var item in Items)
{
    <div>@item.Name</div>
}
```

Blazor tracks items **by position**:
```
Render 1: ["Alice", "Bob", "Charlie"]
Render 2: ["Alice", "Diana", "Bob", "Charlie"]

Blazor thinks:
- Position 0: "Alice" → "Alice" (unchanged)
- Position 1: "Bob" → "Diana" (UPDATE)
- Position 2: "Charlie" → "Bob" (UPDATE)
- Position 3: (new) → "Charlie" (ADD)
```

Result: 3 DOM operations (2 updates + 1 add)

**With @key:**
```razor
@foreach (var item in Items)
{
    <div @key="item.Id">@item.Name</div>
}
```

Blazor tracks items **by key**:
```
Render 1: [Alice:1, Bob:2, Charlie:3]
Render 2: [Alice:1, Diana:4, Bob:2, Charlie:3]

Blazor thinks:
- Alice (key 1): unchanged
- Diana (key 4): new (ADD)
- Bob (key 2): moved (MOVE)
- Charlie (key 3): moved (MOVE)
```

Result: 1 DOM operation (1 add + 2 moves)

**When to use @key:**
- Dynamic lists that can reorder
- To preserve component state
- To preserve element state (focus, scroll position)

**When NOT to use @key:**
- Simple, read-only lists
- Lists that only append
- When the overhead of key tracking exceeds benefits

### 4.2 ShouldRender() Optimization

By default, components re-render when:
- Their parameters change
- `StateHasChanged()` is called

You can override `ShouldRender()` to skip unnecessary renders:

```csharp
protected override bool ShouldRender()
{
    // Only render if data actually changed
    return _dataHasChanged;
}
```

**Use cases:**
- High-frequency updates (e.g., mouse tracking)
- Components with expensive rendering
- Real-time data feeds

**Be careful:**
- Must manually call `StateHasChanged()` when you want to render
- Easy to create bugs where UI doesn't update

### 4.3 Virtualization

For large lists (1000+ items), rendering everything is slow and wastes memory.

**Virtualization** renders only visible items:

```razor
<Virtualize Items="@AllItems" Context="item">
    <div>@item.Name</div>
</Virtualize>
```

How it works:
1. Measure viewport height
2. Calculate visible item indices
3. Render only those items + buffer
4. As user scrolls, render new items and discard old ones

```
All items: [0, 1, 2, 3, ..., 999]
Visible:   [10, 11, 12, 13, 14, 15]
Rendered:  [8, 9, 10, 11, 12, 13, 14, 15, 16, 17] (with buffer)
```

**Internal mechanism:**
```csharp
// Simplified
class Virtualize<T>
{
    private int _firstVisibleIndex;
    private int _lastVisibleIndex;
    
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "style", $"height: {TotalHeight}px");
        
        // Spacer before visible items
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "style", $"height: {SpacerBeforeHeight}px");
        builder.CloseElement();
        
        // Render visible items
        for (int i = _firstVisibleIndex; i <= _lastVisibleIndex; i++)
        {
            builder.OpenElement(4 + i, "div");
            builder.AddContent(5 + i, ItemTemplate(Items[i]));
            builder.CloseElement();
        }
        
        // Spacer after visible items
        builder.OpenElement(1000, "div");
        builder.AddAttribute(1001, "style", $"height: {SpacerAfterHeight}px");
        builder.CloseElement();
        
        builder.CloseElement();
    }
}
```

---

## 5. Prerendering & Enhanced Navigation

### 5.1 Prerendering (Static SSR)

When a Blazor Server page loads, it goes through **two renders**:

**First render: Prerender (Static SSR)**
- Happens on the server
- No interactivity
- Produces static HTML
- `OnInitialized` is called
- **No SignalR circuit yet**

**Second render: Interactive**
- SignalR circuit established
- Component re-initialized
- `OnInitialized` called **again**
- Full interactivity

**Why two renders?**
- Fast initial content display
- SEO-friendly
- Progressive enhancement

**Detecting prerender:**
```csharp
protected override void OnInitialized()
{
    if (HttpContext?.Response?.HasStarted == false)
    {
        // Prerendering
    }
    else
    {
        // Interactive
    }
}
```

**Handling prerender properly:**
```csharp
protected override async Task OnInitializedAsync()
{
    // This runs TWICE - prerender + interactive
    // Don't do expensive operations here unless necessary
    
    // Option 1: Skip during prerender
    if (HttpContext?.Response?.HasStarted == false)
        return;
    
    // Option 2: Do expensive operation once, persist state
    _data = await LoadDataAsync();
    await PersistentComponentState.PersistAsync("key", _data);
}
```

### 5.2 Persistent Component State

Avoid duplicate data loading:

```csharp
[Inject] private PersistentComponentState ComponentState { get; set; }

protected override async Task OnInitializedAsync()
{
    // Try to restore persisted state
    if (ComponentState.TryTakeFromJson<Data>("mydata", out var restored))
    {
        _data = restored;
    }
    else
    {
        // Load data (prerender phase)
        _data = await LoadDataAsync();
        
        // Persist for interactive phase
        ComponentState.RegisterOnPersisting(() =>
        {
            ComponentState.PersistAsJson("mydata", _data);
            return Task.CompletedTask;
        });
    }
}
```

**How it works:**
- During prerender, data is stored in a hidden field:
  ```html
  <input type="hidden" id="blazor-persistent-state" 
         value='{"mydata": {...}}' />
  ```
- During interactive render, data is read from the hidden field
- Field is then removed

---

## 6. Performance Optimization Strategies

### 6.1 Reducing Render Frequency

**Problem:** Component renders too often

**Solutions:**
1. Use `ShouldRender()` to skip renders
2. Use `EventCallback` instead of `Action` (properly tracked)
3. Avoid capturing parent component state in child parameters
4. Use `[Parameter] public EventCallback<T>` instead of `Action<T>`

### 6.2 Reducing Render Complexity

**Problem:** Each render is slow

**Solutions:**
1. Split large components into smaller ones
2. Use `@key` to prevent unnecessary diffing
3. Use virtualization for large lists
4. Avoid complex expressions in templates
5. Cache computed values

### 6.3 Optimizing JavaScript Interop

**Blazor Server:**
- Batch multiple JS calls into one
- Use streaming for large data
- Cache `IJSObjectReference` instances
- Avoid frequent small calls

**Blazor WASM:**
- Use JSImport/JSExport for hot paths
- Still avoid unnecessary calls
- Use `JSInProcessRuntime` for synchronous calls (WASM only)

### 6.4 Optimizing Initial Load

**Blazor Server:**
- Already optimized (small initial download)
- Enable response compression
- Use CDN for static assets

**Blazor WASM:**
- Enable AOT compilation (ahead-of-time)
- Use trimming to remove unused code
- Enable Brotli compression
- Implement lazy loading
- Use PWA caching

**AOT Compilation:**
```xml
<PropertyGroup>
  <RunAOTCompilation>true</RunAOTCompilation>
</PropertyGroup>
```

Benefits:
- 50-80% size reduction
- Faster runtime performance
- Longer build times

---

## 7. Security Considerations

### 7.1 Blazor Server Security

**Circuit hijacking prevention:**
- Circuits are tied to the original HTTP request
- Circuit IDs are cryptographically secure random GUIDs
- Anti-forgery tokens protect against CSRF

**State tampering prevention:**
- All state is on the server
- Client can't modify server-side state
- Validate all user input

**Denial of service prevention:**
- Circuit timeout prevents abandoned circuits
- Rate limiting on events
- Memory limits per circuit

### 7.2 Blazor WASM Security

**Code visibility:**
- ⚠️ All C# code is visible to users (via DLLs)
- ⚠️ Can be decompiled easily
- Never put secrets in WASM code

**API security:**
- Use proper authentication (JWT, cookies)
- Validate everything server-side
- CORS configuration

**Content Security Policy:**
```html
<meta http-equiv="Content-Security-Policy" 
      content="default-src 'self'; 
               script-src 'self' 'wasm-unsafe-eval'; 
               style-src 'self' 'unsafe-inline';">
```

---

## 8. References to Actual .NET Source Code

All of these concepts are implemented in the actual .NET source code:

- **ComponentBase**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/ComponentBase.cs
- **RenderTreeBuilder**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/RenderTreeBuilder.cs
- **Renderer**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/Renderer.cs
- **CircuitHost**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Server/src/Circuits/CircuitHost.cs
- **blazor.server.js**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Boot.Server.ts
- **blazor.webassembly.js**: https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Boot.WebAssembly.ts

Our demos will reference and explain the actual implementation from these files.

---

## 9. Future Blazor Features

### 9.1 Streaming Rendering (.NET 8+)

Progressive HTML streaming:
```razor
@attribute [StreamRendering]

<h1>Instant Header</h1>

<Suspense>
    <Content>
        @* Streamed after async data loads *@
        <WeatherData />
    </Content>
    <Fallback>
        <p>Loading weather...</p>
    </Fallback>
</Suspense>
```

### 9.2 Auto Render Mode (.NET 8+)

Automatically choose between Server and WASM:
```razor
@rendermode RenderMode.InteractiveAuto
```

Starts with Server (fast load), downloads WASM in background, switches to WASM for better performance.

### 9.3 WebAssembly Multi-threading

Future Mono WASM will support threads:
- Parallel rendering
- Background tasks without blocking UI
- Shared memory between threads

---

This technical deep dive provides the foundation for understanding what we'll build in our demo application. Each demo will illustrate these concepts with working code and visualizations.

