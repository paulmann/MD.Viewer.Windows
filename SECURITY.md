# Security Policy

## Supported versions

| Version | Supported |
|---|---|
| 1.5.x (latest release) | yes |
| older releases | best effort |

## Reporting a vulnerability

Do **not** open a public issue. Use GitHub Security Advisories: the "Report a vulnerability" button
on the repository's Security tab (<https://github.com/paulmann/MD.Viewer.Windows/security/advisories/new>).

Include:

- affected version and commit;
- reproduction steps or a proof of concept;
- impact (data exposure, privilege escalation, denial of service);
- whether the issue is already public.

You will receive an acknowledgement and a remediation plan. Please allow time for a fix before disclosure.

## What the viewer refuses by design

- No network access: remote images, UNC paths and network links are refused before any network call.
- No HTML/JavaScript execution: raw HTML is shown as source.
- Links to executables and scripts are never launched; link targets are limited to http/https/mailto/ftp and document files.
- Parser nesting, image size, data-URI length and file size are bounded.

## What must never be committed

API keys, tokens, passwords, private keys, `.env` files, customer data. If a secret was committed,
rotate it immediately; deleting the file in a new commit is not enough.
