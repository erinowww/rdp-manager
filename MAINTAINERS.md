# Maintainers

| Name | GitHub | Role |
| ---- | ------ | ---- |
| erinowww | [@erinowww](https://github.com/erinowww) | Primary maintainer of the Windows and macOS apps: releases, reviews, issue triage, security response |

RDP Manager currently has one maintainer who works on it in their spare time. There is no separate review team.

## Responsibilities

The primary maintainer:

- reviews and merges pull requests. [`.github/CODEOWNERS`](.github/CODEOWNERS) requests the maintainer's review on every pull request,
- triages new issues: labels them, asks for missing details, closes duplicates,
- prepares releases of both apps as described in [RELEASING.md](RELEASING.md),
- handles security reports according to [SECURITY.md](SECURITY.md),
- keeps the [roadmap](ROADMAP.md) and the documentation up to date.

## What to expect

- A first response to issues and pull requests within about a week. Ping politely if nothing happens after that.
- Security reports: see the response goals in [SECURITY.md](SECURITY.md#what-to-expect).
- Larger features are discussed in an issue before a pull request is reviewed.

## Labels

| Label | Meaning |
| ----- | ------- |
| `triage` | New, not yet reviewed |
| `bug` | Confirmed defect |
| `enhancement` | Feature or improvement |
| `performance` | Memory, CPU, smoothness or long-running stability |
| `documentation` | Documentation only |
| `needs-info` | Waiting for details from the reporter |
| `windows` / `macos` | Affects only that app |
| `good first issue` | Small, well-defined, good for new contributors |
| `help wanted` | The maintainer would welcome a pull request |
| `question` | A usage question |

## Becoming a maintainer

Contributors who have made several good pull requests and helped with reviews or issues may be invited to become maintainers. There is no fixed threshold; reliability and care for users' data and privacy matter most.

## Contact

- Security: [private vulnerability report](https://github.com/erinowww/rdp-manager/security/advisories/new) (see [SECURITY.md](SECURITY.md))
- Everything else: [GitHub issues](https://github.com/erinowww/rdp-manager/issues)
