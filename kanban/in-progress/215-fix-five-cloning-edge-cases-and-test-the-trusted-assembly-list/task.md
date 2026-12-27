# Fix five cloning edge cases and test the trusted assembly list

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-clone-01:** Constructed: the clone can call a copy constructor with null, and then every clone throws.
- [ ] **RR-clone-02:** Constructed: a cycle through an immutable or frozen collection throws.
- [ ] **RR-clone-03:** Constructed: state that a reference assembly leaves out is lost without a diagnostic.
- [ ] **RR-clone-04:** Constructed: cloning a `ReadOnlyDictionary` drops the key comparer.
- [ ] **RR-clone-05:** Constructed: event subscribers are not copied, although the Design region says they are.
- [ ] **RR-clone-09:** The trusted assembly list has unused entries and no test guards its claim.

## What to do

| Case | Fix |
|------|-----|
| A copy constructor is called with null | Leave same-type, single-parameter constructors out of the candidates |
| A cycle through an immutable or frozen collection throws | Look in the map again just before adding |
| A member that a reference assembly omits is lost | Read the implementation assembly |
| A cloned `ReadOnlyDictionary` loses its comparer | Clone the wrapped dictionary and wrap the clone |
| Event subscribers are dropped, but the Design region says they are copied | Keep the behavior and correct the text |

Trust only `TimeWarp.State` and `timewarp-state-plus`, and test every field of both base classes. No org repo was found with the first five triggers.

## Findings

### RR-clone-01

- **Where:** `generator/state-clone-planner.construction.cs:206-214,243`
- **Final wording:** A member type without a parameterless constructor can have its copy constructor called with null. It throws only when that constructor reads its argument. Fix: Leave same-type single-parameter constructors out of the candidates. Test an accessible and an inaccessible one.

### RR-clone-02

- **Where:** `generator/state-clone-planner.collections.cs:127-128,134-135,243-244,250,261,267-268`;
  `source/timewarp-state/features/cloning/clone-map.cs`, `Add`
- **Final wording:** Immutable and frozen branches add to the map after copying elements, so a cycle inserts twice and `Dictionary.Add` throws. Fix: look in the map again just before the add.
- **Fix:** in the immutable and frozen branches, emit a second `map.TryGet` just before `map.Add` and return the existing clone. That also
  keeps one instance per source.

### RR-clone-03

- **Where:** `generator/state-clone-planner.metadata.cs:120-152`
- **Final wording:** `ReferenceAssemblyProblem` never sees non-public members, so they are lost silently. Choice made here: read the implementation assembly. Reporting TWSG002 instead would reject plain DTO classes that work today.
- **Fix:** a reference assembly cannot prove that nothing is missing. Either read the implementation assembly, or report TWSG002 for a non-record
  class from a non-framework reference assembly, with the hint that already exists. The second option rejects plain DTO classes that
  work today, so it is a choice for disposition.

### RR-clone-04

- **Where:** `generator/state-clone-planner.collections.cs:145-148`
- **Final wording:** The inner dictionary is built without a comparer (`collections.cs:145-148`), and `cloning.md` says comparers are shared. Fix: clone the wrapped dictionary and wrap the clone.
- **Fix:** read the wrapped dictionary through an accessor for the protected `Dictionary` property, clone it with the existing
  `IDictionary<K, V>` dispatch, and wrap the result. The wrapped type and its comparer both survive.

### RR-clone-05

- **Where:** `generator/state-clone-planner.symbols.cs:15-17,111-123`; `generator/state-clone-planner.metadata.cs:65-71`
- **Final wording:** Roslyn does not return the backing field of a field-like event, so nothing copies it. Choice made here: keep the behavior and correct the Design region, because the metadata path already drops subscribers on purpose.
- **Fix:** keep the behavior and correct the Design region. The metadata path already drops subscribers, `ObservableCollection` does too, and a copied
  subscription would tie the new instance to listeners of the old one. If silence is not acceptable, report TWSG002 for an event with no ignore attribute.

### RR-clone-09

- **Where:** `generator/state-clone-planner.metadata.cs:9,15,46-49,108-116`
- **Final wording:** `TimeWarp.State.Plus` matches no assembly, and no test mentions the list. Keep `TimeWarp.State` and `timewarp-state-plus`, and test the fields of both bases.
- **Fix:** keep the two names that matter. The inventory lead asks about the missing DevTools assemblies: they declare no base for consumers, so they
  should stay out.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T28 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
