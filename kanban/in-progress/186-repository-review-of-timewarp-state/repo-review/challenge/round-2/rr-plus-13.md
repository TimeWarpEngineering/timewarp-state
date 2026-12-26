# RR-plus-13 by gpt-6.3-astra (reviewer-codex)

RR-plus-13 Revise

**Corrected claim.** Opportunity, constructed. Clearing a cacheable state's payload without invalidating its metadata can suppress a subsequent identical fetch for the remainder of the cache duration.

`timewarp-cacheable-state.cs:31-35,68-72` separates validity from payload initialization. Architecture's `authorization-state.cs:26-30` clears both lists without invalidation. Copic also clears authorization data and has an authenticated fetch caller in `AccountClaimsPrincipalFactoryWithRoles.cs:28`. Neither establishes a same-instance clear-then-fetch within the validity window. The weather example explicitly invalidates its cache.

Make cache invalidation part of a base-owned initialization path that delegates payload clearing to derived states. Test fetch, clear, and immediate refetch.


Status: complete
