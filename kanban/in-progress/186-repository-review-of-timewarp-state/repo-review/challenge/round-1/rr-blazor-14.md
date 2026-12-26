# RR-blazor-14 by grok-4.7 (reviewer-grok)

RR-blazor-14 Uphold
`tsconfig.json` sets `declaration` and `declarationDir` to `wwwroot/types` with sources under `wwwroot/typescript`. The Razor SDK publishes `wwwroot` as static web assets, and the project only removes `tsconfig.json` from the package. Those two folders are five TypeScript files plus four `.d.ts` files. Nothing imports `/_content/TimeWarp.State/types/` or `/_content/TimeWarp.State/typescript/`. `wwwroot/types/timewarp-state.d.ts:1` imports `./dot-net-reference`, and that file exists only at `wwwroot/typescript/dot-net-reference.d.ts`. `timewarp-architecture` and `timewarp-dev-tools-app` both declare the JavaScript URL modules themselves (`source/types/time-warp-state.d.ts`) and import `/_content/TimeWarp.State/js/`. Moving the sources out of `wwwroot`, turning declaration emit off, and deleting `wwwroot/types` leaves the compiled `wwwroot/js` assets those hosts load.


Status: complete
