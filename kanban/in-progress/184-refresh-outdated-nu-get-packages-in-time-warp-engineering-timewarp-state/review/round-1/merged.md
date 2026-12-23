# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 362c9f7691c9c27fdafafcd4561860b83e314ec2..fd057c9939e0a2b746660d3216429395a989ec9c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-devtools-tests/packaged-devtools-app-tests.cs:100

Opportunity. The Aspire bump missed a hard-coded copy of the pin. Trigger (produced): this change moves Aspire.Hosting.AppHost to 17.0.2 in Directory.Packages.props, but the generated consumer project in this test still references Aspire.Hosting.AppHost 17.0.1. The packed DevTools.Hosting package brings in Aspire.Hosting 17.0.2, so the consumer builds with a mixed 17.0.1/17.0.2 Aspire set. Intent: commit 6bfef203 (task 174) says it keeps 'the hard-coded copies in step: the Aspire.Hosting.AppHost pin in the packaged DevTools consumer test'. Impact: the test still passes, but it no longer checks the packed inspector against the AppHost version this repo pins. Fix: change line 100 to 17.0.2, or preferably read the Aspire.Hosting.AppHost version from Directory.Packages.props and interpolate it, as the test already does with {version}. Recurrence: reading the central pin removes the duplicate, so a later bump cannot miss it.

## Reviewer summary

Round 1 found one open suggestion (M1) and no bugs. The product diff against master is seven version pins in Directory.Packages.props: three OpenTelemetry pins to 1.22.0, three Aspire.Hosting pins to 17.0.2, and Microsoft.Playwright.MSTest.v4 to 1.66.1.

The rest of the requested work already landed through PR #715 and is still in place at HEAD: the TimeWarp tool versions, version 12.0.0-beta.26, the YamlDotNet 18.1.2 hosting reference with its nuspec allowance, and the sdk-roslyn ceiling. The three Roslyn pins are at 5.12.0, as the resume note asks. The Goal restatement matches the task, so there is no misread.

The restored assets on disk show Aspire 17.0.2, YamlDotNet 18.1.2, Playwright 1.66.1, and OpenTelemetry 1.22.0 in DevTools.Export. DevTools.Hosting and the sample AppHost resolve OpenTelemetry 1.18.0 through Aspire; that is Aspire's own minimum and not a defect.

M1: the packaged DevTools consumer test still hard-codes Aspire.Hosting.AppHost 17.0.1. Task 174 deliberately kept that copy in step with the central pin.

I ran no build, tests or audit. The recorded Results cover the change: build clean, audit 44 of 44, and the local PR pipeline passed.

For the human: there is no release note for beta.26, although shipped packages get new dependency minimums. Beta.25 also shipped without one and I found no rule requiring it, so this is not a finding.

## Reviewer detail

fix pass needed for open findings M1
