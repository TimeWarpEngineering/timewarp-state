#region Purpose
// Global usings for Test.App.Client.
#endregion

#region Design
// PersistentStateAttribute is aliased to TimeWarp's attribute because .NET 10 added a same-named ASP.NET Core
// attribute that collides under the Components using.

// .NET 10 added Microsoft.AspNetCore.Components.PersistentStateAttribute, which collides with
// TimeWarp's under the global Components using. Alias [PersistentState] to TimeWarp's attribute.
#endregion

global using TimeWarp.Features.Cloning;
global using AnyClone.Tests.Extensions;
global using AnyClone.Tests.TestObjects;
global using Blazored.LocalStorage;
global using Blazored.SessionStorage;
global using TimeWarp.State;
global using TimeWarp.Features.Persistence;
global using PersistentStateAttribute = TimeWarp.Features.Persistence.PersistentStateAttribute;
global using TimeWarp.Features.Routing;
global using Shouldly;
global using TimeWarp.Mediator;
global using TimeWarp.Mediator.Generated;
// ReSharper disable once RedundantUsingDirective.Global
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.Components.Rendering;
global using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.JSInterop;
global using System;
global using System.Collections;
global using System.Collections.Generic;
global using System.Collections.ObjectModel;
// ReSharper disable once RedundantUsingDirective.Global
global using System.Diagnostics.CodeAnalysis;
// ReSharper disable once RedundantUsingDirective.Global
global using System.Globalization;
global using System.Linq;
// ReSharper disable once RedundantUsingDirective.Global
global using System.Linq.Expressions;
global using System.Net.Http;
global using System.Net.Http.Json;
global using System.Reflection;
global using System.Runtime.Serialization;
global using System.Text.Json;
global using System.Text.Json.Serialization;
global using System.Threading;
global using System.Threading.Tasks;
global using Test.App.Client.Features.Application;
global using Test.App.Client.Features.Base;
// ReSharper disable once RedundantUsingDirective.Global
global using Test.App.Client.Features.Base.Components;
global using Test.App.Client.Features.Counter;
global using Test.App.Client.Features.Blue;
global using Test.App.Client.Features.CloneTest;
global using Test.App.Client.Features.EventStream;
global using Test.App.Client.Features.Purple;
global using Test.App.Client.Features.WeatherForecast;
global using Test.App.Client.Pipeline.NotificationPostProcessor;
global using Test.App.Client.Pipeline.NotificationPreProcessor;
global using Test.App.Contracts.Features.ExceptionHandlings;
global using TimeWarp.Features.ActionTracking;
global using TimeWarp.Features.StateTransactions;
global using TimeWarp.State.Plus;
global using TimeWarp.Features.Theme;
global using TimeWarp.State.Plus.Extensions;
global using TimeWarp.State.Plus.PersistentState;
global using TimeWarp.State.Plus.State;
