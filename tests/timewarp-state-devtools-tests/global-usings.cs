#region Purpose
// Global usings for the DevTools tests.
#endregion

#region Design
// One list so individual files need no using directives.
#endregion

global using System.Diagnostics;
global using System.Net;
global using System.Net.Http;
global using System.Net.Sockets;
global using System.Text;
global using System.Text.Json;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.HttpOverrides;
global using Microsoft.AspNetCore.TestHost;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using OpenTelemetry;
global using OpenTelemetry.Trace;
global using Shouldly;
global using TimeWarp.State.DevTools.Export;
global using TimeWarp.State.DevTools.Tests;
global using TimeWarp.State.DevTools.Wasm;
