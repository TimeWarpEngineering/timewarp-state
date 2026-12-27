# TwPageTitle

```razor
<TwPageTitle>@Title</TwPageTitle>
```

Register routing with `services.AddTimeWarpStateRouting()`. After each interactive render,
TwPageTitle reads the browser address and document title together. It sends PushRouteInfo
when either changes, including when the same page receives new parameters or a late title.
It ignores superseded reads and does not subscribe to route state.
