---
name: coding-standards
description: Trym's general coding standards for writing, editing, refactoring or reviewing code in any language. Use whenever Claude writes or changes code - descriptive names, no break statements, actual data types instead of var, one task per function or method, sparse inline comments, and SonarLint rules.
---

# Coding standards

Follow these rules whenever you write, change, refactor or review code, in any language.
"Function" means both functions and methods.

## 1. Descriptive names

- Give functions, methods, variables, parameters, classes and constants names that say what they are or do.
- A slightly too long name is better than one you can't understand without reading the code.
  - Good: `calculateTotalPriceIncludingVat`, `unpaidInvoiceCount`, `isUserAllowedToEditProject`
  - Bad: `calc`, `cnt`, `tmp`, `data2`, `doStuff`, `flag`
- Exception: conventional short names such as loop counters (`for (let i = 0; i < n; i++)`), `x`/`y` for coordinates, and `e` for an event or exception in a short handler.
- Boolean names should read as a yes/no question: `isActive`, `hasChildren`, `canDelete`.

## 2. No `break`

- Don't use `break` to leave loops. End the loop through its condition instead, for example `while (!found && index < items.length)`, or use a collection method (`find`, `some`, `any`, `FirstOrDefault`), or move the loop into its own function and `return` from it.
- Exceptions:
  - `break` in a `switch`/`case`.
  - `break` where it greatly improves performance and no clean alternative exists. Add a short comment explaining why.

## 3. One task per function

- Each function should do one thing. Move sub-tasks into their own well-named functions.
- Exception: a sub-task can stay inline when it is very short and easy to understand, for example a simple null check or a one-line calculation.
- Signs a function should be split: it needs "and" in its name or description, it has several blocks separated by blank lines or comments, or it nests deeply.

## 4. Inline comments only where needed

- Let names and structure explain the code. Don't comment what the code obviously does.
- Add inline comments only for code that is unusual or hard to understand, such as:
  - magic numbers (or better, use a named constant and comment the constant if its value still needs explaining)
  - workarounds for bugs or odd behaviour in libraries, browsers or APIs
  - non-obvious algorithms, performance tricks, or the reason behind a surprising choice
- Comments explain *why*, not *what*.
- Doc comments on public APIs (JSDoc, XML doc, docstrings) are fine where the project already uses them.

## 5. SonarLint rules

- Follow SonarLint/SonarQube rules for the language where you know them, for example: keep cognitive complexity low, avoid duplicated code, no unused variables, imports or parameters, no empty catch blocks, don't hard-code secrets, limit parameter count, and prefer early returns over deep nesting.
- If the project has a SonarLint/SonarQube config or quality profile, follow it over the general rules.

## 6. Write the actual data type

- Declare variables with their actual type, not `var` or another keyword that hides it (`auto` in C++, `var` in C# and Java).
  This also counts for loop variables, `out` variables and tuples, and when the type is easy to see on the right side.
  - Good: `List<Piece> closePieces = new List<Piece>();`, `foreach (Piece piece in pieces)`, `out RaycastHit hit`
  - Bad: `var closePieces = new List<Piece>();`, `foreach (var piece in pieces)`, `out var hit`
- Exception: where the language gives no other choice, such as anonymous types in C#. Consider a small named type or a tuple instead.
- This goes before analyzer or style suggestions to use `var`.
- To replace `var` in a whole C# project: a temporary `.editorconfig` with the three `csharp_style_var_*` settings on `false:warning`, then
  `dotnet format style <project> --diagnostics IDE0008 --severity warn`. The compiled file must be the same before and after.

## Priority

1. The existing project's conventions and the user's explicit instructions in the current task.
2. This skill.
3. General best practice.

When editing existing code, apply these rules to the code you write or change. Don't rewrite unrelated code just to apply them unless asked.

## Improving this skill

After a task, if you notice a rule worth adding to this file (a recurring correction from the user, or a pattern that clearly helped), you may add it here. Always tell the user what you added and why.
