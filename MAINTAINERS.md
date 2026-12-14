# Maintainers

| Name | GitHub | Role |
| ---- | ------ | ---- |
| erinowww | [@erinowww](https://github.com/erinowww) | Primary maintainer: releases, reviews, issue triage, security response |

## Responsibilities

The primary maintainer:

- reviews and merges pull requests (every change needs an approving review, see [`.github/CODEOWNERS`](.github/CODEOWNERS)),
- triages new issues: labels them, asks for missing details, closes duplicates,
- prepares releases: updates `CHANGELOG.md`, bumps the version, publishes the GitHub Release (the [release workflow](.github/workflows/release.yml) builds and attaches the files),
- handles security reports according to [SECURITY.md](SECURITY.md),
- keeps the [roadmap](ROADMAP.md) up to date.

## Triage labels

| Label | Meaning |
| ----- | ------- |
| `triage` | New, not yet reviewed |
| `bug` | Confirmed defect |
| `enhancement` | Feature or improvement |
| `performance` | Memory, CPU, smoothness or long-running stability |
| `needs-info` | Waiting for details from the reporter |
| `good first issue` | Small, well-defined, good for new contributors |
| `help wanted` | The maintainer would welcome a pull request |

## Becoming a maintainer

Contributors who have made several good pull requests and helped with reviews or issues may be invited to become maintainers. There is no fixed threshold; reliability and care for users' data and privacy matter most.

## Contact

- Security: [private vulnerability report](https://github.com/erinowww/rdp-manager/security/advisories/new)
- Everything else: [GitHub issues](https://github.com/erinowww/rdp-manager/issues)
