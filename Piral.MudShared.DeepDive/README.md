# Piral + Blazor + MudBlazor — One Shared `MudPopoverProvider`

A worked example of hosting **Blazor pilets inside a React Piral shell** so that
every Blazor microfrontend shares **one** Blazor runtime and **one**
`MudPopoverProvider`.

This sits alongside the rest of the Blazor Deep Dive: instead of "how to use a
popover", it explains **why** a single provider is even possible across
independently-deployed pilets, and **what wiring** makes it happen.

---

## 🎯 The problem

You have:

- a **React shell** built with [Piral](https://piral.io),
- several **Blazor (WebAssembly) pilets**, each using **MudBlazor** components.

MudBlazor renders every overlay — `MudMenu`, `MudSelect`, `MudTooltip`,
`MudAutocomplete`, `MudDatePicker`, `MudDialog`, snackbars and raw `MudPopover` —
by *teleporting* the overlay's markup out of your component and into a provider:

```razor
<MudPopoverProvider />   @* the overlay layer every popover renders into *@
```

If each pilet renders its **own** `MudPopoverProvider`, you get:

- ❌ multiple overlay containers in the DOM (`#mud-popover-container` × N),
- ❌ competing z-index stacks → popovers from pilet A hidden behind pilet B,
- ❌ duplicated MudBlazor popover JS + multiple resize/scroll observers,
- ❌ MudBlazor's own `ThrowOnDuplicateProvider` guard firing.

The goal: render the provider **exactly once**, and have every pilet's popovers
land in it.

---

## 🔑 The one idea that makes it work

> **One Blazor runtime ⇒ one root DI container ⇒ one popover service ⇒ one provider.**

MudBlazor's popover is not "global" by magic. A `MudPopover` asks the DI
container for the popover service (`IPopoverService`), and that service drives
whichever `MudPopoverProvider` was rendered against the *same* container.

So the entire trick reduces to two guarantees:

1. **Boot Blazor once.** All Blazor pilets must attach to a *single* Blazor
   WebAssembly runtime, which means a single root service provider.
2. **Register + render once.** Call `AddMudServices()` one time, and render
   `<MudPopoverProvider />` one time, both in a **host** pilet that every other
   pilet shares.

Piral.Blazor gives us #1 (it boots the runtime a single time and attaches later
pilets to it). This example gives us #2.

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│  React shell  (app-shell, the Piral instance "mud-shared-shell")      │
│                                                                       │
│   createInstance({ plugins: [ createBlazorApi({ lazy:false }) ] })    │
│        │                                                              │
│        ▼  boots ONE Blazor WebAssembly runtime  ───────────────┐      │
│   Layout:                                                      │      │
│     <ExtensionSlot name="mud-providers" />   ◄── rendered ONCE │      │
│     <main>{routed pilet page}</main>                          │      │
└───────────────────────────────────────────────────────────────┼──────┘
                                                                 │
            ┌────────────────────────────────────────────────────┘
            ▼   single Blazor runtime  ==  single root DI container
┌───────────────────────────────────────────────────────────────────────┐
│  blazor-host pilet  (the bootstrapper)                                  │
│    • Module.ConfigureServices → AddMudServices()        (ONCE)          │
│    • [PiralExtension("mud-providers")] MudProviders.razor:              │
│         <MudThemeProvider/> <MudPopoverProvider/>                       │
│         <MudDialogProvider/> <MudSnackbarProvider/>     (ONCE)          │
│    • declares MudBlazor as a <BlazorSharedLibrary>                      │
└───────────────────────────────────────────────────────────────────────┘
            ▲                                   ▲
            │ resolves the SAME IPopoverService │
            │                                   │
┌───────────┴───────────────┐      ┌────────────┴──────────────┐
│  pilet-catalog (page /catalog)   │  pilet-checkout (page /checkout)
│   MudMenu / MudSelect / MudTooltip│   MudDatePicker / MudAutocomplete
│   → popovers land in the shared   │   + manual MudPopover
│     provider above                │   → land in the same provider
└───────────────────────────────────┘      └──────────────────────────┘
```

### Who renders the provider, and who doesn't

| Project          | Boots runtime | `AddMudServices()` | Renders providers | Uses popovers |
| ---------------- | :-----------: | :----------------: | :---------------: | :-----------: |
| `app-shell`      | starts Blazor |         —          | mounts the slot   |       —       |
| `blazor-host`    |   attaches    |     ✅ **once**     |    ✅ **once**     |   (cart badge)|
| `pilet-catalog`  |   attaches    |         ❌          |         ❌         |      ✅        |
| `pilet-checkout` |   attaches    |         ❌          |         ❌         |      ✅        |

The two ❌ columns are the whole discipline: satellites never re-register
services and never render a second provider.

---

## 📁 Files in this example

```
Piral.MudShared.DeepDive/
├── app-shell/                       # React Piral shell
│   ├── package.json                 # depends on piral + piral-blazor
│   ├── tsconfig.json
│   └── src/
│       ├── index.html               # loads MudBlazor.min.css ONCE
│       └── index.tsx                # boots Blazor once; mounts provider slot once
├── blazor-host/                     # shared bootstrapper pilet
│   ├── BlazorHost.csproj            # MudBlazor as <BlazorSharedLibrary>
│   ├── Module.cs                    # AddMudServices() — once
│   └── Shell/
│       ├── MudProviders.razor       # the single MudPopoverProvider et al.
│       └── CartBadge.razor          # React <-> Blazor interop demo
├── pilet-catalog/                   # satellite pilet A
│   ├── PiletCatalog.csproj
│   └── Pages/CatalogPage.razor      # MudMenu / MudSelect / MudTooltip
└── pilet-checkout/                  # satellite pilet B
    ├── PiletCheckout.csproj
    └── Pages/CheckoutPage.razor     # date picker / autocomplete / manual popover
