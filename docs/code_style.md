# Code Style Guidelines

This document outlines the coding standards, conventions, and style guidelines
for `gemini-worker-agent`. These styles must be strictly adhered to when
modifying or adding code to the codebase.

## Core General Rules

* Always use strict and clear types where you can.
* Make sure your code handles nulls safely, without unnecessary checks.
* Follow the style of the file or code you are editing.
* If a line of code would exceed 80 characters (including leading whitespace),
  break it up by assigning parts of the expression to simple local variables.
* Logging and print statements (`Log.Me`, `Log.Warn`, `Log.Err`,
  `Console.Write*`) are exempt when breaking them hurts clarity, though
  keeping every line at or under 80 characters is preferred.
* Example:

  ```csharp
  // Avoid
  var average = (num1 + num2 + num3) / 3;

  // Prefer
  float sum = num1 + num2 + num3;
  float average = sum / 3;
  ```

## Language & Syntax Style (C#)

### Type Declarations

Avoid using `var`. Always write out the type names for variables.

```csharp
// Avoid
var message = "Hello";
var tools = new List<IWorkerTool>();

// Prefer
string message = "Hello";
List<IWorkerTool> tools = new();
```

Use `new()` instead of repeating the type name when the type is already clearly
declared on the left.

### Namespaces

Always declare file-scoped namespaces at the top of the file without curly
braces.

```csharp
namespace GeminiWorker.Core.Services;
```

### Null & Pattern Matching

Use `is null` and `is not null` instead of `== null` and `!= null`.

```csharp
if (config is null) return;
if (request is not null) { ... }
```

### Switch Expressions

Use switch expressions to keep mapping and conversion logic short and clean.

```csharp
return mode switch
{
    SafetyMode.DryRun => "dry-run",
    SafetyMode.Unrestricted => "unrestricted",
    _ => "standard"
};
```

## Formatting & Layout

### Brace Style (Allman)

Place opening curly braces on a new line, aligned with the statement.

### Blank Line Spacing

* Put a blank line after `using` statements and after `namespace`.
* Put a blank line between the end of a `try` block and the start of `catch`.
* Use empty lines to separate logical sections inside a method.

### Wrapping & Line Breaks

* Wrap parameter lists onto one parameter per line when lines exceed 80
  characters, placing the closing `)` on its own line.
* Wrap constructor calls with named arguments onto separate lines when over 80
  characters.
* Put a line break before the dot (`.`) and indent when chaining method calls.

### Single-Line If Statements

* For simple checks or returns, braces may be omitted if the statement fits on
  one line (`if (!enabled) return;`).

## Member Organization & Regions

* Group related code in classes, interfaces, and structs using `#region` and
  `#endregion` tags.
* Leave a blank line right after `#region` and right before `#endregion`.

## Naming Conventions

* Use `PascalCase` for class, interface, struct, record, enum, property, and
  method names.
* Use `camelCase` for parameters and local variables, and `_camelCase` for
  `private readonly` fields.
* Append `Async` to asynchronous methods returning `Task` or `Task<T>`.
* Append `Request` to request record names.

## Documentation Style (XML Comments)

All public classes, interfaces, records, enums, methods, properties, and fields
must have XML documentation comments (`/// <summary>...</summary>`). Include
`<param>` and `<returns>` tags where applicable.

## In-line Comments

Do not leave non-XML comments unless necessary for non-obvious mechanics. Code
should be self-documenting by default.

## Logging & Error Handling

* Use `Log.Me(message)`, `Log.Warn(message)`, and `Log.Err(message)`.
* Store shared messages in a `message` variable, log it, and pass that variable
  into the result object.
* Assign result objects to a named local variable (`successResult`,
  `failResult`) before returning them.

## SOLID Principles

* **SRP**: Give each class one clear responsibility.
* **OCP**: Extend behavior through interfaces rather than editing tested code.
* **LSP**: Keep subtypes substitutable for their base types/interfaces.
* **ISP**: Keep interfaces small and focused.
* **DIP**: Depend on abstractions and inject dependencies via constructors.
