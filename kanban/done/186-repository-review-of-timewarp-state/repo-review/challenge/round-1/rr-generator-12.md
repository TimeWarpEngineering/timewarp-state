# RR-generator-12 by grok-4.7 (reviewer-grok)

RR-generator-12 Uphold
`state-inheritance-analyzer.cs:56-63` reads the first base and returns unless `StateSymbolFacts.IsTimeWarpState` matches that base's original definition to `State<T>`. A class whose base is `TimeWarpCacheableState<T>` or `BaseCacheableState<T>` is skipped for both TWS0010 and TWS0011. The sealed report sits after the type-argument read, so an empty type-argument list returns at line 66 before TWS0011.

`CacheableWeatherState` (`cacheable-weather-state.cs:16`) is sealed and derives from `TimeWarpCacheableState<CacheableWeatherState>`. `AuthorizationState` (`timewarp-architecture` `authorization-state.cs:18`) is sealed and derives from `BaseCacheableState<AuthorizationState>`, which derives from `TimeWarpCacheableState<TState>` (`base-cacheable-state.cs:16`). Both are outside the check. Both are sealed, so TWS0011 would be silent on them today.

A wrong type argument still compiles. `TimeWarpCacheableState`'s Design says `where TState : TimeWarpCacheableState<TState>` does not stop `A : TimeWarpCacheableState<B>` when `B` is another cacheable state. `BaseCacheableState` has the same shape (`where TState : BaseCacheableState<TState>`). TWS0010 does not report `AuthorizationState : BaseCacheableState<WeatherState>`. An unsealed concrete class behind either base gets no TWS0011.

TWS0012 walks the chain with `InheritsFromTimeWarpState` on the type (`state-read-only-public-properties-analyzer.cs:55`). TWS0013 walks it from the base (`state-json-serializable-analyzer.cs:106`). The inheritance analyzer's Design records the first-base stop. `TimeWarpCacheableState`'s Design records the result as convention. A symbol action whose predicate is `DerivesFromTimeWarpState` matches that chain. The `State<T>` type argument has to be taken from `State<T>` in the chain. `state-implementation-analyzer.cs:52` stops on the same direct base, so the TWS0009 edit is the same limit.


Status: complete
