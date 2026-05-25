import * as React from 'react';
import { createRoot } from 'react-dom/client';
import {
  createInstance,
  Piral,
  createStandardApi,
  Menu,
  Notifications,
  ExtensionSlot,
  SetComponent,
} from 'piral';
import { createBlazorApi } from 'piral-blazor';

// ---------------------------------------------------------------------------
// 1. Boot Piral (and therefore Blazor) exactly ONCE
// ---------------------------------------------------------------------------
// `piral-blazor` downloads and starts the Blazor WebAssembly runtime a single
// time for the whole shell. Every Blazor pilet that is loaded afterwards is
// attached to this *same* runtime instead of booting its own.
//
// Why that matters for popovers:
//   one runtime  ->  one root DI container
//                ->  one MudBlazor IPopoverService (registered once)
//                ->  one <MudPopoverProvider /> overlay layer
//
// Set `lazy: false` so the runtime (and the shared provider layer) stays
// resident even when the user is on a non-Blazor page. If the runtime were
// torn down between navigations, the shared popover container would be
// recreated and you would lose the "single provider" guarantee.
const instance = createInstance({
  plugins: [
    ...createStandardApi(),
    createBlazorApi({
      lazy: false,
    }),
  ],
  requestPilets() {
    return fetch('https://feed.piral.cloud/api/v1/pilet/mud-shared')
      .then((res) => res.json())
      .then((res) => res.items);
  },
});

// ---------------------------------------------------------------------------
// 1b. Expose a JS entry point that Blazor can call back into (Blazor -> React)
// ---------------------------------------------------------------------------
// CartBadge.razor in the host pilet calls `window.muddedShell.openCart(count)`.
// We forward it as a Piral event so ANY pilet (React or Blazor) can react to it
// without a direct dependency on the shell.
(window as any).muddedShell = {
  openCart(count: number) {
    instance.root.emit('open-cart', { count });
  },
};

// ---------------------------------------------------------------------------
// 2. Mount the shared MudBlazor providers once, above the page router
// ---------------------------------------------------------------------------
// The `blazor-host` pilet exposes a Blazor component as the Piral extension
// "mud-providers". That component renders <MudThemeProvider/>,
// <MudPopoverProvider/>, <MudDialogProvider/> and <MudSnackbarProvider/>.
//
// By placing the slot in the persistent Layout (NOT inside a route), the
// providers are mounted one time and survive every client-side navigation.
// All pilet pages render *below* this slot but share its services.
SetComponent('Layout', ({ children }) => (
  <div className="app">
    {/* Always-on, single instance of the MudBlazor overlay layer. */}
    <ExtensionSlot name="mud-providers" />

    <header className="app-header">
      <h1>Mud Shared Shell</h1>
      <Menu type="general" />
    </header>

    <main className="app-content">{children}</main>

    <Notifications />
  </div>
));

SetComponent('DashboardContainer', ({ children }) => (
  <div className="dashboard">{children}</div>
));

const root = createRoot(document.querySelector('#app')!);
root.render(<Piral instance={instance} />);