```

---

## 🚦 Step-by-step setup

### 1. Scaffold the React shell (the Piral instance)

```bash
npm init piral-instance --registry https://registry.npmjs.org/
# choose the webpack5 bundler when prompted
npm install piral-blazor
```

Then boot Blazor **once** and mount the provider slot **once**
(`app-shell/src/index.tsx`):

```tsx
const instance = createInstance({
  plugins: [...createStandardApi(), createBlazorApi({ lazy: false })],
  requestPilets: () =>
    fetch('https://feed.piral.cloud/api/v1/pilet/mud-shared')
      .then((r) => r.json())
      .then((r) => r.items),
});

SetComponent('Layout', ({ children }) => (
  <div className="app">
    <ExtensionSlot name="mud-providers" /> {/* rendered exactly once */}
    <main>{children}</main>
  </div>
));
```

> **Why `lazy: false`?** With lazy loading, Piral tears the Blazor runtime down
> when no Blazor page is visible. That would also destroy the shared provider
> layer and re-create it on the next visit — defeating "one provider for the
> lifetime of the app". Keeping it eager pins the runtime (and the provider).

### 2. Build the host pilet — register and render the providers once

`blazor-host/Module.cs`:

```csharp
public static void ConfigureServices(IServiceCollection services) =>
    services.AddMudServices(c => c.PopoverOptions.ThrowOnDuplicateProvider = true);
```

`blazor-host/Shell/MudProviders.razor`:

```razor
@attribute [PiralExtension("mud-providers")]

<MudThemeProvider />
<MudPopoverProvider />
<MudDialogProvider />
<MudSnackbarProvider />
```

`blazor-host/BlazorHost.csproj` declares MudBlazor shared so satellites reuse it:

```xml
<ItemGroup>
  <BlazorSharedLibrary Include="MudBlazor" />
</ItemGroup>
```

### 3. Build satellite pilets — pages only

Each satellite registers pages with `[PiralPage("/route")]` and freely uses
MudBlazor overlays. **No** `AddMudServices()`, **no** providers. See
`pilet-catalog/Pages/CatalogPage.razor` and
`pilet-checkout/Pages/CheckoutPage.razor`.

### 4. Run it

```bash
# build each pilet (produces the pilet bundle the shell can load)
dotnet build blazor-host
dotnet build pilet-catalog
dotnet build pilet-checkout

# run the shell with the pilets side-loaded
cd app-shell
npm start
```

Open `/catalog`, open the filter menu, then navigate to `/checkout` and toggle
the order-summary popover. Inspect the DOM: there is exactly **one**
`#mud-popover-container`, and overlays from both pilets render inside it.

---

## 🔌 JavaScript interop: how React and Blazor talk

`piral-blazor` is the bridge. The React side never imports the .NET assemblies
directly; it talks to them through Piral's extension/parameter mechanism, which
sits on top of `DotNet.invokeMethodAsync` / `IJSRuntime`.

### React → Blazor (props in)

The shell (or any pilet) embeds a Blazor component by name and passes a params
object. `piral-blazor` serializes it and feeds the values into matching
`[Parameter]` properties:

```tsx
// React
<ExtensionSlot name="cart-badge" params={{ count: 3 }} />
```

```razor
@* Blazor: blazor-host/Shell/CartBadge.razor *@
@attribute [PiralExtension("cart-badge")]
[Parameter] public int Count { get; set; }   // receives 3
```

### Blazor → React (events / callbacks out)

Blazor calls a JS function the shell exposed; the shell turns it into a Piral
event that any pilet can subscribe to:

```razor
@inject IJSRuntime JS
// in an event handler:
await JS.InvokeVoidAsync("muddedShell.openCart", Count);
```

```tsx
// shell index.tsx
(window as any).muddedShell = {
  openCart: (count) => instance.root.emit('open-cart', { count }),
};

// any pilet can listen
app.on('open-cart', ({ count }) => { /* ... */ });
```

That is the full loop: **React → Blazor** via parameters, **Blazor → React** via
`IJSRuntime` + Piral events — and crucially, both directions run inside the one
shared runtime that also owns the one popover provider.

---

## ✅ Checklist — keeping the provider single

- [ ] Blazor is booted by the shell **once** (`createBlazorApi`, `lazy: false`).
- [ ] `AddMudServices()` is called in **exactly one** pilet (the host).
- [ ] `<MudPopoverProvider />` (and the other providers) is rendered **once**,
      from a slot mounted in the shell's persistent layout — not inside a route,
      not inside a satellite.
- [ ] MudBlazor is a **shared dependency** (`<BlazorSharedLibrary>`), so there is
      one MudBlazor assembly and one set of service registrations.
- [ ] MudBlazor CSS + popover JS are loaded **once**, at the shell.
- [ ] Satellite pilets contain pages only — no providers, no `AddMudServices()`.

---

## ⚠️ Version note

Package and attribute names (`createBlazorApi`, `[PiralPage]`,
`[PiralExtension]`, `BlazorSharedLibrary`, `Module.ConfigureServices`) and the
exact provider services (`IPopoverService` vs. the older `IMudPopoverService`)
track the major versions of **Piral.Blazor** and **MudBlazor** you install. The
versions pinned in the `.csproj` files (Piral.Blazor 1.5.x, MudBlazor 7.x,
.NET 8) are a known-good combination; if you upgrade, verify the registration
hooks against the official docs:

- Piral.Blazor: <https://docs.piral.io/reference/documentation/blazor>
- MudBlazor providers: <https://mudblazor.com/getting-started/installation>

The **concept** — one runtime, one container, one provider — is stable across
all of them.
