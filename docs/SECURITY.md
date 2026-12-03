# Security Policy and Threat Model

## Threat Model
`Trysac.DotnetModern` is designed for local processing of untrusted source code repositories.

### Defended
1. **Resource Exhaustion**: The tool limits analysis to files up to 1 MiB (`MaxFileBytes`), recursion depth of 32 (`MaxDirectoryDepth`), and a maximum of 2,048 files (`MaxFilesCount`). Exceeding these triggers an immediate `DotnetModernException`.
2. **Arbitrary Code Execution**: The analyzer uses regex-based lexical scanning and does not compile, execute, or reflectively load analyzed assemblies.
3. **Data Exfiltration**: The tool performs no network calls, does not read environment variables, and does not access the filesystem outside of the provided target path.

### Not Defended
1. **Path Traversal**: Users providing absolute, sensitive system paths as the `targetPath` argument will have those paths read by the tool. The tool assumes the caller has sufficient permissions and intent to scan the provided path.
2. **Regex Backtracking**: Extremely malformed C# files designed specifically to trigger inefficient backtracking are mitigated by the 1 MiB file size limit, but are not theoretically impossible. No sensitive data is processed or stored during scan.