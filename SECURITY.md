# Security Policy

## Supported versions

Security fixes are provided for the latest published release. If you are running an older build, please reproduce the issue on the latest release before reporting it.

## Reporting a vulnerability

Please **do not open a public issue** for security problems.

Use GitHub's private vulnerability reporting:

1. Open the repository's **Security** tab.
2. Choose **Report a vulnerability**.
3. Include a description, reproduction steps, affected version/platform, and any relevant logs.

If private reporting is unavailable, contact the maintainer through GitHub and ask for a private channel.

## Scope

In scope:

- crashes or memory-safety issues reachable from fractal input or configuration;
- denial of service caused by malicious configuration values;
- path traversal or unexpected file writes through export/history/config handling;
- GPU/OpenCL driver interactions that could execute unintended code.

Out of scope:

- issues requiring a compromised local machine or driver;
- visual differences caused by GPU FP32 precision (documented behavior);
- unsupported .NET/Avalonia/ILGPU versions.

## Response

Reports are handled on a best-effort basis. Please allow time for triage and a coordinated fix before public disclosure.
