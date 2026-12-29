# 0018 — Services keep their interfaces

- Date: 2026-12-29
- Status: decided by the author (2026-12-29), after the code review of that day (finding F-09)

## Context

The review counted the interfaces under `src`: of 64, two have a second implementation and seven have a substitute in the tests. The others are parsers, pure functions and services that the tests always build for real. The review proposed a measure (an interface only for a second implementation, a substitute in a test, or the system behind it) and the removal of the others, 43 in all.

Removing them had a catch. A class without state and without an interface is told by the analyzer (CA1822) to make its methods static, and `dotnet format` does it. The rules forbid static methods with behaviour, so the removal needed CA1822 off under `src`.

## Decision

The interfaces stay. Nothing is removed, and CA1822 stays on.

## Why

- No code changes, and the layout of 2026-12-25 (`Abstractions`, `Models`, `Services` in every concern) stays whole.
- The analyzer keeps working as it is. An implementation of an interface is exempt from CA1822, so a service without state can keep instance methods and be injected.
- A test that needs a substitute finds the interface already there.

## Consequences

- A new service without state needs an interface, or the build tells it to become static. A service with state may be injected as a class, as `WritePolicy` and `ProjectWriter` are.
- A new class still costs an interface file, a registration and a constructor parameter. That price was known when this was decided.
- Some interfaces name classes in their signatures (`IEditPlans`, `IPageWriter`, `IChangeStoreFactory`, `IArticleStates`, `IChangeFiles`, `IProjectLoader`, `IIntegrityCheck`; the rest of finding F-08). The classes they name are objects of one project or one operation (`ScrivenerProject`, `ChangePlan`, `ScrivxEditor`, `ChangeStore`), not services of the container, so they stay as they are. `docs/solid-exceptions.md` says so.
- The next review does not need to count the interfaces again: the count and the answer are here.
