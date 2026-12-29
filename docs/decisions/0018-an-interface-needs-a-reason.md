# 0018 — An interface needs a reason

- Date: 2026-12-29
- Status: proposed in the pull request that removes the interfaces; it waits for the author's choice (finding F-09 of the code review of 2026-12-29)

## Context

After the redesign of 2026-12-25 nearly every service had an interface. The review of 2026-12-29 counted them: of 64 interfaces, two had a second implementation and seven had a substitute in the tests. The others were parsers, pure functions and services that the tests always built for real. Each of them cost a file, a registration, a constructor parameter and a second place to keep the documentation, and separated nothing. At the same time the classes that matter most (`WritePolicy`, `ProjectWriter`, `WikiSync`) were injected as classes.

## Decision

A service is a class, registered in the container and injected as that class. It gets an interface only when one of these holds:

- it has a second implementation;
- a test substitutes it;
- it hides the operating system, the file system, the network or another process;
- a model or a lower layer calls a service it must not name.

43 interfaces without such a reason became plain classes. 21 stay.

The analyzer rule CA1822 ("mark members as static") is off under `src`, in `src/.globalconfig`. It is already off in the tests.

## Why

- An interface nobody substitutes does not invert a dependency: its one caller and its one implementation change together.
- The rule "services are injected, not static" stays as it is. CA1822 contradicts it: a class without state and without an interface is told to make its methods static, and `dotnet format` does it. Implementations of an interface were exempt, which is one reason every class had one.
- The measure is in `CLAUDE.md`, so a new class does not get an interface out of habit, and the next review does not count them again.

## Consequences

- A test that wants a substitute for a class adds the interface first. That is a small change and it then has a reason.
- The compiler no longer hints that a method could be static. Private static helpers stay allowed.
- The interfaces that name service classes in their signatures (finding F-08) are gone with this change, except those of the updater, which return interfaces.
