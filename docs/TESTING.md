# Testing

## Coverage
- **`tests/DotnetModernTests.cs`**: Contains the complete test suite. 
- **Rule Coverage**: Every rule from SK038-R01 through SK038-R08 has at least one explicit positive and negative test case. 
- **Functional Coverage**: Tests cover CLI argument parsing, input size limits, exception handling, report formatting (JSON/Markdown), and area filtering.

## Test Structure
- The test suite uses `Xunit` for unit and end-to-end testing.
- **Fixtures**: Located in `tests/fixtures/` and copied to `AppContext.BaseDirectory` at runtime to ensure cross-platform path consistency.
- **Assertions**: Asserts all observable effects including return codes, exception codes, and finding locations.
- **Determinism**: End-to-end tests compare the output of multiple runs on the same input to ensure identical output byte-sequence.